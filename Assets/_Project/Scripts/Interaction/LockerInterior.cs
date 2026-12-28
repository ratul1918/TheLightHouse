using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    // World-space inner leaves. The cabinet's exterior remains the sole collision owner.
    internal sealed class LockerInterior : MonoBehaviour
    {
        [SerializeField,Min(.1f)] float seconds=.36f;
        [SerializeField,Range(20,88)] float opening=72;
        Transform frame, left, right;
        Material wood;
        readonly SphericalHarmonicsL2[] bounce=new SphericalHarmonicsL2[1];
        float amount;
        bool closing;

        readonly CombineInstance[] boards=new CombineInstance[11];
        Mesh cube;
        int pieces;
        HidingSpot spot;
        Transform stalker;
        MeshRenderer port,starboard;
        MaterialPropertyBlock finish;
        float impulse, shadowLeft, shadowRight, sway, previousRange;
        bool inspected;
        static readonly int Tint=Shader.PropertyToID("_BaseColor");

        void Piece(Transform parent,Vector3 at,Vector3 size,float angle=0)
        {
            boards[pieces++]=new CombineInstance { mesh=cube,transform=Matrix4x4.TRS(at,Quaternion.Euler(angle,0,0),size) };
        }

        Transform Leaf(int side)
        {
            var hinge=new GameObject("Inner hinge").transform;
            hinge.SetParent(frame,false);
            hinge.localPosition=new(side*.51f,0,.42f);
            Piece(hinge,new(-side*.059f,0,0),new(.118f,1.42f,.054f));
            Piece(hinge,new(-side*.478f,0,0),new(.048f,1.42f,.048f));
            for(int i=-3;i<=3;i++)
                Piece(hinge,new(-side*.285f,i*.12f+.06f,0),new(.35f,.039f,.041f),-16);
            Piece(hinge,new(-side*.285f,.57f,0),new(.35f,.28f,.05f));
            Piece(hinge,new(-side*.285f,-.51f,0),new(.35f,.37f,.05f));
            var mesh=new Mesh { name="Locker louvres" };
            mesh.CombineMeshes(boards);
            pieces=0;
            hinge.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var surface=hinge.gameObject.AddComponent<MeshRenderer>();
            surface.shadowCastingMode=ShadowCastingMode.Off;
            surface.sharedMaterial=wood;
            surface.lightProbeUsage=LightProbeUsage.CustomProvided;
            if(side<0)port=surface; else starboard=surface;
            return hinge;
        }
        internal void Enter(Camera eye,Quaternion facing,HidingSpot owner,Transform pursuer)
        {
            spot=owner;
            stalker=pursuer;
            impulse=shadowLeft=shadowRight=sway=0;
            inspected=false;
            if(!frame)
            {
                cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                var source=GetComponentInChildren<MeshRenderer>();
                wood=source && source.sharedMaterial ? source.sharedMaterial : Resources.GetBuiltinResource<Material>("Default-Material.mat");
                finish=new MaterialPropertyBlock();
                frame=new GameObject("Locker interior").transform;
                frame.SetParent(transform,false);
                var scale=transform.lossyScale;
                frame.localScale=new(1/scale.x,1/scale.y,1/scale.z);
                left=Leaf(-1);right=Leaf(1);
            }
            // Keep soft reflected light on the near slat edges. The searcher
            // still cuts this fill on the appropriate leaf as he crosses.
            bounce[0]=RenderSettings.ambientProbe;
            bounce[0].AddAmbientLight(new Color(.082f,.094f,.103f));
            finish.CopySHCoefficientArraysFrom(bounce);
            frame.SetPositionAndRotation(eye.transform.position,facing);
            frame.gameObject.SetActive(true);
            closing=true;
            enabled=true;
            Pose();
        }
        internal void Open(){closing=false;enabled=true;}
        void OnEnable()=>GameEvents.AudioCueRequested+=Step;
        void OnDisable()=>GameEvents.AudioCueRequested-=Step;
        void Step(AudioCueEvent cue)
        {
            if(!closing || !spot || !spot.CloseBreathing || cue.Id is not ("crane.drag" or "crane.stairs"))return;
            impulse=Mathf.Max(impulse,.46f*Mathf.Clamp01(1-Vector3.Distance(cue.Position,frame.position)/4));
        }
        void Shade(MeshRenderer leaf,ref float dim,float amountOff)
        {
            if(!wood || !wood.HasProperty(Tint))return;
            float next=Mathf.MoveTowards(dim,amountOff,Time.deltaTime*3.5f);
            if(dim==next && amount==1 && previousRange==1)return;
            dim=next;
            finish.SetColor(Tint,Color.Lerp(new Color(.11f,.075f,.045f),new Color(.39f,.31f,.226f),amount*amount)*(1-.78f*dim));
            leaf.SetPropertyBlock(finish);
        }
        void Pose()
        {
            float turn=Mathf.SmoothStep(opening,0,amount);
            if(closing && amount>.78f && !(CinematicView.Current && CinematicView.Current.Reduced))
                turn+=1.3f*Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.78f,1,amount));
            bool reduced=CinematicView.Current && CinematicView.Current.Reduced;
            bool checking=closing && spot && spot.BeingChecked;
            if(checking && !inspected) impulse=1;
            inspected=checking;
            impulse=Mathf.MoveTowards(impulse,0,Time.deltaTime*2.6f);
            sway=Mathf.MoveTowards(sway,closing && spot && !spot.HoldingBreath ? 1 : 0,Time.deltaTime*3);
            float flutter=reduced ? 0 : amount*(.21f*sway*Mathf.Sin(Time.time*2.06f)+1.28f*impulse*Mathf.Sin(impulse*19));
            turn+=flutter;
            // Attenuate only the leaf between the actual searcher and the eye.
            // The open strips show the real scene and actor, including their shadows.
            float side=0, shade=0;
            if(closing && spot && spot.CloseBreathing && stalker)
            {
                var local=Quaternion.Inverse(frame.rotation)*(stalker.position-frame.position);
                side=local.x/Mathf.Max(.5f,local.z);
                shade=Mathf.InverseLerp(4,.65f,local.magnitude)*Mathf.InverseLerp(-.2f,.38f,local.z);
            }
            Shade(port,ref shadowLeft,shade*Mathf.Clamp01(1-Mathf.Abs(side+.43f)));
            Shade(starboard,ref shadowRight,shade*Mathf.Clamp01(1-Mathf.Abs(side-.43f)));
            previousRange=amount;
            left.localRotation=Quaternion.Euler(0,-turn,0);
            right.localRotation=Quaternion.Euler(0,turn+3f*Mathf.Sin(Mathf.PI*amount),0);
        }
        void Update()
        {
            amount=Mathf.MoveTowards(amount,closing?1:0,Time.deltaTime/seconds);
            Pose();
            if(!closing && amount==0)frame.gameObject.SetActive(false);
            if(!closing && amount==0)enabled=false;
        }
        void OnDestroy()
        {
            if(left)Destroy(left.GetComponent<MeshFilter>().sharedMesh);
            if(right)Destroy(right.GetComponent<MeshFilter>().sharedMesh);
        }
    }
}
