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
        float amount;
        bool closing;

        void Piece(Transform parent,Vector3 at,Vector3 size,float angle=0)
        {
            var board=GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name="Interior timber";
            var solid=board.GetComponent<Collider>();
            solid.enabled=false;
            Destroy(solid);
            board.transform.SetParent(parent,false);
            board.transform.localPosition=at;
            board.transform.localScale=size;
            board.transform.localRotation=Quaternion.Euler(angle,0,0);
            var surface=board.GetComponent<MeshRenderer>();
            surface.shadowCastingMode=ShadowCastingMode.Off;
            if(!wood)
            {
                var source=GetComponentInChildren<MeshRenderer>();
                wood=new Material(source && source.sharedMaterial ? source.sharedMaterial : surface.sharedMaterial);
                if(wood.HasProperty("_BaseColor"))wood.SetColor("_BaseColor",new Color(.11f,.075f,.045f));
            }
            surface.sharedMaterial=wood;
        }
        Transform Leaf(int side)
        {
            var hinge=new GameObject("Inner hinge").transform;
            hinge.SetParent(frame,false);
            hinge.localPosition=new(side*.51f,0,.42f);
            Piece(hinge,new(-side*.059f,0,0),new(.118f,1.42f,.054f));
            Piece(hinge,new(-side*.478f,0,0),new(.048f,1.42f,.048f));
            for(int i=-3;i<=3;i++)
                Piece(hinge,new(-side*.285f,i*.12f+.06f,0),new(.35f,.045f,.045f),-20);
            Piece(hinge,new(-side*.285f,.57f,0),new(.35f,.28f,.05f));
            Piece(hinge,new(-side*.285f,-.51f,0),new(.35f,.37f,.05f));
            return hinge;
        }
        internal void Enter(Camera eye,Quaternion facing)
        {
            if(!frame)
            {
                frame=new GameObject("Locker interior").transform;
                frame.SetParent(transform,false);
                var scale=transform.lossyScale;
                frame.localScale=new(1/scale.x,1/scale.y,1/scale.z);
                left=Leaf(-1);right=Leaf(1);
            }
            frame.SetPositionAndRotation(eye.transform.position,facing);
            frame.gameObject.SetActive(true);
            closing=true;
            enabled=true;
            Pose();
        }
        internal void Open(){closing=false;enabled=true;}
        void Pose()
        {
            float turn=Mathf.SmoothStep(opening,0,amount);
            left.localRotation=Quaternion.Euler(0,-turn,0);
            right.localRotation=Quaternion.Euler(0,turn,0);
        }
        void Update()
        {
            amount=Mathf.MoveTowards(amount,closing?1:0,Time.deltaTime/seconds);
            Pose();
            if(!closing && amount==0)frame.gameObject.SetActive(false);
            if(amount==(closing?1:0))enabled=false;
        }
        void OnDestroy(){if(wood)Destroy(wood);}
    }
}
