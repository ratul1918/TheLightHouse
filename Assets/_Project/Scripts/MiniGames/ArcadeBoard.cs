using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLightHouse
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ArcadeBoard : MaskableGraphic, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        internal static readonly Color Ink = new Color32(12, 22, 25, 255);
        internal static readonly Color Brass = new Color32(219, 168, 94, 255);
        internal static readonly Color Copper = new Color32(132, 86, 49, 255);
        internal static readonly Color Green = new Color32(99, 255, 186, 255);
        internal static readonly Color Red = new Color32(255, 89, 69, 255);
        internal static readonly Color Bone = new Color32(233, 217, 174, 255);
        internal static readonly Vector2 Size = new(960, 400);

        internal ArcadeChallenge Game { get; set; }
        /// <summary>How far the light behind the glass has failed, from 0 to 1.</summary>
        internal float Dim { get; set; }
        internal bool AcceptInput
        {
            get => accepting;
            set
            {
                accepting = value;
                if (!value && pressed) { Game?.StopPointer(); pressed = false; }
            }
        }
        VertexHelper vertices;
        Vector2 pointer;
        Rect area;
        bool pressed;
        bool accepting;


        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Game == null) return;
            vertices = vh;
            area = rectTransform.rect;
            Fill(0, 0, 960, 400, Ink);
            Game.Draw(this);
            // Glass reflection and the recessed lip above the moving parts.
            Panel(20, 334, 920, 46, Color.clear, new(0,0,0,.34f));
            Panel(20, 20, 920, 21, new(0,0,0,.32f), Color.clear);
            Quad(new(59,21),new(227,379),new(418,379),new(250,21),new(1,.95f,.75f,.02f));
            Quad(new(278,21),new(446,379),new(471,379),new(303,21),new(1,.95f,.75f,.016f));
            Condensation();
            if (Dim > 0) Fill(12, 12, 936, 376, new(0,0,0,Dim));
            vertices = null;
        }

        // Water finding its way down the glass. Slow, with a pause where each drop gathers weight.
        void Condensation()
        {
            float clock = Application.isPlaying ? Time.unscaledTime : 4;
            for (int i = 0; i < 9; i++)
            {
                float pace = .035f + .017f * (i % 4), life = Mathf.Repeat(clock * pace + i * .377f, 1);
                float x = 44 + Mathf.Repeat(i * 227.3f + Mathf.Floor(clock * pace + i * .377f) * 131, 872);
                float fall = life < .35f ? 0 : (life - .35f) / .65f;
                float y = 372 - 338 * fall * fall;
                x += Mathf.Sin(y * .045f + i) * 5;
                float size = 2 + 1.6f * Mathf.Min(1, life / .35f);
                if (fall > 0) Line(new(x, y), new(x + Mathf.Sin(y * .045f + i + 1) * 3, Mathf.Min(372, y + 52)), 1.5f, new(.8f,.93f,.95f,.10f));
                Disc(new(x, y), size, new(.75f,.88f,.9f,.22f), 10);
                Disc(new(x - .8f, y + 1), size * .4f, new(1,1,1,.5f), 6);
            }
        }

        internal void Frame(Color wood, Color lining, int spacing = 36)
        {
            Fill(0, 0, 960, 400, wood);
            Panel(5, 5, 950, 390, Copper, Brass);
            Panel(7,7,946,386,new(.16f,.105f,.053f),new(.46f,.32f,.18f));
            Fill(12, 12, 936, 376, Copper);
            Fill(15, 15, 930, 370, Ink);
            Panel(19, 19, 922, 362, Color.Lerp(lining, Color.black, .52f), lining);
            Glow(new(480, 220), 430, new Color(.82f,.69f,.46f,.09f), .41f);
            for (int x = 40; x <= 920; x += 10)
            {
                float length = x % 50 == 0 ? 9 : 4;
                Fill(x, 20, 1, length, Copper);
                Fill(x, 380-length, 1, length, Copper);
            }
            for (int x = 32; x < 930; x += spacing) Line(new(x, 22), new(x, 378), 1, new(1, 1, 1, .028f));
            for (int y = 28; y < 375; y += spacing) Line(new(22, y), new(938, y), 1, new(1, 1, 1, .028f));
            foreach (float x in CornersX)
            {
                Screw(new(x, 12)); Screw(new(x, 388));
            }
        }

        static readonly float[] CornersX = { 12, 948 };
        void Screw(Vector2 at)
        {
            Disc(at + Vector2.down, 8, Ink, 12);
            Disc(at, 7, Copper, 12);
            Disc(at, 6, Ink, 12);
            Disc(at, 4, Brass, 12);
            Line(at + new Vector2(-3, -2), at + new Vector2(3, 2), 1.3f, Ink);
        }

        Vector2 MeshPoint(Vector2 point) => area.min + Vector2.Scale(area.size, point / Size);

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int start = vertices.currentVertCount;
            vertices.AddVert(MeshPoint(a), tint, Vector2.zero);
            vertices.AddVert(MeshPoint(b), tint, Vector2.zero);
            vertices.AddVert(MeshPoint(c), tint, Vector2.zero);
            vertices.AddVert(MeshPoint(d), tint, Vector2.zero);
            vertices.AddTriangle(start, start + 1, start + 2);
            vertices.AddTriangle(start, start + 2, start + 3);
        }

        internal void Panel(float x, float y, float width, float height, Color low, Color high)
        {
            int start = vertices.currentVertCount;
            vertices.AddVert(MeshPoint(new(x,y)), low, Vector2.zero);
            vertices.AddVert(MeshPoint(new(x,y+height)), high, Vector2.zero);
            vertices.AddVert(MeshPoint(new(x+width,y+height)), high, Vector2.zero);
            vertices.AddVert(MeshPoint(new(x+width,y)), low, Vector2.zero);
            vertices.AddTriangle(start, start+1, start+2);
            vertices.AddTriangle(start, start+2, start+3);
        }

        internal void Glow(Vector2 center, float radius, Color tint, float aspect = 1)
        {
            tint.a *= .69f;
            Color edge = tint;
            edge.a = 0;
            int start = vertices.currentVertCount;
            vertices.AddVert(MeshPoint(center), tint, Vector2.zero);
            for (int i = 0; i < 24; i++)
            {
                var offset = Polar(i * 15, radius);
                offset.y *= aspect;
                vertices.AddVert(MeshPoint(center + offset), edge, Vector2.zero);
                vertices.AddTriangle(start, start + 1 + (i + 1) % 24, start + 1 + i);
            }
        }

        internal void Fill(float x, float y, float width, float height, Color tint) =>
            Quad(new(x, y), new(x, y + height), new(x + width, y + height), new(x + width, y), tint);

        internal void Line(Vector2 from, Vector2 to, float thickness, Color tint)
        {
            Vector2 delta = to - from;
            Vector2 normal = new Vector2(-delta.y, delta.x).normalized * (thickness * .5f);
            Quad(from - normal, from + normal, to + normal, to - normal, tint);
        }

        internal void Disc(Vector2 center, float radius, Color tint, int segments = 24)
        {
            int start = vertices.currentVertCount;
            vertices.AddVert(MeshPoint(center), tint, Vector2.zero);
            for (int i = 0; i < segments; i++)
            {
                vertices.AddVert(MeshPoint(center + Polar(i * 360f / segments, radius)), tint, Vector2.zero);
                vertices.AddTriangle(start, start + 1 + (i + 1) % segments, start + 1 + i);
            }
        }

        internal void Ring(Vector2 center, float radius, float width, Color tint, int segments = 36)
        {
            for (int i = 0; i < segments; i++)
                Line(center + Polar(i * 360f / segments, radius), center + Polar((i + 1) * 360f / segments, radius), width, tint);
        }

        internal void Box(Vector2 center, Vector2 size, Color rim, Color fill)
        {
            Vector2 p = center - size * .5f;
            Panel(p.x, p.y, size.x, size.y, Color.Lerp(rim, Ink, .45f), rim);
            if (rim == Bone) Fill(p.x, p.y + size.y - 5, size.x, 5, Bone);
            Panel(p.x + 2, p.y + 2, size.x - 4, size.y - 4, fill, Color.Lerp(fill, rim, .11f));
        }

        internal void Gear(Vector2 center, float radius, float angle, Color tint)
        {
            int teeth = Mathf.Max(8, Mathf.RoundToInt(radius / 3));
            Color shadow = Color.Lerp(tint, Ink, .68f);
            Color highlight = Color.Lerp(tint, Bone, .65f);
            Disc(center + Vector2.down * 4, radius, new Color(0,0,0,.48f), 40);
            for (int i = 0; i < teeth; i++)
            {
                float phase = angle + 360f * i / teeth;
                var tip = center + Polar(phase, radius + 2);
                Line(center + Polar(phase, radius * .78f), tip, 7, tint);
                Line(tip - Polar(phase, 2), tip, 6, highlight);
            }
            Disc(center, radius - 4, shadow, 40);
            Disc(center + Vector2.up, radius - 6, tint, 40);
            Disc(center, radius * .68f, Ink, 36);
            Ring(center, radius * .72f, 2, highlight);
            for (int i = 0; i < 6; i++)
            {
                Vector2 end = center + Polar(angle + i * 60, radius * .73f);
                Line(center, end, radius * .18f, shadow);
                Line(center + Vector2.up, end + Vector2.up, radius * .12f, tint);
            }
            Disc(center, radius * .33f, shadow);
            Disc(center + Vector2.up, radius * .29f, highlight, 8);
            Disc(center, 5, Ink, 12);
            Line(center - Polar(angle, 4), center + Polar(angle, 4), 1.6f, Brass);
        }

        internal void Arrow(Vector2 at, Vector2 dir, float radius, Color tint)
        {
            var arm = new Vector2(-dir.y, dir.x) * (radius * .55f);
            Line(at - dir * radius, at + dir * radius, 4, tint);
            Line(at + arm, at + dir * radius, 4, tint);
            Line(at - arm, at + dir * radius, 4, tint);
        }

        internal static Vector2 Polar(float degrees, float radius)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new(Mathf.Cos(radians) * radius, Mathf.Sin(radians) * radius);
        }

        Vector2 BoardPoint(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out var local);
            Rect rect = rectTransform.rect;
            return Vector2.Scale((local - rect.min) / rect.size, Size);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!AcceptInput || e.button != PointerEventData.InputButton.Left) return;
            pressed = true;
            pointer = BoardPoint(e);
            Game.Point(pointer, false);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!pressed || e.button != PointerEventData.InputButton.Left) return;
            pressed = false;
            if (AcceptInput) Game.Point(BoardPoint(e), true);
            Game.StopPointer();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!AcceptInput || !pressed) return;
            Vector2 next = BoardPoint(e);
            Game.Drag(pointer, next);
            pointer = next;
        }
    }
}
