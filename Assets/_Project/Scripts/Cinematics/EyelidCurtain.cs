using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    // Two curved strips and feathered rims, in viewport units. No captured frame or camera pass.
    public sealed class EyelidCurtain : Graphic
    {
        const int Segments = 48;
        float upper, lower, progress;

        internal static EyelidCurtain Create(Transform owner)
        {
            var root = new GameObject("Daniel's eyelids", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(owner, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            var go = new GameObject("Lids", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(root.transform, false);
            var graphic = go.AddComponent<EyelidCurtain>();
            graphic.raycastTarget = false;
            graphic.rectTransform.anchorMin = Vector2.zero;
            graphic.rectTransform.anchorMax = Vector2.one;
            graphic.rectTransform.offsetMin = graphic.rectTransform.offsetMax = Vector2.zero;
            graphic.enabled = false;
            return graphic;
        }

        Text words;
        void Say(bool show)
        {
            if (!words)
            {
                if (!show) return;
                words = new GameObject("Skip words", typeof(RectTransform)).AddComponent<Text>();
                words.transform.SetParent(transform, false);
                words.font = Resources.Load<Font>("Interface/Inter") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                words.text = "Keep holding to skip";
                words.alignment = TextAnchor.LowerCenter;
                words.horizontalOverflow = HorizontalWrapMode.Overflow;
                words.verticalOverflow = VerticalWrapMode.Overflow;
                words.color = new Color32(232, 215, 174, 255);
                words.raycastTarget = false;
                words.rectTransform.anchorMin = words.rectTransform.anchorMax = new(.5f, .104f);
                words.rectTransform.pivot = new(.5f, 0);
                words.rectTransform.anchoredPosition = Vector2.zero;
            }
            if (show) words.fontSize = Mathf.Max(12, Mathf.RoundToInt(rectTransform.rect.height * .019f));
            words.enabled = show;
        }

        internal void Set(float closure, float held)
        {
            // A tap of the key drew a loose dash at the foot of the picture. Wait until it is meant.
            if (held < .22f) held = 0;
            Say(held > 0);
            float top = closure * closure * (3 - 2 * closure);
            float bottom = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.98f,closure));
            enabled = top > 0 || held > 0;
            if (upper == top && lower == bottom && progress == held) return;
            upper = top;
            lower = bottom;
            progress = held;
            if (enabled) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            if (upper > 0) Lid(mesh,r,true,upper);
            if (lower > 0) Lid(mesh,r,false,lower);
            if (progress <= 0) return;
            Plate(mesh,r);
            Bar(mesh,r,1,new Color32(30,34,38,210));
            Bar(mesh,r,progress,new Color32(232,215,174,255));
        }

        // A dark ground behind the words, feathered at both ends.
        static void Plate(VertexHelper mesh, Rect r)
        {
            float[] across = { .39f, .43f, .57f, .61f };
            int n = mesh.currentVertCount;
            for (int i = 0; i < 4; i++)
            {
                var ink = new Color32(6, 12, 16, (byte)(i is 0 or 3 ? 0 : 242));
                float x = r.xMin + r.width * across[i];
                mesh.AddVert(new(x, r.yMin + r.height * .080f), ink, Vector2.zero);
                mesh.AddVert(new(x, r.yMin + r.height * .135f), ink, Vector2.zero);
                if (i == 0) continue;
                int k = n + i * 2;
                mesh.AddTriangle(k - 2, k - 1, k + 1);
                mesh.AddTriangle(k - 2, k + 1, k);
            }
        }

        static void Bar(VertexHelper mesh, Rect r, float amount, Color32 color)
        {
            int n = mesh.currentVertCount;
            float x = r.xMin + r.width * .44f, y = r.yMin + r.height * .092f;
            float w = r.width * .12f * amount, h = Mathf.Max(3, r.height * .004f);
            mesh.AddVert(new(x,y),color,Vector2.zero);
            mesh.AddVert(new(x,y+h),color,Vector2.zero);
            mesh.AddVert(new(x+w,y+h),color,Vector2.zero);
            mesh.AddVert(new(x+w,y),color,Vector2.zero);
            mesh.AddTriangle(n,n+1,n+2);
            mesh.AddTriangle(n,n+2,n+3);
        }

        // Both lids meet on the same shallow, slightly tilted crease. The upper lid
        // travels farther. The edge loses focus well before it covers the pupil.
        static readonly float[] profile = { 0, .09f, .23f, .40f, .62f, .84f, 1 };
        static readonly byte[] opacity = { 255, 240, 199, 130, 54, 11, 0 };

        static void Lid(VertexHelper mesh, Rect r, bool top, float amount)
        {
            float direction = top ? -1 : 1;
            float outer = top ? r.yMax : r.yMin;
            float haze = Mathf.Min(1,amount*4) * (top ? .205f : .145f);
            int stride = profile.Length+1;
            for (int i=0;i<=Segments;i++)
            {
                float u = i/(float)Segments;
                float x = r.xMin + r.width*u;
                float a = 2*u-1;
                float corner = a*a*(.72f+.28f*a*a);
                float crease = .311f+.052f*corner-.018f*a;
                float travel = (top ? 1-crease : crease)+.018f;
                float sweep = amount*(1-amount)*(top ? .88f : .49f);
                float y = outer+direction*r.height*(travel*amount+corner*sweep);
                int start = mesh.currentVertCount;
                mesh.AddVert(new(x,outer),new Color32(2,2,3,255),Vector2.zero);
                for(int j=0;j<profile.Length;j++)
                {
                    float h=y+direction*r.height*haze*profile[j];
                    mesh.AddVert(new(x,h),new Color32(5,3,4,opacity[j]),Vector2.zero);
                    if(i==0) continue;
                    int k=start+j;
                    mesh.AddTriangle(k-stride,k-stride+1,k);
                    mesh.AddTriangle(k,k-stride+1,k+1);
                }
            }
        }
    }
}
