using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    internal sealed class InjuryEdges : MaskableGraphic
    {
        const int Steps = 48;
        float stain, flash;
        Vector2 direction;
        internal void Draw(float persistent, float transient, Vector2 source)
        {
            if (Mathf.Approximately(stain, persistent) && Mathf.Approximately(flash, transient) && direction == source) return;
            stain = persistent;
            flash = transient;
            direction = source;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (stain + flash <= 0) return;
            Rect box = rectTransform.rect;
            for (int i = 0; i <= Steps; i++)
            {
                float angle = i * 2 * Mathf.PI / Steps;
                Vector2 radial = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 rim = radial / Mathf.Max(Mathf.Abs(radial.x), Mathf.Abs(radial.y));
                float weight = direction == Vector2.zero ? 1 : Mathf.Clamp01(.32f + Vector2.Dot(radial, direction));
                float variation = Mathf.PerlinNoise(4 + radial.x * 9, 4 + radial.y * 9);
                float opacity = (stain + flash * weight) * (.7f + variation * .5f);
                Vector2 delta = Vector2.Scale(rim, box.size) * .5f;
                mesh.AddVert(box.center + delta, new Color(.34f,.018f,.012f,opacity), Vector2.zero);
                mesh.AddVert(box.center + delta * (.83f - variation * .22f), Color.clear, Vector2.zero);
                int n = 2 * i;
                if (n == 0) continue;
                mesh.AddTriangle(n-2,n-1,n);
                mesh.AddTriangle(n,n-1,n+1);
            }
        }
    }
}
