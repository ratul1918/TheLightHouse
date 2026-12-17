using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class RoomAcousticsZone : MonoBehaviour
    {
        [SerializeField, Min(.01f)] float blendSpeed = 4f;
        [SerializeField] Vector2 towerShaft = new(1.85f, -1250f);
        [SerializeField] Vector2 keeperRoom = new(.55f, -1600f);
        [SerializeField] Vector2 kitchen = new(.85f, -900f);
        [SerializeField] Vector2 storeroom = new(1.1f, -1250f);
        [SerializeField] Vector2 machinery = new(1.32f, -1560f);
        [SerializeField] Vector2 cellar = new(1.58f, -1950f);
        [SerializeField] Vector2 hiddenRoom = new(.35f, -2100f);
        [SerializeField] Vector2 lanternRoom = new(1.05f, -1190f);
        [SerializeField, Min(1f)] float towerShaftRadius = 2.5f;
        [SerializeField, Min(1f)] float towerShaftHeight = 12f;
        [SerializeField, Min(1f)] float courtyardRadius = 8f;
        [SerializeField] Vector2 outdoors = new(.25f, -4800f);
        readonly List<RoomTrigger> rooms = new();
        AudioReverbZone reverb;
        Transform listener, courtyardDoor;
        Vector2 response;
        public string Room { get; private set; } = "outdoors";
        public bool Indoors => Room is not ("outdoors" or "courtyard" or "dock" or "cliff-path" or "shoreline");
        public bool Safe => Room is "keeper-room" or "hidden-room" or "bedroom-library";
        public Vector3 Anchor { get; private set; }

        void Awake()
        {
            reverb = gameObject.AddComponent<AudioReverbZone>();
            reverb.reverbPreset = AudioReverbPreset.User;
            reverb.minDistance = 1f;
            reverb.maxDistance = 2f;
            response = outdoors;
        }

        public void Bind(Transform target, IEnumerable<RoomTrigger> volumes, Transform frontDoor)
        {
            listener = target;
            courtyardDoor = frontDoor;
            rooms.Clear();
            rooms.AddRange(volumes);
        }

        void Update()
        {
            if (!listener) return;
            transform.position = listener.position;
            RoomTrigger best = null, tower = null;
            float smallestVolume = float.MaxValue;
            foreach (var room in rooms)
            {
                if (!room || !room.isActiveAndEnabled || room.gameObject.scene != listener.gameObject.scene) continue;
                if (room.RoomId == "lantern-room") tower = room;
                if (!room.Contains(listener.position, out float volume) || volume >= smallestVolume) continue;
                smallestVolume = volume;
                best = room;
            }

            bool shaft = false;
            if (!best && tower)
            {
                Vector3 offset = listener.position - tower.transform.position;
                shaft = offset.y < 0f && offset.y >= -towerShaftHeight &&
                    offset.x * offset.x + offset.z * offset.z <= towerShaftRadius * towerShaftRadius;
            }
            bool courtyard = courtyardDoor &&
                (listener.position - courtyardDoor.position).sqrMagnitude < courtyardRadius * courtyardRadius;
            Room = best ? best.RoomId : shaft ? "tower-stairs" : courtyard ? "courtyard" : "outdoors";
            Anchor = best ? best.transform.position : shaft ? tower.transform.position : courtyard ? courtyardDoor.position : listener.position;
            Vector2 target = Room switch
            {
                "upper-landing" or "tower-landing" or "gallery" or "tower-stairs" => towerShaft,
                "keeper-room" or "crane-room" or "bedroom-library" => keeperRoom,
                "kitchen-pantry" => kitchen,
                "generator-room" => machinery,
                "entry-hall" or "storeroom" => storeroom,
                "cellar" or "flooded-corridor" => cellar,
                "hidden-room" => hiddenRoom,
                "lantern-room" => lanternRoom,
                _ => outdoors
            };
            response = Vector2.Lerp(response, target, 1f - Mathf.Exp(-blendSpeed * Time.unscaledDeltaTime));
            reverb.decayTime = response.x;
            reverb.room = Mathf.RoundToInt(response.y);
            reverb.roomHF = Mathf.RoundToInt(response.y * .65f);
        }
    }
}
