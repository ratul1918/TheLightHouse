using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLightHouse
{
    internal sealed class ArcadeBoard : MaskableGraphic, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        internal static readonly Color Ink = new Color32(12, 22, 25, 255);
        internal static readonly Color Brass = new Color32(190, 148, 85, 255);
        internal static readonly Color Copper = new Color32(132, 86, 49, 255);
        internal static readonly Color Green = new Color32(125, 224, 162, 255);
        internal static readonly Color Red = new Color32(225, 105, 87, 255);
        internal static readonly Color Bone = new Color32(233, 217, 174, 255);
        internal static readonly Vector2 Size = new(960, 400);

        internal ArcadeChallenge Game { get; set; }
        internal bool AcceptInput { get; set; }
        VertexHelper vertices;
        Vector2 pointer;
        Rect area;
        bool pressed;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Game == null) return;
            vertices = vh;
            area = rectTransform.rect;
            Fill(0, 0, 960, 400, Ink);
            Game.Draw(this);
            vertices = null;
        }

        internal void Frame(Color wood, Color lining, int spacing = 36)
        {
            Fill(0, 0, 960, 400, wood);
            Fill(10, 10, 940, 380, Brass);
            Fill(12, 12, 936, 376, Copper);
            Fill(18, 18, 924, 364, lining);
            for (int x = 32; x < 930; x += spacing) Line(new(x, 22), new(x, 378), 1, new(1, 1, 1, .055f));
            for (int y = 28; y < 375; y += spacing) Line(new(22, y), new(938, y), 1, new(1, 1, 1, .055f));
            foreach (float x in CornersX)
            {
                Screw(new(x, 12)); Screw(new(x, 388));
            }
        }

        static readonly float[] CornersX = { 12, 948 };
        void Screw(Vector2 at)
        {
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
            Fill(p.x, p.y, size.x, size.y, rim);
            Fill(p.x + 2, p.y + 2, size.x - 4, size.y - 4, fill);
        }

        internal void Gear(Vector2 center, float radius, float angle, Color tint)
        {
            int teeth = Mathf.Max(8, Mathf.RoundToInt(radius / 3));
            for (int i = 0; i < teeth; i++)
            {
                float phase = angle + 360f * i / teeth;
                Line(center + Polar(phase, radius * .89f), center + Polar(phase, radius + 2), 7, tint);
            }
            Disc(center, radius - 4, tint);
            Ring(center, radius * .66f, 2, Ink);
            for (int i = 0; i < 4; i++) Disc(center + Polar(angle + i * 90, radius * .46f), radius * .12f, Ink, 12);
            Disc(center, 6, Ink, 12);
            Line(center + new Vector2(-5, 0), center + new Vector2(5, 0), 1, Brass);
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
