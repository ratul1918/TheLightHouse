using UnityEngine;

namespace TheLightHouse
{
    internal sealed class FacialGaze
    {
        readonly Transform head;
        readonly Quaternion toFace;
        readonly System.Random sequence;
        float dwell;
        Vector2 fixation;
        internal Vector2 Left { get; private set; }
        internal Vector2 Right { get; private set; }

        internal FacialGaze(Animator rig,bool ferry)
        {
            sequence=new System.Random(ferry ? 543 : 781);
            if(!rig.isHuman || !rig.isInitialized) return;
            head=rig.GetBoneTransform(HumanBodyBones.Head);
            if(!Calibrate(rig,head,out var rest)) { head=null; return; }
            toFace=Quaternion.Inverse(rest);
        }

        // Imported avatars have different local head axes. Recover the face basis once.
        internal static bool Calibrate(Animator rig,Transform head,out Quaternion headRest)
        {
            headRest=Quaternion.identity;
            var skin=rig.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if(!head || !skin || !skin.sharedMesh) return false;
            var bones=skin.bones;
            var bind=skin.sharedMesh.bindposes;
            int face=System.Array.IndexOf(bones,head);
            int left=System.Array.IndexOf(bones,rig.GetBoneTransform(HumanBodyBones.LeftUpperArm));
            int right=System.Array.IndexOf(bones,rig.GetBoneTransform(HumanBodyBones.RightUpperArm));
            int hips=System.Array.IndexOf(bones,rig.GetBoneTransform(HumanBodyBones.Hips));
            if(face<0 || hips<0 || left<0 || right<0 || bones.Length!=bind.Length) return false;
            var rest=bind[face].inverse;
            Vector3 up=rest.GetColumn(3)-bind[hips].inverse.GetColumn(3);
            Vector3 across=bind[right].inverse.GetColumn(3)-bind[left].inverse.GetColumn(3);
            Vector3 front=Vector3.Cross(across,up);
            if(front.sqrMagnitude<1e-10f) return false;
            headRest=Quaternion.Inverse(Quaternion.LookRotation(front,up))*rest.rotation;
            return true;
        }

        internal void Follow(Vector3 target,float attention,bool reduced)
        {
            if(!head || Time.deltaTime<=0) return;
            var local=Quaternion.Inverse(head.rotation*toFace)*(target-head.position);
            float dt=Time.deltaTime;
            dwell-=dt;
            if(dwell<=0)
            {
                float Next() => (float)sequence.NextDouble();
                dwell=Mathf.Lerp(.48f,1.78f,Next());
                fixation=new Vector2(Next()-.5f,Next()-.64f)*Mathf.Lerp(.58f,.24f,attention);
            }
            float focus=attention*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,.72f,local.normalized.z));
            Vector2 Aim(float side)
            {
                // Interocular separation in metres. Limit convergence for very near cameras.
                var ray=local-new Vector3(side*.0315f,.085f,.083f);
                float distance=Mathf.Max(.48f,ray.z);
                var turn=new Vector2(ray.x*2.8f,ray.y*4.1f)/distance;
                // Suppress saccades when disengaged and keep combined eye travel inside the socket.
                Vector2 offset = reduced ? Vector2.zero : fixation * focus;
                return Vector2.ClampMagnitude(Vector2.ClampMagnitude(turn,.83f)*focus + offset,.90f);
            }
            Left=Vector2.Lerp(Left,Aim(-1),1-Mathf.Exp(-dt*29));
            Right=Vector2.Lerp(Right,Aim(1),1-Mathf.Exp(-dt*26));
        }
    }
}
