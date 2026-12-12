using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    internal sealed class CranePortrait : RawImage
    {
        // Fade the cropped coat into the fog without a second texture or a custom shader.
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect=GetPixelAdjustedRect();
            const int strips=16;
            for(int i=0;i<=strips;i++)
            {
                float u=i/(float)strips;
                float x=rect.xMin+rect.width*u;
                var tint=color;
                tint.a*=Mathf.SmoothStep(0,1,u/.33f);
                mesh.AddVert(new(x,rect.yMin),tint,new Vector2(u,0));
                mesh.AddVert(new(x,rect.yMax),tint,new Vector2(u,1));
                if(i==0) continue;
                int j=2*i;
                mesh.AddTriangle(j-2,j-1,j);
                mesh.AddTriangle(j,j-1,j+1);
            }
        }
    }
}
