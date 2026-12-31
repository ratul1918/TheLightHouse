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
        // He may still run through the yard, badly. The open sea does not allow it.
        internal bool Deep => Load >= 1 && !flooded;
        internal float Pace => Mathf.Lerp(1,flooded ? RisingWater.Current.Settings.deepPace : kneeSpeed,Load);
        bool flooded;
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
            if (RisingWater.Current is { } yard && yard.Depth(point) is > 0 and var over) return Mathf.Max(over,Level - point.y);
            if (!Wake || point.y >= Level || point.y < Level - 1.6f) return 0;
            return point.x > 16 || point.x < -16 || point.z < -18 || point.z > 16 ? Level - point.y : 0;
        }

        internal void Sample(RaycastHit hit, FootstepSurface surface)
        {
            float depth = Bed && hit.collider == Bed ? Depth(hit.point) : 0;
            // A shoreline prop or a capsule can briefly be closer than the seabed.
            if (depth<=0 && Depth(transform.position)>0 && Floor(transform.position,out var bed) &&
                Mathf.Abs(transform.position.y-bed.y)<.22f) depth=Depth(bed);
            float yard = RisingWater.Current ? RisingWater.Current.Depth(transform.position) : 0;
            flooded = yard > depth || yard > 0 && yard >= depth - .05f;
            if (flooded) depth = Mathf.Max(depth,yard);
            Load = Mathf.InverseLerp(.012f,flooded ? RisingWater.Current.Settings.deep : knee,depth);
            if (Load > 0) surface.Wet(Mathf.Lerp(1.17f,flooded ? RisingWater.Current.Settings.stepLoudness : splashRadius,Load));
        }

        internal Vector3 Limit(Vector3 delta)
        {
            var p = transform.position;
            if (!Bed || delta.sqrMagnitude < .000001f ||
                (Mathf.Abs(p.x)<16 && p.z > -23 && p.z < 16)) return delta;
            var ahead = p + delta + delta.normalized*.24f;
            if (!Floor(p,out var here))
                return Physics.Raycast(p + Vector3.up*.3f,Vector3.down,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ? Brink(p,delta,p.y) : delta;
            if (p.y < here.y - .25f) return delta;
            if (here.y > Level + .5f) return p.y < here.y + 2.2f ? Brink(p,delta,here.y) : delta;
            if (Floor(ahead,out var goal) && (goal.y >= Level-limit || goal.y >= here.y)) return delta;
            // Keep lateral motion along the lip of the submerged shelf.
            if (!Bed.Raycast(new Ray(here + Vector3.up,Vector3.down),out var hit,2)) return delta;
            var downhill = Vector3.ProjectOnPlane(hit.normal,Vector3.up).normalized;
            if (downhill.sqrMagnitude < .5f) return Vector3.zero;
            var slide = delta - downhill*Mathf.Max(0,Vector3.Dot(delta,downhill));
            // A curving shelf turns a sideways slide into a slow walk out to sea, so the slide has to hold its depth too.
            for (int pull = 0; pull < 3; pull++)
            {
                if (Floor(p + slide,out var rest) && (rest.y >= Level-limit || rest.y >= here.y)) return slide;
                slide -= downhill*(delta.magnitude*.25f);
            }
            return Vector3.zero;
        }

        // The land ends in a drop on most sides. Stop at the lip and let the step slide along it.
        Vector3 Brink(Vector3 p, Vector3 delta, float ground)
        {
            float length = delta.magnitude;
            var way = delta/length;
            bool Open(Vector3 to, float fall)
            {
                if (Floor(to,out var goal) && (goal.y >= Level-limit || goal.y >= ground))
                {
                    var run = to - p; run.y = 0;
                    // Look a stride ahead: feet that pass the rounded lip only slide.
                    bool step = Floor(p + run.normalized*1.15f,out var next);
                    if (step && ground - next.y < fall) return true;
                    // Too steep to climb back, and sideways a shallower slope already leads round and down.
                    // It may be taken inland, but never where it ends in the sea, and never by a jump along the lip.
                    if ((p.y < ground + .12f || ground - next.y < 1.7f) && Floor(p + run.normalized*3.8f,out var foot) && foot.y >= Level-limit) return true;
                }
                // Planks and steps carry a foot beyond the bed.
                return Physics.Raycast(to + Vector3.up*.6f,Vector3.down,out var plank,1.9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && plank.collider != Bed && plank.normal.y > .6f && plank.transform.root != transform.root;
            }
            float probe = length + .42f;
            if (Open(p + way*probe,1.2f)) return delta;
            for (int turn = 25; turn <= 75; turn += 25)
                for (int side = -1; side <= 1; side += 2)
                {
                    var along = Quaternion.Euler(0,turn*side,0)*way;
                    if (Open(p + along*probe,.18f)) return along*(length*Mathf.Cos(turn*Mathf.Deg2Rad));
                }
            return Vector3.zero;
        }

        /// <summary>Below the sea and outside the walls of the cellar.</summary>
        internal bool Sunk(Vector3 p) => Bed && p.y < Level - 1.75f && (p.x < -18 || p.x > 18 || p.z < -23 || p.z > 18);
        internal bool Dry(Vector3 p) => !Bed || p.y > Level - .1f || Mathf.Abs(p.x) < 18 && p.z > -23 && p.z < 18;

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
