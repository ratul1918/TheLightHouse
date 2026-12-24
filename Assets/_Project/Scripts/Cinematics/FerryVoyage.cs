using UnityEngine;

namespace TheLightHouse
{
    public sealed class FerryVoyage : MonoBehaviour
    {
        [SerializeField] Vector3 seatedEye = new(.185f,1.30f,.68f);
        [SerializeField, Min(10)] float approachMetres = 53f;
        [SerializeField, Range(45,60)] float crossingSeconds = 48f;
        [SerializeField, Range(0,.12f)] float heave = .042f;
        [SerializeField, Range(0,2)] float roll = .69f;
        [SerializeField] Vector3 skyline = new(0,12,0);
        internal Material Surface { get; set; }
        [SerializeField, Range(0,1)] float horizonStability = .82f;
        [SerializeField,Min(.2f)] float stepSeconds=1.45f;
        [SerializeField,Min(0)] float boardingStep=.42f;
        Transform hull, face;
        [SerializeField, Range(.1f,.45f)] float landingClosure=.195f;
        [SerializeField, Range(.2f,1)] float landingRecovery=.48f;
        [SerializeField, Range(.35f,1.6f)] float wakingSeconds=.96f;
        float turn, response, lens;
        CinematicView view;
        Vector3 dock;
        Quaternion bearing;
        public float Seconds { get; private set; }
        internal float Fraction => Seconds/crossingSeconds;
        internal float Engine => Mathf.SmoothStep(0,1,Seconds/3)*(1-.77f*Smooth(.72f,.91f));

        internal void StartPassage(CinematicView cameraView, Transform boat, Transform head)
        {
            view = cameraView;
            hull = boat;
            face = head;
            dock = hull.position;
            bearing = hull.rotation;
            lens = view.Eye.fieldOfView;
            Seconds = 0;
            view.Close(1);
            Tick(false,false);
        }

        float Smooth(float start,float end) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,Fraction));

        internal void Moor()
        {
            if (hull) hull.SetPositionAndRotation(dock,bearing);
        }

        internal void Tick(bool advance, bool answering)
        {
            if (advance && Time.timeScale > 0f) Seconds += Time.deltaTime;
            if (!view || !hull) return;
            float t = Seconds;
            float travel = Mathf.Clamp01(Fraction/.92f);
            float swell = (view.Reduced ? .12f : 1f) * (1-Smooth(.8f,.91f));
            float transfer = crossingSeconds*.92f;
            float distance = (1-travel)*(1-travel)*(1+.55f*travel);
            Vector3 offset = bearing * Vector3.back * (approachMetres * distance);
            FerrySwell.Float(hull,dock+offset,bearing,swell,heave*3,roll*2,Surface);
            var eye = view.Eye.transform;
            float breathe = view.Reduced ? 0 : Mathf.Sin(t*1.53f);
            if(t < transfer)
            {
                float stand=view.Reduced?0:Smooth(.875f,.92f);
                Vector3 seat = hull.TransformPoint(seatedEye + new Vector3(-.09f,.27f,.14f)*stand);
                Vector3 subject = face ? face.position + Vector3.down*.08f : hull.TransformPoint(new(0,1.22f,-1.2f));
                float Turn(float a,float b) => CinematicView.Ease(Mathf.InverseLerp(a,b,Fraction));
                float glance = Turn(.398f,.514f) - Turn(.537f,.65f) + Turn(.795f,.912f);
                if (view.Reduced) glance = Smooth(.36f,.71f);
                // A direct quaternion interpolation across the stern banks the horizon.
                Vector3 talk = Quaternion.LookRotation(subject-seat).eulerAngles;
                Vector3 island = Quaternion.LookRotation(skyline-seat).eulerAngles;
                turn += Mathf.DeltaAngle(turn, island.y-talk.y);
                Quaternion look = Quaternion.Euler(Mathf.LerpAngle(talk.x,island.x,glance),talk.y+turn*glance,0);
                float lift = (1-Smooth(.036f,.16f))*(view.Reduced ? 8 : 33);
                response = Mathf.MoveTowards(response,answering ? 1 : 0,Time.deltaTime*2.7f);
                float nod = view.Reduced ? 0 : response*Mathf.Sin((Fraction-.654f)*crossingSeconds*3.2f)*.82f;
                if (!view.Reduced) view.Eye.fieldOfView = lens-5.5f*Smooth(.08f,.19f)*(1-glance);
                eye.SetPositionAndRotation(seat+Vector3.up*(breathe*.0035f-lift*.0017f+(view.Reduced ? 0 : .12f*Smooth(.879f,.92f))),
                    look*Quaternion.Euler(lift+.23f*breathe+nod,0,(1-horizonStability)*Mathf.DeltaAngle(0,hull.localEulerAngles.z)));
                float rest = Smooth(.004f,.028f)*(1-.91f*Smooth(.085f,.19f))*(1-Smooth(.80f,.86f));
                view.Pose(response>0 ? HandMoment.Answer : HandMoment.Rest,
                    rest+.76f*response, response);
            }
            else
            {
                Moor();
                view.Home();
                if (!view.Reduced)
                {
                    float settling=1-CinematicView.Ease(Mathf.InverseLerp(.04f,1.36f,t-transfer));
                    float stride=Mathf.Clamp01((t-transfer)/stepSeconds);
                    float foot=Mathf.Sin(stride*Mathf.PI);
                    eye.localPosition += new Vector3(.036f*foot,-.074f*settling+.065f*foot,-boardingStep*(1-CinematicView.Ease(stride)));
                    eye.localRotation *= Quaternion.Euler(3.2f*settling,0,.43f*settling);
                }
                view.Pose(HandMoment.None,0);
            }
            // At low frame rates keep the first frame at the mooring fully covered.
            if (t >= transfer && t-Time.deltaTime < transfer) view.Close(1);
            else view.Close(Mathf.Max(1-CinematicView.Ease(Mathf.InverseLerp(.08f,.08f+wakingSeconds,t)),
                CinematicView.Pulse(t,transfer-.042f,landingClosure,.115f,landingRecovery)));
        }
    }
}
