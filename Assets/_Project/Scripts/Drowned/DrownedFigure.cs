using System.Collections;
using UnityEngine;
namespace TheLightHouse
{
    public sealed class DrownedFigure : MonoBehaviour
    {
        [System.Serializable]
        internal struct Approach
        {
            public string figureId;
            public Vector3[] points;
            public bool sidePressure;
        }

        [SerializeField] string figureId;
        [SerializeField] Vector3[] path;
        [SerializeField] Vector3 visibilityOffset=new(0,1,0);
        [SerializeField] float visibilityAngle=100;
        [SerializeField] LODGroup lodGroup;
        [SerializeField] Renderer fullDetailRenderer;
        [SerializeField] Renderer silhouetteRenderer;
        [SerializeField] ShallowsPresentation presentation;
        [SerializeField] Renderer placeholder;
        bool presentationAllowed, doorAnnounced;
        TidalPassage passage;
        bool InPassage => passage!=null && passage.Live;

        internal void BindPassage(TidalPassage.Atlas atlas,ShoreWake wake,float pace,float retreat,float stagger)
        {
            if(path==null || path.Length<2) return;
            for(int i=0;i<atlas.lanes.Length;i++)
            {
                var lane=atlas.lanes[i];
                if(lane.id!=figureId || lane.p.Length<2) continue;
                // The original arrays can belong to shared StormSettings.
                path=new Vector3[path.Length];
                passage=new TidalPassage(lane,i,transform,presentation,path,wake,pace,retreat,stagger);
                return;
            }
        }

        internal void Emerge() => passage?.Begin();

        void Update()
        {
            if(!InPassage || !isActiveAndEnabled) return;
            bool wasAtDoor=AtDoor;
            passage.Tick(Time.deltaTime,presentationAllowed && !Seen);
            if(!wasAtDoor && AtDoor && !doorAnnounced)
            {
                doorAnnounced=true;
                GameEvents.RaiseFigureAtDoor(this);
            }
            if(returning && passage.Concealed) gameObject.SetActive(false);
        }
        Plane[] standaloneFrustum;
        readonly RaycastHit[] sightHits = new RaycastHit[12];
        int step;
        bool everSeen, diverted, returning;
        bool sidePressure;
        internal float ApproachFraction => path is { Length: > 1 } ? (float)step / (path.Length - 1) : 0;
        public bool Seen { get; private set; }
        public bool HasBeenSeen=>everSeen;
        public Vector3 ShorePosition => path != null && path.Length > 0 ? path[0] : transform.position;
        private bool AtPathEnd => path is {Length: > 1} && step >= path.Length - 1;
        public bool AtDoor => DoorTarget && (!InPassage || passage.Arrived);
        bool DoorTarget => !sidePressure && AtPathEnd && !diverted && !returning;

        internal void ApplyApproach(Approach approach)
        {
            if (approach.figureId != figureId || approach.points is not { Length: > 1 }) return;
            path = approach.points;
            sidePressure = approach.sidePressure;
        }

        internal void PlaceAtShore()
        {
            if (path is not {Length: > 1} || returning) return;
            step=0;
            Seen=everSeen=diverted=doorAnnounced=false;
            transform.position = path[0];
            Vector3 direction = path[1] - path[0];
            direction.y = 0f;
            if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(direction);
        }
        void Awake()
        {
            if (!lodGroup) lodGroup = GetComponent<LODGroup>();
            if (!fullDetailRenderer) fullDetailRenderer = GetComponentInChildren<Renderer>();
            bool ready = presentation && presentation.Initialize(figureId);
            if (placeholder) placeholder.enabled = !ready;
            if (!ready) presentation = null;
        }

        internal void SetPresentationAllowed(bool allowed)
        {
            presentationAllowed = allowed;
            RefreshPresentation();
        }

        private void RefreshPresentation()
        {
            if (presentation && !InPassage) presentation.SetAuthorized(presentationAllowed && !Seen);
        }
        public void SetFullDetail(bool fullDetail)
        {
            if (presentation) { presentation.SetFullDetail(fullDetail); return; }
            if(lodGroup){lodGroup.ForceLOD(fullDetail?0:1);return;}
            if(silhouetteRenderer){if(fullDetailRenderer)fullDetailRenderer.enabled=fullDetail;silhouetteRenderer.enabled=!fullDetail;}
        }
        public void CheckVisibility(Camera view)
        {
            if (!view) return;
            standaloneFrustum ??= new Plane[6];
            GeometryUtility.CalculateFrustumPlanes(view, standaloneFrustum);
            CheckVisibility(view.transform.position, view.transform.forward, standaloneFrustum);
        }

        internal void CheckVisibility(Vector3 eye, Vector3 direction, Plane[] frustum, float upperOffset = 0)
        {
            Vector3 point = transform.position + visibilityOffset;
            bool Visible(Vector3 sample)
            {
                Vector3 delta = sample - eye;
                return Vector3.Angle(direction, delta) <= visibilityAngle * .5f &&
                    GeometryUtility.TestPlanesAABB(frustum, new Bounds(sample, Vector3.one)) &&
                    !Obstructed(eye, delta);
            }
            Seen = Visible(point) || upperOffset > 0 && Visible(point + Vector3.up * upperOffset);
            everSeen|=Seen;
            RefreshPresentation();
        }
        private bool Obstructed(Vector3 eye, Vector3 delta)
        {
            int mask = CollisionLayers.PlayerClearanceMask;
            int count = Physics.RaycastNonAlloc(eye, delta.normalized, sightHits, delta.magnitude,
                mask, QueryTriggerInteraction.Ignore);
            var candidates = sightHits;
            if (count == sightHits.Length)
            {
                candidates = Physics.RaycastAll(eye, delta.normalized, delta.magnitude, mask, QueryTriggerInteraction.Ignore);
                count = candidates.Length;
            }
            for (int i = 0; i < count; i++)
                if (!candidates[i].transform.IsChildOf(transform) && !candidates[i].collider.CompareTag("Window"))
                    return true;
            return false;
        }

        public bool Advance()
        {
            if(Seen || returning || !isActiveAndEnabled || path is not {Length: > 1}) return false;
            bool rejoining=AtPathEnd && diverted;
            if(AtPathEnd && !rejoining) return false;
            Vector3 from=transform.position;
            if(!rejoining) step++;
            diverted=false;
            if(InPassage) passage.Target(step,DoorTarget);
            else
            {
                transform.position=path[step];
                if (presentation) presentation.Step(transform.position - from, false, AtDoor);
            }
            if (rejoining) return true;
            GameEvents.RaiseFigureAdvanced(new(figureId,from,path[step],step));
            if(everSeen)GameEvents.RaiseStorySignal("figure-advanced");
            if(!InPassage && AtDoor) GameEvents.RaiseFigureAtDoor(this);
            return true;
        }
        public void StepBack()
        {
            if (returning || path == null || step <= 0) return;
            diverted=false;
            Vector3 from = transform.position;
            --step;
            if(InPassage) { passage.Target(step,false); return; }
            transform.position = path[step];
            if (presentation) presentation.Step(transform.position - from, true);
        }

        public void Divert(Vector3 target, float distance)
        {
            if (Seen || returning || !isActiveAndEnabled || distance<=0) return;
            Vector3 flat = target - transform.position;
            flat.y = 0;
            if (flat.sqrMagnitude <= .01f) return;
            Vector3 offset = flat.normalized * Mathf.Min(distance, flat.magnitude);
            diverted=true;
            if(InPassage) { passage.Divert(target,distance); return; }
            transform.position += offset;
            if (presentation) presentation.Step(offset, false);
        }
        public void ReturnToWater(float duration,float sinkDepth)
        {
            if(returning) return;
            returning=true;
            if(InPassage) { passage.Return(); return; }
            StartCoroutine(ReturnRoutine(duration,sinkDepth));
        }
        IEnumerator ReturnRoutine(float duration,float sinkDepth)
        {
            Vector3 from=transform.position;Vector3 shore=path!=null&&path.Length>0?path[0]:from;float t=0;
            if (presentation) presentation.BeginDawnRetreat(shore - from, duration);
            while(t<duration){t+=Time.deltaTime;transform.position=Vector3.Lerp(from,shore,t/duration);yield return null;}
            from=transform.position;t=0;
            if (presentation) presentation.BeginSubmerge(duration * .5f);
            while(t<duration*.5f){t+=Time.deltaTime;transform.position=Vector3.Lerp(from,from+Vector3.down*sinkDepth,t/(duration*.5f));yield return null;}
            gameObject.SetActive(false);
        }
    }
}
