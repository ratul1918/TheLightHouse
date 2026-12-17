using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ChartSymbol : MaskableGraphic
    {
        internal enum Shape { Bearing, Objective, Steps }
        internal Shape shape;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float w=rectTransform.rect.width*.43f,h=rectTransform.rect.height*.43f;
            void Triangle(Vector2 a,Vector2 b,Vector2 c,Color32 ink)
            {
                int n=mesh.currentVertCount;
                mesh.AddVert(a,ink,Vector2.zero);mesh.AddVert(b,ink,Vector2.zero);mesh.AddVert(c,ink,Vector2.zero);
                mesh.AddTriangle(n,n+1,n+2);
            }
            void Symbol(float s,Color32 ink)
            {
                float x=w*s,y=h*s;
                if(shape==Shape.Bearing)
                    Triangle(new(0,y),new(x*.74f,-y*.8f),new(-x*.74f,-y*.8f),ink);
                else if(shape==Shape.Objective)
                {
                    Triangle(new(0,y),new(x*.78f,0),new(0,-y),ink);
                    Triangle(new(0,y),new(0,-y),new(-x*.78f,0),ink);
                }
                else for(int i=-1;i<=1;i++)
                {
                    float low=i*y*.56f;
                    Triangle(new(-x,low),new(x,low),new(x,low+y*.23f),ink);
                    Triangle(new(-x,low),new(x,low+y*.23f),new(-x,low+y*.23f),ink);
                }
            }
            Symbol(1,new Color32(11,17,23,245));Symbol(.74f,color);
        }
    }
}
