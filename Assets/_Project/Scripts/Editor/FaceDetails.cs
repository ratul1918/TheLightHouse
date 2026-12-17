using System.IO;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal sealed partial class FaceSurface
    {
        // Swatch centres on a 256-cell grid of each original albedo atlas. The shore iris
        // uses the corresponding emissive texels, preserving the existing material and LODs.
        static Vector2 Swatch(int x,int y) => new((x+.5f)/256,(y+.5f)/256);

        // A short tonal ramp shades sockets and the more recessed lower teeth.
        static Vector2 Ramp(float x,float y) => new((x+.5f)/512,(y+.5f)/512);

        void FitDetails(string folder)
        {
            bool ferry=mesh.name=="Boatman Skin", shore=mesh.name.StartsWith("Crane Boss");
            var enamel=ferry ? Ramp(491.75f,147.75f) : shore ? Ramp(320,496) : Ramp(354,65);
            var lower=ferry ? Ramp(45,362) : shore ? Ramp(233,408) : Ramp(247,488);
            var tongue=ferry ? Swatch(199,252) : shore ? Swatch(238,231) : Swatch(13,59);
            var white=ferry ? Ramp(430.25f,290.25f) : Ramp(93,393);
            var iris=ferry ? Swatch(126,232) : shore ? Swatch(250,241) : Swatch(98,227);
            var pupil=ferry ? Swatch(219,106) : shore ? Swatch(4,193) : Swatch(153,53);
            string Part(string name) => Path.Combine(folder,name+".obj.txt");
            foreach(int side in new[]{-1,1})
            {
                var centre=side<0 ? left : right;
                if (!shore) Eye(Part("sclera"),centre,white,0);
                Eye(Part("iris"),centre,iris,1);
                Eye(Part("iris"),centre,pupil,2);
                if(!shore) Eye(Part("reflection"),centre,ferry ? Swatch(251,9) : Swatch(195,255),3);
                foreach(bool upper in new[]{true,false})
                {
                    Crown(Part("crown"),upper ? enamel : lower,side,upper,0,upper ? 7.5f : 5.8f);
                    Crown(Part("crown"),upper ? enamel : lower,side,upper,upper ? 7.5f : 5.8f,6);
                    Crown(Part("crown"),upper ? enamel : lower,side,upper,upper ? 13.5f : 11.8f,5);
                }
            }
            ReadSolid(Part("tongue"),v=>
            {
                float tip=Fade(-3,2,v.y)*(1-.45f*Mathf.Abs(v.x)/11);
                OralVertex(tongue,v.x,v.z+2.45f,-7.25f+v.y*.76f,0,tip,new(v.x*.02f,v.y*.09f,0));
            });
        }

        void Detail(Vector2 sample,float x,float y,float dz,Vector3 tilt)
        {
            float z=Depth(x,y,out int k);
            if(k<0) throw new InvalidDataException("Cannot project detail on "+mesh.name);
            points.Add(fromRest.MultiplyPoint3x4(new(x,y,z+dz)));
            uv.Add(sample);
            normals.Add((normals[k]+fromRest.MultiplyVector(tilt.normalized).normalized*tilt.magnitude).normalized);
            weights.Add(weights[k]);
            if(tangents.Count>0) tangents.Add(tangents[k]);
            foreach(var offsets in shapes.Values) offsets.Add(Vector3.zero);
        }

        void Drive(string name,Vector3 delta) => shapes[name][points.Count-1]=fromRest.MultiplyVector(delta);

        void Crown(string file,Vector2 enamel,int side,bool upper,float start,float width)
        {
            ReadSolid(file,v=>
            {
                float height=(upper ? -v.y : v.y)*.5f+.5f;
                float dx=side*(start+width*.5f)+v.x*(width*.48f-.18f*height);
                float arch=Mathf.Sqrt(1-dx*dx/(21*21));
                float length=start==0 ? 1 : start<10 ? .85f : .77f-.28f*Mathf.Abs(v.x);
                float gap=5.6f*arch;
                float y=-5.6f+(upper ? gap-.12f-2.8f*height*length : -gap+.28f+1.55f*height*length);
                float depth=(upper ? 3.27f : 3.04f)+.39f*v.z-.025f*Mathf.Abs(dx);
                var shade=enamel+Vector2.up*((.4f+4.6f*height)*arch/512);
                OralVertex(shade,dx,depth,y,(upper ? -1 : .5f)*height*arch,0,
                    new(v.x*.26f,v.y*.18f,0));
            });
        }

        void OralVertex(Vector2 sample,float dx,float depth,float jaw,float edge,float tip,Vector3 tilt)
        {
            Detail(sample,mouth.x+dx,mouth.y+slope*dx+LipCurve(dx),-1.7f,tilt);
            Drive("Interior",new(0,0,depth+1.7f));
            Drive("SpeechOpen",new(0,jaw,0));
            Drive("SpeechRound",new(-dx*.39f,0,4.7f));
            Drive("LipWide",new(dx*.18f,1.8f,0));
            if(edge!=0) Drive("TeethShow",new(0,edge,0));
            if(tip>0)
            {
                Drive("TongueLift",new(0,3.9f*tip,.18f*tip));
                Drive("TongueForward",new(0,.55f*tip,1.6f*tip));
            }
        }

        void Eye(string file,Vector2 centre,Vector2 sample,int layer)
        {
            bool isLeft=centre==left;
            string blink=isLeft ? "BlinkL" : "BlinkR";
            string suffix=isLeft ? "L" : "R";
            ReadSolid(file,v=>
            {
                float dx=v.x,dy=v.y;
                var shade=sample;
                if(layer==0)
                {
                    shade+=Vector2.up*((3+dy*.62f)/512);
                    dy=dy*.82f*(1-.26f*Mathf.Abs(dx)/13.4f)-.64f;
                }
                if(layer==1)
                {
                    dx*=1.15f;
                    dy=Mathf.Clamp(dy,-4.1f,3.1f);
                }
                if(layer==2) { dx*=.58f; dy*=.58f; }
                if(layer==3) { dx-=1.35f; dy+=1.08f; }
                float dz=layer switch { 0=>.06f+v.z, 1=>1.05f+v.z, 2=>1.61f+.55f*v.z, _=>2.06f+v.z };
                float x=centre.x+dx,y=centre.y+dy+slope*dx;
                Detail(shade,x,y,dz,new(dx*.052f,dy*.086f,0));
                Drive(blink,new(0,-dy*.65f,-3.2f));
                if(layer==0) return;
                float z=Depth(x,y,out _);
                Vector3 Travel(float u,float w)
                {
                    w+=slope*u;
                    float depth=Depth(x+u,y+w,out _);
                    return new(u,w,Mathf.Clamp(depth-z,-2.5f,2.5f));
                }
                Drive("GazeLeft"+suffix,Travel(-3.55f,0));
                Drive("GazeRight"+suffix,Travel(3.55f,0));
                Drive("GazeUp"+suffix,Travel(0,1.65f));
                Drive("GazeDown"+suffix,Travel(0,-1.65f));
            });
        }
    }
}
