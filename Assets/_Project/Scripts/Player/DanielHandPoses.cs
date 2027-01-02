using UnityEngine;

namespace TheLightHouse
{
    public sealed class DanielHandPoses : MonoBehaviour
    {
        [SerializeField] Transform haft, brace, pinch, reach;
        [SerializeField] Vector3 pinchTip = new(.039f, -.0085f, .075f);
        [SerializeField] Vector3 reachTip = new(.022f, .006f, .078f);
        [SerializeField] Vector3 leftElbow = new(-.31f, -.39f, .02f);
        [SerializeField] Vector3 restingTip = new(-.20f, -.44f, .32f);
        [SerializeField] Vector3 rightApproach = new(-.78f, 1f, .32f);
        [SerializeField] Vector3 leftApproach = new(.75f, 1f, .45f);
        [SerializeField, Min(.1f)] float maximumReach = .64f;

#if UNITY_EDITOR
        public bool TryGetContact(bool right, out Vector3 point)
        {
            Transform part = right ? haft : brace.gameObject.activeSelf ? brace :
                pinch.gameObject.activeSelf ? pinch : reach;
            point = part.position;
            if (!part.gameObject.activeInHierarchy || !part.GetComponent<MeshRenderer>().enabled) return false;
            if (part == pinch || part == reach)
                point += part.rotation * (part == pinch ? pinchTip : reachTip);
            return true;
        }
#endif

        public void Hide() => Select(null, false);

        void Select(Transform left, bool right)
        {
            Set(haft, right);
            Set(brace, left == brace);
            Set(pinch, left == pinch);
            Set(reach, left == reach);
        }

        static void Set(Transform part, bool show)
        {
            if (part.gameObject.activeSelf != show) part.gameObject.SetActive(show);
        }

        public void Present(Transform view, Transform main, Transform support, bool axe, bool bracing,
            Vector3 supportPoint, bool precise, bool open, Vector3 contact, float amount)
        {
            Transform left = bracing ? brace : precise ? pinch : open ? reach : null;
            Select(left, axe);
            if (axe)
            {
                Vector3 shaft = (support.position - main.position).normalized;
                Seat(haft, main.position, -shaft, view.TransformDirection(rightApproach));
                if (bracing) Seat(brace, supportPoint, shaft, view.TransformDirection(leftApproach));
            }
            if (!left || bracing) return;
            Vector3 local = view.InverseTransformPoint(contact);
            if (local.z > maximumReach) local *= maximumReach / local.z;
            Vector3 tip = Vector3.Lerp(restingTip, local, Mathf.SmoothStep(0, 1, amount));
            Quaternion turn = view.rotation * Quaternion.LookRotation((tip - leftElbow).normalized, Vector3.up);
            left.SetPositionAndRotation(view.TransformPoint(tip) - turn * (precise ? pinchTip : reachTip), turn);
        }

        /// <summary>A second left hand for something held up beside the torch.</summary>
        internal Transform Lend(Transform view)
        {
            var copy = Instantiate(pinch, view);
            copy.gameObject.SetActive(false);
            return copy;
        }

        internal void Offer(Transform copy, Transform view, Vector3 contact)
        {
            Vector3 tip = view.InverseTransformPoint(contact);
            Quaternion turn = view.rotation * Quaternion.LookRotation((tip - leftElbow).normalized, Vector3.up);
            copy.SetPositionAndRotation(view.TransformPoint(tip) - turn * pinchTip, turn);
        }

        internal void Climb(GalleryEscape ladder)
        {
            Select(brace,true);
            Plant(haft,ladder,true);
            Plant(brace,ladder,false);
        }

        [SerializeField,Min(.1f)] float upperLength=.34f, lowerLength=.36f;
        [SerializeField] Vector3 shoulderOffset=new(.19f,1.4f,.04f);
        [SerializeField,Range(0,24)] float releaseRoll=8;
        [SerializeField,Range(10,40)] float plantedPitch=27;
        [Tooltip("The arms hang from the rung instead of reaching straight at the eye, so they never fill the picture.")]
        [SerializeField,Range(0,30)] float hangs=15;
        [SerializeField] Vector3 gripCentre=new(0,.0005f,.0025f);
        void Plant(Transform hand, GalleryEscape ladder, bool right)
        {
            Vector3 offset=shoulderOffset;
            if(!right)offset.x=-offset.x;
            Vector3 shoulder=ladder.transform.TransformPoint(offset);
            Vector3 grip=ladder.Contact(right,true);
            Vector3 axis=(grip-shoulder).normalized;
            float d=Mathf.Clamp(Vector3.Distance(shoulder,grip),Mathf.Abs(upperLength-lowerLength)+.001f,upperLength+lowerLength-.001f);
            float along=(d*d+upperLength*upperLength-lowerLength*lowerLength)/(2*d);
            Vector3 pole=Vector3.ProjectOnPlane(ladder.transform.right*(right?1:-1)-ladder.transform.up,axis).normalized;
            Vector3 elbow=shoulder+axis*along+pole*Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
            var across=ladder.transform.right;
            float free=ladder.FreeHand(right);
            var forearm=Vector3.ProjectOnPlane(grip-elbow,across);
            float bend=Vector3.SignedAngle(ladder.transform.forward,forearm,across);
            float roll=-plantedPitch-hangs+Mathf.Clamp(bend+plantedPitch,-12,12)*.45f-releaseRoll*free;
            Seat(hand,grip,across,Quaternion.AngleAxis(roll,across)*ladder.transform.forward);
            hand.position-=hand.rotation*gripCentre;
        }

        static void Seat(Transform hand, Vector3 centre, Vector3 across, Vector3 approach)
        {
            // The bore is local X. Keep its roll independent of the axe head's bevel.
            if (across.sqrMagnitude < .0001f) return;
            Vector3 forward = Vector3.ProjectOnPlane(approach, across);
            // Near the end of a swing the shaft may line up with the forearm.
            // Preserve roll on the shaft instead of snapping to an identity rotation.
            if (forward.sqrMagnitude < .01f)
            {
                forward = Vector3.ProjectOnPlane(hand.forward, across);
                if (forward.sqrMagnitude < .0001f)
                    forward = Vector3.Cross(across, hand.up);
            }
            hand.SetPositionAndRotation(centre, Quaternion.LookRotation(forward, Vector3.Cross(forward, across)));
        }
    }
}
