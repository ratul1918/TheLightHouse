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

        static void Seat(Transform hand, Vector3 centre, Vector3 across, Vector3 approach)
        {
            // The bore is local X. Keep its roll independent of the axe head's bevel.
            Vector3 forward = Vector3.ProjectOnPlane(approach, across);
            hand.SetPositionAndRotation(centre, Quaternion.LookRotation(forward, Vector3.Cross(forward, across)));
        }
    }
}
