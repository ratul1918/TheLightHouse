using UnityEngine;

namespace TheLightHouse
{
    public sealed class ItemDropAudio : MonoBehaviour
    {
        public enum ItemKind { Key, Can, Page, Ledger }

        [SerializeField] ItemKind item;
        [SerializeField, Min(.01f)] float minimumImpactSpeed = .7f;
        [SerializeField, Min(.01f)] float fullGainSpeed = 4f;
        [SerializeField, Min(0f)] float cooldown = .22f;
        float nextImpact;

        public static void Bind(Component owner, ItemKind kind)
        {
            var body = owner.GetComponentInChildren<Rigidbody>(true);
            if (!body || body.TryGetComponent<ItemDropAudio>(out _)) return;
            body.gameObject.AddComponent<ItemDropAudio>().item = kind;
        }

        void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < minimumImpactSpeed || Time.time < nextImpact) return;
            nextImpact = Time.time + cooldown;
            string id = item switch
            {
                ItemKind.Can => "item.can.drop", ItemKind.Page => "item.page.drop",
                ItemKind.Ledger => "item.ledger.drop", _ => "item.key.drop"
            };
            GameEvents.RaiseAudioCue(new(id, transform.position, Mathf.Clamp01(speed / fullGainSpeed)));
        }
    }
}
