using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class KeeperBanner : MaskableGraphic
    {
        internal enum Style { Course, Notice, Instrument, Prompt, Title }
        internal static readonly Color Gold = new Color32(231, 190, 117, 255);
        internal static readonly Color Ivory = new Color32(249, 243, 224, 255);
        static readonly Color Ink = new Color32(6, 16, 21, 233);
        Style style;

        internal static void Mount(Transform root, Style type)
        {
            if (root.TryGetComponent<Image>(out var old)) old.enabled = false;
            if (type is not (Style.Title or Style.Course or Style.Prompt)) return;
            var rect = DeviceSkin.Rect(root, "Brass inlay", Vector2.zero, Vector2.one);
            rect.SetAsFirstSibling();
            var plate = rect.gameObject.AddComponent<KeeperBanner>();
            plate.style = type;
            plate.SetAllDirty();
            plate.raycastTarget = false;
        }

        internal static void Fit(TMP_Text label, Vector2 min, Vector2 max, int size, bool center = false)
        {
            var r = label.rectTransform;
            r.anchorMin = min;
            r.anchorMax = max;
            r.offsetMin = r.offsetMax = Vector2.zero;
            label.alignment = center ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            label.color = Ivory;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Min(16, size);
            label.fontSizeMax = size;
            label.raycastTarget = false;
        }

        internal static TMP_Text Caption(Transform root, TMP_Text source, string text, Vector2 min, Vector2 max)
        {
            var label = DeviceSkin.Rect(root, text, min, max).gameObject.AddComponent<TextMeshProUGUI>();
            if (source && source.font) label.font = source.font;
            Fit(label, min, max, 17);
            label.text = text;
            label.characterSpacing = 5;
            label.color = Gold;
            return label;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float w = r.width, h = r.height;
            if (w <= 0 || h <= 0) return;
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color left, Color right)
            {
                int v = mesh.currentVertCount;
                mesh.AddVert(r.min + a, left, Vector2.zero);
                mesh.AddVert(r.min + b, left, Vector2.zero);
                mesh.AddVert(r.min + c, right, Vector2.zero);
                mesh.AddVert(r.min + d, right, Vector2.zero);
                mesh.AddTriangle(v,v+1,v+2);
                mesh.AddTriangle(v,v+2,v+3);
            }
            void Band(float x, float end, float y, float height, Color a, Color b) =>
                Quad(new(x,y),new(x,y+height),new(end,y+height),new(end,y),a,b);
            Color clear = new(Ink.r,Ink.g,Ink.b,0);
            if(style is Style.Course or Style.Prompt)
            {
                // Feather the contrast behind text into the scene, with no enclosing frame.
                float[] xs=style==Style.Prompt ? new[]{.02f,.2f,.8f,.98f} : new[]{-.12f,0,.56f,1f};
                float[] ys={-.12f,.15f,.85f,1.12f};
                for(int row=0;row<4;row++)
                for(int column=0;column<4;column++)
                {
                    int v=mesh.currentVertCount;
                    var shade=Ink;
                    shade.a=row is 0 or 3 || column is 0 or 3 ? 0 : style==Style.Prompt ? .955f : .82f;
                    mesh.AddVert(r.min+new Vector2(w*xs[column],h*ys[row]),shade,Vector2.zero);
                    if(row==0||column==0)continue;
                    mesh.AddTriangle(v-5,v-1,v);
                    mesh.AddTriangle(v-5,v,v-4);
                }
                return;
            }
            Color fade = new(Gold.r,Gold.g,Gold.b,0);
            if (style == Style.Title)
            {
                const float edge = .3f;
                var shade = Ink;
                shade.a = .8f;
                Band(0,w*edge,0,h,clear,shade);
                Band(w*edge,w*(1-edge),0,h,shade,shade);
                Band(w*(1-edge),w,0,h,shade,clear);
                foreach (float y in new[]{0f,h-2})
                {
                    Band(w*.1f,w*.49f,y,1.6f,fade,Gold);
                    Band(w*.51f,w*.9f,y,1.6f,Gold,fade);
                    Quad(new(w*.5f-5,y),new(w*.5f,y+4),new(w*.5f+5,y),new(w*.5f,y-4),Gold,Gold);
                }
                return;
            }

            Band(0,w*.67f,0,h,Ink,Ink);
            Band(w*.67f,w,0,h,Ink,clear);
            Band(0,3,0,h,Gold,Gold);
            Band(0,w*.92f,h-1.5f,1.5f,Gold,fade);
        }
    }
}
