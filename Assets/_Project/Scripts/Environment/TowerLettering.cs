using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    internal static class TowerLettering
    {
        // The built-in font shader ignores depth. Restrict these physical
        // stencils to the landing facing the viewer, never through the floor.
        static readonly MeshRenderer[] signs = new MeshRenderer[15];
        static int count;
        static float nextOcclusion;
        internal static void ShowNearby(Vector3 eye)
        {
            if(Time.unscaledTime<nextOcclusion)return;
            nextOcclusion=Time.unscaledTime+.067f;
            for (int i=0;i<count;i++)
            {
                var sign=signs[i];
                if(!sign) continue;
                var delta=sign.transform.position-eye;
                bool near=Mathf.Abs(delta.y)<2.25f && delta.sqrMagnitude<36 &&
                    Vector3.Dot(delta,sign.transform.forward)>.1f &&
                    !Physics.Linecast(eye,sign.transform.position-sign.transform.forward*.025f,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                if (near!=sign.enabled) sign.enabled=near;
            }
        }

        internal static void Install(Font font)
        {
            count=0;nextOcclusion=0;
            if(!font) return;
            Stamp("Floor 1 Door Lintel","G   •   POWER   /   ENTRY\n1  STUDY     2  QUARTERS     3  LANTERN",font);
            Stamp("Floor 2 Door Lintel","1   •   STUDY  /  STORES",font);
            Stamp("Floor 3 Door Lintel","2   •   KEEPER’S QUARTERS",font);
            // The stone vault obscures the lintel. Paint the rotating gate
            // below its upper hinge strap, using the real timber in both builds.
            Stamp("Keeper tower gate leaf","WEST   /   CELLAR",font);
            var leaf=GameObject.Find("Keeper tower gate leaf");
            if(leaf && leaf.TryGetComponent<MeshRenderer>(out var renderer) && renderer.sharedMaterial)
            {
                var material=renderer.sharedMaterial;
                var finish=new MaterialPropertyBlock();
                renderer.GetPropertyBlock(finish);
                if(material.HasProperty("_Smoothness")) finish.SetFloat("_Smoothness",.17f);
                if(material.HasProperty("_BaseColor")) finish.SetColor("_BaseColor",material.GetColor("_BaseColor")*new Color(.78f,.76f,.72f,1));
                renderer.SetPropertyBlock(finish);
            }
            Stamp("Cellar Arch Lintel Beam","CELLAR  ↓",font);
            // Mark the exposed turns on the stone liner, clear of both handrails.
            Mark(10,"2   /   QUARTERS   ↓",font);
            Mark(25,"↓  2   /   QUARTERS",font);
            Mark(40,"↓ 2   /   BREAKER   /   3 ↑",font);
            Mark(55,"↑   STANDBY DYNAMO",font);
            Mark(72,"3   •   LANTERN\nLADDER   /   BALCONY",font);
        }

        static void Fit(TextMesh text,MeshRenderer surface,float width,float height)
        {
            var ink=surface.localBounds.size;
            if(ink.x<.001f || ink.y<.001f)return;
            text.characterSize*=Mathf.Min(1f,width*.91f/ink.x,height*.79f/ink.y);
        }

        static void Mark(int index,string words,Font font)
        {
            var post=GameObject.Find("Upper Spiral Outer Stanchion "+index);
            if(!post || !post.transform.parent || post.transform.parent.Find(words))return;
            var pos=post.transform.localPosition;
            var radial=new Vector3(pos.x,0,pos.z).normalized;
            var text=new GameObject(words,typeof(TextMesh)).GetComponent<TextMesh>();
            text.transform.SetParent(post.transform.parent,false);
            text.transform.localPosition=radial*4.818f+Vector3.up*(pos.y+.95f);
            text.transform.localRotation=Quaternion.LookRotation(radial);
            text.font=font;
            text.anchor=TextAnchor.MiddleCenter;
            text.alignment=TextAlignment.Center;
            text.characterSize=.028f;
            text.fontSize=54;
            text.color=new Color32(218,195,146,255);
            text.text=words;
            var mesh=text.GetComponent<MeshRenderer>();
            signs[count++]=mesh;
            mesh.sharedMaterial=font.material;
            Fit(text,mesh,1.58f,index==72?.48f:.32f);
            mesh.shadowCastingMode=ShadowCastingMode.Off;
            mesh.receiveShadows=false;

            // Follow the same stanchions in baked and regenerated towers. No colliders.
            var iron=post.GetComponent<MeshRenderer>();
            var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if(!iron || !cube)return;
            void Part(string label, Vector3 offset, Vector3 size)
            {
                var piece=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
                piece.transform.SetParent(text.transform,false);
                piece.transform.localPosition=offset;
                piece.transform.localScale=size;
                piece.GetComponent<MeshFilter>().sharedMesh=cube;
                var surface=piece.GetComponent<MeshRenderer>();
                surface.sharedMaterial=iron.sharedMaterial;
                surface.shadowCastingMode=ShadowCastingMode.Off;
            }
            Part("Enamel backing",new(0,0,.065f),new(1.58f,index==72?.48f:.32f,.086f));
            if(index!=40)return;
            Part("Breaker case",new(0,-.37f,.051f),new(.44f,.4f,.16f));
            Part("Steel feed",new(0,.82f,.125f),new(.041f,1.42f,.042f));
            Part("Isolator",new(.14f,-.37f,-.055f),new(.062f,.14f,.065f));
        }

        static void Stamp(string name,string words,Font font)
        {
            var beam=GameObject.Find(name);
            if(!beam || beam.transform.Find("Landing stencil"))return;
            foreach(int side in new[]{-1,1})
            {
                var label=new GameObject("Landing stencil",typeof(TextMesh));
                var t=label.transform;
                t.SetParent(beam.transform,false);
                bool west=name=="Keeper tower gate leaf";
                // Use the local XY face for every stencil. Correct its aspect
                // before placing the ink six millimetres off the surface.
                var scale=beam.transform.lossyScale;
                float width=scale.x, depth=scale.z;
                if(width<=0 || depth<=0 || scale.y<=0){Object.Destroy(label);return;}
                t.localPosition=new(0,west?.32f/scale.y:0,side*(.5f+.006f/depth));
                t.localRotation=Quaternion.Euler(0,side==1?180:0,0);
                t.localScale=new(1/width,1/scale.y,1/depth);
                var text=label.GetComponent<TextMesh>();
                if(west && side<0) words="TOWER   /   G";
                if(west && side>0) words="WEST   /   CELLAR";
                text.font=font;
                text.anchor=TextAnchor.MiddleCenter;
                text.alignment=TextAlignment.Center;
                text.fontSize=60;
                text.characterSize=west ? .017f : words.StartsWith("G") ? .014f : words.StartsWith("CELLAR") ? .027f : .018f;
                text.color=new Color32(231,209,161,255);
                text.text=words;
                var r=label.GetComponent<MeshRenderer>();
                signs[count++]=r;
                r.sharedMaterial=font.material;
                Fit(text,r,width,west?.19f:scale.y);
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.receiveShadows=false;
            }
        }
    }
}
