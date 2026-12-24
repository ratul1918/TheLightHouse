using UnityEngine;

namespace TheLightHouse
{
    // Waves move the visible waterline. The mean tide controls resistance so a
    // stationary player cannot oscillate between sprint and walk with the swell.
    internal sealed class TidalFooting : MonoBehaviour
    {
        [SerializeField, Min(.1f)] float knee = .38f;
        [SerializeField, Range(.2f,1)] float kneeSpeed = .55f;
        [SerializeField, Min(.45f)] float limit = .59f;
        [SerializeField, Min(1)] float splashRadius = 1.85f;
        internal MeshCollider Bed { get; private set; }
        internal ShoreWake Wake { get; private set; }
        internal float Level => Wake ? Wake.Level : float.NegativeInfinity;
        internal float Load { get; private set; }
        internal bool Deep => Load >= 1;
        internal float Pace => Mathf.Lerp(1,kneeSpeed,Load);
        internal bool Splashing { get; private set; }
        bool left;

        void Awake()
        {
            var island = GameObject.Find("Harrow Rock Island");
            var sea = GameObject.Find("Open Sea");
            if (!island || !sea || !island.TryGetComponent<MeshCollider>(out var bed)) return;
            Bed = bed;
            Wake = sea.GetComponent<ShoreWake>() ?? sea.AddComponent<ShoreWake>();
            if (!sea.TryGetComponent<TidalBank>(out _)) sea.AddComponent<TidalBank>().Build(this);
        }

        internal bool Floor(Vector3 p,out Vector3 floor)
        {
            floor = p;
            if (!Bed || !Bed.Raycast(new Ray(new Vector3(p.x,8,p.z),Vector3.down),out var hit,14)) return false;
            floor = hit.point;
            return true;
        }

        internal float Depth(Vector3 point)
        {
            if (!Wake || point.y >= Level || point.y < Level - 1.6f) return 0;
            return point.x > 16 || point.x < -16 || point.z < -18 || point.z > 16 ? Level - point.y : 0;
        }

        internal void Sample(RaycastHit hit, FootstepSurface surface)
        {
            float depth = Bed && hit.collider == Bed ? Depth(hit.point) : 0;
            // A shoreline prop or a capsule can briefly be closer than the seabed.
            if (depth<=0 && Depth(transform.position)>0 && Floor(transform.position,out var bed) &&
                Mathf.Abs(transform.position.y-bed.y)<.22f) depth=Depth(bed);
            Load = Mathf.InverseLerp(.012f,knee,depth);
            if (Load > 0) surface.Wet(Mathf.Lerp(1.17f,splashRadius,Load));
        }

        internal Vector3 Limit(Vector3 delta)
        {
            var p = transform.position;
            if (!Bed || delta.sqrMagnitude < .000001f ||
                (Mathf.Abs(p.x)<16 && p.z > -23 && p.z < 16)) return delta;
            var ahead = p + delta + delta.normalized*.24f;
            if (!Floor(p,out var here) || here.y > Level + 1 || p.y < here.y - .25f) return delta;
            if (Floor(ahead,out var goal) && (goal.y >= Level-limit || goal.y >= here.y)) return delta;
            // Keep lateral motion along the lip of the submerged shelf.
            if (!Bed.Raycast(new Ray(here + Vector3.up,Vector3.down),out var hit,2)) return delta;
            var downhill = Vector3.ProjectOnPlane(hit.normal,Vector3.up).normalized;
            return downhill.sqrMagnitude < .5f ? Vector3.zero : delta - downhill*Mathf.Max(0,Vector3.Dot(delta,downhill));
        }

        internal void Splash(float speed, bool landing)
        {
            if (!Wake || Load <= 0) return;
            left = !left;
            var foot = transform.position + transform.right*(left ? .15f : -.15f) + transform.forward*.16f;
            Wake.Contact(foot,true,landing,false,transform.forward*speed,Load,true);
        }

        internal void Emit(NoiseEmitter emitter,float radius)
        {
            Splashing = Load > 0;
            try { emitter.Emit(radius); }
            finally { Splashing = false; }
        }
    }
}
