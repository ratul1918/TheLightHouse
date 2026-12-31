using UnityEngine;
using UnityEngine.UI;
using static TheLightHouse.DeviceSkin;

namespace TheLightHouse
{
    /// <summary>A bar for every keeper in the race, moving while they work. Hidden outside a race.</summary>
    internal sealed class RaceBoard : MonoBehaviour
    {
        const int Lanes = 8;
        sealed class Lane { public RectTransform area, fill; public Text label; public float shown; }
        readonly Lane[] lanes = new Lane[Lanes];
        CoastClient client;
        RectTransform strip;
        int laidOut = -1;

        void Start()
        {
            client = GetComponent<CoastClient>();
            var canvas = DeviceSkin.Canvas(transform, "Race board", 96);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            strip = Rect(canvas, "Rivals", new(.5f, 1), new(.5f, 1), new(-590, -46), new(590, -8));
            for (int i = 0; i < Lanes; i++)
            {
                var lane = lanes[i] = new Lane();
                lane.area = Rect(strip, "Lane " + i, Vector2.zero, Vector2.one);
                Plate(lane.area, new Color(.03f, .07f, .09f, .92f));
                lane.fill = Rect(lane.area, "Progress", Vector2.zero, new(0, .16f));
                Plate(lane.fill, Brass);
                lane.label = Label(Rect(lane.area, "Name", new(.05f, .16f), new(.95f, 1)), "", 15, Bone);
                lane.label.supportRichText = false;
                lane.label.horizontalOverflow = HorizontalWrapMode.Wrap;
                lane.label.verticalOverflow = VerticalWrapMode.Truncate;
            }
            strip.gameObject.SetActive(false);
        }

        void Update()
        {
            var room = client.State;
            bool show = client.Racing && room.entries is { Length: > 1 } && room.phase == "running";
            if (strip.gameObject.activeSelf != show)
            {
                strip.gameObject.SetActive(show);
                foreach (var lane in lanes) lane.shown = 0;
            }
            if (!show) return;
            int count = Mathf.Min(Lanes, room.entries.Length);
            if (laidOut != count)
            {
                laidOut = count;
                for (int i = 0; i < Lanes; i++)
                {
                    lanes[i].area.gameObject.SetActive(i < count);
                    lanes[i].area.anchorMin = new((float)i / count, 0);
                    lanes[i].area.anchorMax = new((i + 1f) / count, 1);
                    lanes[i].area.offsetMin = new(3, 0);
                    lanes[i].area.offsetMax = new(-3, 0);
                }
            }
            // The server sorts by standing. Keep each keeper in one place so the bars can be followed.
            for (int i = 0; i < count; i++)
            {
                var lane = lanes[i];
                var entry = Ordered(room.entries, i);
                bool me = entry.name == client.User, done = entry.outcome == "completed";
                float target = done ? 1 : room.Timed ? entry.progress / 100f : entry.progress / Mathf.Max(1f, room.maximum);
                lane.shown = Mathf.MoveTowards(lane.shown, Mathf.Clamp01(target), Time.unscaledDeltaTime * .9f);
                lane.fill.anchorMax = new(lane.shown, .16f);
                string text = (me ? "You" : entry.name) + (done ? "   Finished" : entry.outcome != "waiting" ? "   Out" :
                    !entry.online && !me ? "   Reconnecting" : room.Timed ? "   " + entry.progress + "%" : "");
                if (lane.label.text != text) lane.label.text = text;
                lane.label.color = me ? Brass : Bone;
            }
        }

        static CoastClient.Entry Ordered(CoastClient.Entry[] entries, int place)
        {
            foreach (var entry in entries)
            {
                int before = 0;
                foreach (var other in entries) if (string.CompareOrdinal(other.name, entry.name) < 0) before++;
                if (before == place) return entry;
            }
            return entries[place];
        }
    }
}
