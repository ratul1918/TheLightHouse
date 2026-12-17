using UnityEngine;

namespace TheLightHouse
{
    // The human visual is borrowed from the existing actor. Its navigation root never moves.
    [DefaultExecutionOrder(125)]
    public sealed class CraneMemory : MonoBehaviour
    {
        [SerializeField] Vector3 rememberedPlace = new(-2.84f,.17f,-27.24f);
        [SerializeField] Vector3 childEye = new(-2.36f,1.23f,-28.47f);
        [SerializeField, Range(-65f,65f)] float faceTurn = -35f;
        CraneAnimation actor;
        [SerializeField, Range(0,8)] float leanTowardChild=4.5f;
        Transform human, head, chest;
        GameObject previous;
        Vector3 position;
        Quaternion rotation, headRest;
        bool calibrated;
        ActorBalance balance;
        Camera eye;
        Animator rig;
        float started;
        AnimatorCullingMode priorCulling;
        public bool Showing => human;

        void Awake() => actor = FindAnyObjectByType<CraneAnimation>();

        internal bool Recall(Camera camera)
        {
            if (!actor || !actor.isActiveAndEnabled || !actor.HumanVisual || !camera || human) return false;
            previous = actor.PresentedVisual;
            actor.SelectVisual(null);
            human = actor.HumanVisual.transform;
            position = human.localPosition;
            rotation = human.localRotation;
            rig = human.GetComponentInChildren<Animator>();
            if (!rig || !rig.isHuman || !rig.isInitialized || !rig.HasState(0,Animator.StringToHash("Base Layer.Locomotion")))
            {
                Restore();
                return false;
            }
            priorCulling = rig.cullingMode;
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            eye = camera;
            chest = rig.GetBoneTransform(HumanBodyBones.Chest);
            head = rig.GetBoneTransform(HumanBodyBones.Head);
            balance=new ActorBalance(rig);
            calibrated = FacialGaze.Calibrate(rig,head,out headRest);
            started = Time.time;
            actor.Remembering = true;
            rig.SetFloat("Speed",0);
            rig.Play("Base Layer.Locomotion",0,0);
            rig.Update(0);
            LateUpdate();
            return true;
        }

        void LateUpdate()
        {
            if (!human || !eye || !actor) return;
            float time = Time.time - started;
            Vector3 toChild = childEye-rememberedPlace;
            human.SetPositionAndRotation(rememberedPlace,Quaternion.LookRotation(Vector3.ProjectOnPlane(toChild,Vector3.up))*Quaternion.Euler(0,faceTurn,0)*rotation);
            float nod = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,2.6f,time));
            bool reduced=CinematicView.Current && CinematicView.Current.Reduced;
            if (!reduced && chest && Time.deltaTime>0)
            {
                balance.Recognition(human,nod);
                float settle=nod*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.4f,6.1f,time)));
                var right=Vector3.Cross(Vector3.up,toChild).normalized;
                chest.rotation=Quaternion.AngleAxis(leanTowardChild*settle+.7f*Mathf.Sin(time*1.5f),right)*chest.rotation;
            }
            if (calibrated && head && Time.deltaTime>0)
            {
                var contact = Quaternion.LookRotation(childEye-head.position) * headRest;
                head.rotation = Quaternion.Slerp(head.rotation,contact,.45f+nod*.52f);
            }
            actor.FocusEyes(childEye,1);
            float breath = CinematicView.Current && CinematicView.Current.Reduced ? 0 : Mathf.Sin(time*1.45f);
            Vector3 gaze = rememberedPlace + Vector3.up*(1.55f+.035f*nod+.005f*breath);
            eye.transform.SetPositionAndRotation(childEye,Quaternion.LookRotation(gaze-childEye));
        }

        internal void Restore()
        {
            if (!human) return;
            if (eye && rig) rig.cullingMode = priorCulling;
            human.SetLocalPositionAndRotation(position,rotation);
            human = head = null;
            if (actor)
            {
                actor.Remembering = false;
                actor.SelectVisual(previous == actor.HumanVisual ? null : previous);
            }
            previous = null;
            eye = null;
        }

        void OnDisable() => Restore();
    }
}
