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
        [SerializeField, Range(0,.3f)] float initialGazeDrop = .16f;
        [SerializeField, Min(.1f)] float recognitionSeconds = 1.25f;
        [SerializeField,Range(0,7)] float answeringNod=3.5f;
        [SerializeField, Range(0,1)] float portraitWeight = .64f;
        [SerializeField, Range(0,2)] float reflectedLight = .55f;
        [SerializeField, Min(.5f)] float fillRadius = 1.65f;
        [SerializeField] Color fillTint = new(1,.82f,.65f);
        [SerializeField,Range(0,35)] float armSettleDegrees=23;
        Transform leadingArm, leadingElbow;
        Vector3 portraitOffset;
        Light fill;
        Transform human, head, chest, originalParent;
        Vector3 originalScale;
        int originalIndex;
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
            // The hunter may still turn between the navigation and camera updates.
            originalParent = human.parent;
            originalScale = human.localScale;
            originalIndex = human.GetSiblingIndex();
            human.SetParent(null, true);
            priorCulling = rig.cullingMode;
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            eye = camera;
            chest = rig.GetBoneTransform(HumanBodyBones.Chest);
            head = rig.GetBoneTransform(HumanBodyBones.Head);
            leadingArm=rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leadingElbow=rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            balance=new ActorBalance(rig);
            calibrated = FacialGaze.Calibrate(rig,head,out headRest);
            started = Time.time;
            actor.Remembering = true;
            rig.SetFloat("Speed",0);
            rig.Play("Base Layer.Locomotion",0,0);
            rig.Update(0);
            portraitOffset = Vector3.zero;
            LateUpdate();
            if (head)
            {
                // Sample once so breathing and nods never move the camera with the skull.
                Vector3 aim = rememberedPlace + Vector3.up * 1.55f;
                portraitOffset = (head.position - Vector3.up * .12f - aim) * portraitWeight;
                if (reflectedLight > 0)
                {
                    fill = new GameObject("Remembered lantern bounce").AddComponent<Light>();
                    fill.type = LightType.Point;
                    fill.shadows = LightShadows.None;
                    fill.range = fillRadius;
                    fill.color = fillTint;
                    fill.intensity = reflectedLight;
                    fill.transform.position = Vector3.Lerp(head.position,childEye,.60f);
                }
            }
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
            float recognition = reduced ? 1 : Mathf.SmoothStep(0,1,time/recognitionSeconds);
            // Lower the reaching arm as recognition settles, preserving the clip's wrist and finger curl.
            if (leadingArm && leadingElbow && Time.deltaTime>0)
            {
                var reach=leadingElbow.position-leadingArm.position;
                float amount=reduced ? 1 : Mathf.Lerp(.4f,1,nod);
                var release=Quaternion.FromToRotation(reach,Vector3.down);
                leadingArm.rotation=Quaternion.RotateTowards(Quaternion.identity,release,armSettleDegrees*amount)*leadingArm.rotation;
            }
            var focus = childEye - Vector3.up * (initialGazeDrop * (1-recognition));
            if (calibrated && head && Time.deltaTime>0)
            {
                var contact = Quaternion.LookRotation(focus-head.position) * headRest;
                head.rotation = Quaternion.Slerp(head.rotation,contact,.45f+nod*.52f);
                float pause=Mathf.InverseLerp(1.1f,2.7f,time);
                if(!reduced)
                    head.rotation=Quaternion.AngleAxis(answeringNod*Mathf.Pow(Mathf.Sin(Mathf.PI*pause),2),
                        Vector3.Cross(Vector3.up,toChild).normalized)*head.rotation;
            }
            actor.FocusEyes(focus,Mathf.Lerp(.55f,1,recognition));
            float breath = CinematicView.Current && CinematicView.Current.Reduced ? 0 : Mathf.Sin(time*1.45f);
            Vector3 gaze = rememberedPlace + portraitOffset + Vector3.up*(1.55f+.035f*nod+.005f*breath);
            eye.transform.SetPositionAndRotation(childEye,Quaternion.LookRotation(gaze-childEye));
        }

        internal void Restore()
        {
            if (!human) return;
            if(rig) rig.SetFloat("Speed",0);
            if (fill)
            {
                fill.enabled = false;
                Destroy(fill.gameObject);
                fill = null;
            }
            if (eye && rig) rig.cullingMode = priorCulling;
            if (originalParent)
            {
                human.SetParent(originalParent, false);
                human.SetSiblingIndex(originalIndex);
                human.localScale = originalScale;
                originalParent = null;
            }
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
