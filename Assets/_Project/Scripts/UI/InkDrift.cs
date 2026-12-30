using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    /// <summary>
    /// Makes a printed page read as handwriting that is losing its keeper.
    /// Lines sink, letters lose their footing and some are traced twice.
    /// Presentation only. The label keeps its original text and layout.
    /// </summary>
    internal sealed class InkDrift : BaseMeshEffect
    {
        float strength;

        internal void Set(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, strength)) return;
            strength = value;
            if (graphic) graphic.SetVerticesDirty();
        }

        static float Noise(int seed) => Mathf.Repeat(Mathf.Sin(seed * 12.9898f) * 43758.547f, 1) * 2 - 1;

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || strength <= 0 || graphic is not Text label) return;
            int count = mesh.currentVertCount / 4;
            if (count == 0) return;
            float em = label.fontSize;
            float left = label.rectTransform.rect.xMin, width = Mathf.Max(1, label.rectTransform.rect.width);
            var corner = new UIVertex();
            var quad = new UIVertex[4];
            float previous = float.MaxValue;
            int line = -1;
            for (int i = 0; i < count; i++)
            {
                mesh.PopulateUIVertex(ref corner, i * 4);
                // A new line starts where the pen returns to the left margin.
                if (corner.position.x < previous - em * 2 || line < 0) line++;
                previous = corner.position.x;
                float along = Mathf.Clamp01((corner.position.x - left) / width);
                float sink = -along * em * .42f * strength * (.55f + .45f * Noise(line + 3));
                float jump = Noise(i + 11) * em * .055f * strength;
                float lean = Noise(i + 71) * em * .06f * strength;
                bool pressed = Noise(line * 31 + (int)(along * 9)) > 1 - strength * .55f;
                for (int v = 0; v < 4; v++)
                {
                    mesh.PopulateUIVertex(ref corner, i * 4 + v);
                    corner.position += new Vector3(v < 2 ? lean : 0, sink + jump);
                    quad[v] = corner;
                    // Ink thins toward the end of a stroke and pools under a heavy hand.
                    if (!pressed) corner.color.a = (byte)(corner.color.a * (1 - .16f * strength * (.5f + .5f * Noise(i + 5))));
                    mesh.SetUIVertex(corner, i * 4 + v);
                }
                if (!pressed) continue;
                var offset = new Vector3(em * .045f, -em * .035f) * strength;
                for (int v = 0; v < 4; v++)
                {
                    quad[v].position += offset;
                    quad[v].color.a = (byte)(quad[v].color.a * .55f);
                }
                mesh.AddUIVertexQuad(quad);
            }
        }
    }
}
