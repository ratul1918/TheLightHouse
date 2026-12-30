using System.Linq;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// Six things that belonged to the men Daniel left in the water. Optional: they fill the memorial
    /// page and nothing else. One is laid out in each act and stays there until it is found.
    /// </summary>
    internal sealed class Keepsake : MonoBehaviour, IWorldPickup
    {
        internal readonly struct Entry
        {
            internal readonly int Act, Skin;
            internal readonly Vector3 From;
            internal readonly float Turn;
            internal readonly string Thing, Man, Story;
            internal Entry(int act, Vector3 from, float turn, int skin, string thing, string man, string story)
            {
                (Act, From, Turn, Skin, Thing, Man, Story) = (act, from, turn, skin, thing, man, story);
            }
        }

        internal static readonly Entry[] All =
        {
            new(1, new(12.4f, 2.2f, -14.9f), 35, 0, "Pocket watch", "Elias Moore, mate",
                "It stopped at ten past two. He was the one who counted heads, and he had reached five when the rail went under.\n\nHe always said you were late for everything but trouble."),
            new(2, new(-14.79f, 1.6f, -4.7f), 110, 1, "Briar pipe", "Tobias Reed, cook",
                "The bowl is packed and was never lit. He was saving it for the harbour wall.\n\nHe called your name first. You knew the voice, and you kept your hands on the wheel."),
            new(3, new(-9f, -2.9f, 2.4f), 200, 2, "Child’s shoe", "Peter Lyle, deckhand",
                "He carried his daughter’s shoe for luck. She has the other one.\n\nHer mother still writes to the harbour office, and the office still sends the same reply."),
            new(4, new(-.7f, 5.2f, .55f), 15, 0, "Open locket", "Samuel Hart, engineer",
                "A lock of red hair, tied with thread. He was to be married in the spring.\n\nHe held on to the boat’s ladder for a long time. You heard that too."),
            new(4, new(-1.9f, 8f, 3.25f), 70, 0, "Harmonica", "Finn Doyle, the youngest",
                "Two reeds are rusted through. The tune he played is the one that comes up from the cellar.\n\nHe was sixteen. You signed him on yourself."),
            new(5, new(1.9f, 28.2f, -4.6f), 0, 0, "Ship’s token", "Jonah Vale, master’s brother",
                "A brass tally from the board by the wheel. One is hung for every man aboard, and taken down when he is safe ashore.\n\nSix were never taken down. Yours was."),
        };

        internal const string Key = "watch/keepsake/";
        internal static int Count => WatchLog.Current ? Enumerable.Range(0, All.Length).Count(i => WatchLog.Current.Has(Key + i)) : 0;

        /// <summary>Names stay blank until the thing that belonged to them is found.</summary>
        internal static string Memorial()
        {
            var log = WatchLog.Current;
            if (!log) return "";
            string page = Count == All.Length ? "All six are named. The water is quieter for it.\n\n" :
                "Six men went overboard. Something of each came ashore on Harrow Rock.\n\n";
            for (int i = 0; i < All.Length; i++)
                page += log.Has(Key + i) ? $"{All[i].Man}\n{All[i].Thing}. {All[i].Story}\n\n" : "A man you have not named yet\n—\n\n";
            return page.TrimEnd();
        }

        int index;
        Light glint;
        bool taken;
        public string Prompt => "Take the " + All[index].Thing.ToLowerInvariant();
        public bool RequiresHold => false;
        public bool CanReach => isActiveAndEnabled && !taken;
        public void StopInteract() { }

        public void Interact()
        {
            if (taken || !WatchLog.Current) return;
            taken = true;
            WatchLog.Current.Keep(index);
            GameEvents.RaiseAudioCue(new("item.photo", transform.position, .4f));
            if (!DeadReckoning.Active) GameEvents.RaiseAudioCue(new("drowned.exhale", transform.position + Vector3.up, .16f));
            IslandChart.Report(All[index].Man + "   ·   " + Count + " of " + All.Length + " in the watch log", false);
            Destroy(gameObject);
        }

        void Update()
        {
            // A slow catch of light, enough to notice in passing and too weak to give a room away.
            float beat = Mathf.Max(0, Mathf.Sin(Time.time * .9f + index));
            glint.intensity = .10f + .26f * beat * beat * beat;
        }

        static Material briar;
        internal static void Place(Transform parent, int act, System.Func<string, System.Func<Mesh>, Mesh> build, params Material[] skins)
        {
            if (DeviceShowcase.Active) return;
            for (int i = 0; i < All.Length; i++)
            {
                var item = All[i];
                if (item.Act > act || WatchLog.Current && WatchLog.Current.Has(Key + i)) continue;
                if (!Physics.Raycast(item.From, Vector3.down, out var rest, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                int kind = i;
                var piece = new GameObject("Keepsake · " + item.Thing, typeof(MeshFilter), typeof(MeshRenderer), typeof(SphereCollider));
                piece.transform.SetParent(parent, false);
                // Collision floors sit a little under the visible boards.
                piece.transform.SetPositionAndRotation(rest.point + Vector3.up * (rest.collider.name.Contains("bench") || rest.collider.name.Contains("Desk") ? .004f : .03f), Quaternion.Euler(0, item.Turn, 0));
                piece.GetComponent<MeshFilter>().sharedMesh = build("keepsake" + i, () => HarrowJoinery.Keepsake(kind));
                Material leather = skins[0], brass = skins[1], iron = skins[2], wood = skins[3];
                piece.GetComponent<MeshRenderer>().sharedMaterials = item.Skin switch
                {
                    1 => new[] { briar ? briar : briar = new Material(wood) { name = "Briar", color = new(.34f, .17f, .10f) }, iron },
                    2 => new[] { leather, iron },
                    _ => new[] { brass, i == 4 ? wood : leather }
                };
                var reach = piece.GetComponent<SphereCollider>();
                reach.radius = .13f;
                reach.isTrigger = true;
                var own = piece.AddComponent<Keepsake>();
                own.index = i;
                own.glint = new GameObject("Glint").AddComponent<Light>();
                own.glint.transform.SetParent(piece.transform, false);
                own.glint.transform.localPosition = Vector3.up * .16f;
                own.glint.type = LightType.Point;
                own.glint.range = .75f;
                own.glint.color = new(.86f, .92f, 1);
                own.glint.shadows = LightShadows.None;
            }
        }
    }
}
