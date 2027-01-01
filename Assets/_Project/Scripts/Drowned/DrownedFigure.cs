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

        internal void BindPassage(TidalPassage.Atlas atlas,ShoreWake wake,TidalFooting tide,float pace,float retreat,float stagger)
        {
            if(path==null || path.Length<2) return;
            for(int i=0;i<atlas.lanes.Length;i++)
            {
                var lane=atlas.lanes[i];
                if(lane.id!=figureId || lane.p.Length<2) continue;
                // The original arrays can belong to shared StormSettings.
                path=new Vector3[path.Length];
                // The first and last submerged stations lie beyond the walkable island.
                // Only conform the inland portion crossing the revised east bank.
                if (tide)
                    for (int j=1;j<lane.p.Length;j++)
                    {
                        var p=lane.p[j];
                        if (p.x>13 && p.z>-15 && p.z<13 && p.y>-.5f && tide.Floor(p,out var floor) &&
                            UnityEngine.AI.NavMesh.SamplePosition(floor,out var hit,.45f,UnityEngine.AI.NavMesh.AllAreas))
                            lane.p[j]=new Vector3(p.x,floor.y,p.z);
                    }
                passage=new TidalPassage(atlas,i,transform,presentation,path,wake,pace,retreat,stagger);
                return;
            }
        }

        [SerializeField] Vector3 courtyardEntry = new(11,0,-11);
        [SerializeField] Vector3 courtyardCrossing = new(6,0,-11);
        WadingRoute route;
        internal bool Wading => route!=null;
        internal void BindShelf(TidalFooting tide,float rate)
        {
            if (!figureId.StartsWith("shallows-") || path==null || path.Length<2) return;
            path=(Vector3[])path.Clone();
            var spawn=path[0];
            if (gameObject.scene.name=="Act2")
            {
                spawn=figureId switch
                {
                    "shallows-0"=>new Vector3(18.2f,0,-5.1f),
                    "shallows-1"=>new Vector3(22.4f,0,-3.7f),
                    "shallows-2"=>new Vector3(19.8f,0,.6f),
                    "shallows-3"=>new Vector3(24.4f,0,2.7f),
                    _=>spawn
                };
            }
            if (tide.Floor(spawn,out var floor)) transform.position=path[0]=floor;
            route=new WadingRoute(tide,presentation,transform,rate);
            // Three older guide points sit on disconnected polygons behind the fence.
            // Reuse the central approach only where the authored leg cannot be walked.
            if (gameObject.scene.name=="Act2" && path.Length==5)
            {
                if (!route.Reachable(path[1],path[2])) path[2]=courtyardEntry;
                if (!route.Reachable(path[2],path[3])) path[3]=courtyardCrossing;
            }
        }

        // Courtyard lanes were authored at sea level. They cross the beach, the slab
        // and the boardwalk, which left boots buried or hovering up to half a metre.
        internal void BindGround()
        {
            if (route!=null || passage!=null || path==null || path.Length<2) return;
            path=(Vector3[])path.Clone();
            for (int i=0;i<path.Length;i++)
                if (Floor(path[i],out float y)) path[i].y=y;
            if (step<path.Length) transform.position=path[step];
            if (presentation) presentation.FollowGround=true;
        }

        const float FloorSearch=1.35f;
        internal static bool Floor(Vector3 point,out float height,float stepUp=.35f)
        {
            height=point.y;
            int mask=CollisionLayers.PlayerClearanceMask & ~LayerMask.GetMask("Drowned","Enemy","Stalker");
            // Prefer the walkable surface over a fence rail or crate lid above it.
            float top=point.y+FloorSearch;
            if (UnityEngine.AI.NavMesh.SamplePosition(point,out var walk,.7f,UnityEngine.AI.NavMesh.AllAreas) &&
                Vector2.SqrMagnitude(new(walk.position.x-point.x,walk.position.z-point.z))<.04f)
                top=walk.position.y+stepUp;
            if (!Physics.Raycast(new Vector3(point.x,top,point.z),Vector3.down,out var hit,FloorSearch*2,mask,
                QueryTriggerInteraction.Ignore)) return false;
            height=hit.point.y;
            return true;
        }

        internal bool FollowSplash(Vector3 point,float distance)
        {
            if (route==null || returning || Seen || DoorTarget) return false;
            return route.Set(Vector3.MoveTowards(transform.position,point,distance));
        }

        internal void RestoreSiege() => passage?.RestoreSiege();
        internal void Emerge() => passage?.Begin();

        // A brace borrows only the pose. The lane retains its exact distance
        // so dawn can reverse it without a corrective warp.
        internal Transform Adversary {get;set;}
        internal bool Reaching {get;set;}
        internal bool CanContest => InPassage && isActiveAndEnabled && presentation && !Seen && !returning && transform.position.y>-.1f;

        Vector3[] coverPath;
        int coverCorner;
        float coverSpeed;
        /// <summary>A copy that came because it was answered. It belongs to no lane and no count.</summary>
        internal bool Summoned {get;set;}
        internal bool Grasping => grasping;
        internal bool CanCoverGate=>presentation && (Summoned || figureId.StartsWith("courtyard-")) && !InPassage && !returning;
        internal bool StartCover(Vector3 target)
        {
            if(!CanCoverGate)return false;
            var path=new UnityEngine.AI.NavMeshPath();
            const int areas=UnityEngine.AI.NavMesh.AllAreas;
            if(!UnityEngine.AI.NavMesh.SamplePosition(transform.position,out var start,1.6f,areas) ||
                !UnityEngine.AI.NavMesh.SamplePosition(target,out var end,.75f,areas) ||
                !UnityEngine.AI.NavMesh.CalculatePath(start.position,end.position,areas,path) ||
                path.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)return false;
            if(coverPath==null) presentation.BeginPassage();
            coverPath=path.corners;
            coverCorner=0;
            return true;
        }
        internal bool TraceCover(float pace,bool reach)
        {
            if(coverPath==null || !presentation || Time.deltaTime<=0)return false;
            var root=transform.position;
            while(coverCorner<coverPath.Length && (coverPath[coverCorner]-root).sqrMagnitude<.0025f)coverCorner++;
            bool arrived=coverCorner>=coverPath.Length;
            var direction=arrived ? presentation.transform.forward : coverPath[coverCorner]-root;
            // Brake on the final metre, without slowing intermediate path corners.
            if(Stunned) pace=0;
            else if(pace<=0 && presentation.Completing()) pace=Mathf.Max(.25f,coverSpeed*.97f);
            float limit=pace*presentation.Alignment(direction);
            if(!arrived && coverCorner==coverPath.Length-1)
                limit=Mathf.Min(limit,Mathf.Sqrt(5.4f*direction.magnitude));
            coverSpeed=arrived || pace<=0 ? 0 : Mathf.MoveTowards(coverSpeed,limit,Time.deltaTime*(limit>coverSpeed ? 2.2f : 5));
            float speed=Mathf.Min(limit,coverSpeed);
            var next=arrived ? root : Vector3.MoveTowards(root,coverPath[coverCorner],Time.deltaTime*speed);
            transform.position=next;
            presentation.MovePassage(direction,(next-root)/Time.deltaTime,0,false,reach);
            return arrived;
        }
        internal void EndCover()
        {
            if(coverPath==null)return;
            coverPath=null;
            if(presentation)presentation.HoldPassage();
        }
        float stunnedUntil=float.NegativeInfinity;
        internal bool Stunned => Time.time<stunnedUntil;
        /// <summary>Light thrown in its face. It neither walks nor reaches until it can see again.</summary>
        internal void Stun(float seconds)
        {
            if(returning || !presentation) return;
            stunnedUntil=Time.time+seconds;
            presentation.Repelled(true);
        }
        /// <summary>Stand and wait. It has no lane and answers to nobody.</summary>
        internal void StandAside()
        {
            if(!presentation) return;
            presentation.BeginPassage();
            presentation.MovePassage(presentation.transform.forward,Vector3.zero,0,false,false);
        }
        bool grasping;
        /// <summary>How often it has closed its hands on him.</summary>
        internal int Holds { get; set; }
        internal float SpentUntil { get; set; } = float.NegativeInfinity;
        /// <summary>It keeps coming while its arms are up. Only the ones that walk the island on foot can.</summary>
        internal void Press(Vector3 target,float speed,float keep)
        {
            if(!Summoned || !presentation || Stunned || Time.deltaTime<=0) return;
            var toward=Vector3.ProjectOnPlane(target-transform.position,Vector3.up);
            float by=Mathf.Min(toward.magnitude-keep,speed*Time.deltaTime);
            if(by<=0) { presentation.MovePassage(toward,Vector3.zero,0,false,true); return; }
            var goal=transform.position+toward.normalized*by;
            const int areas=UnityEngine.AI.NavMesh.AllAreas;
            if(!UnityEngine.AI.NavMesh.SamplePosition(transform.position,out var from,.6f,areas)) return;
            if(UnityEngine.AI.NavMesh.Raycast(from.position,goal,out var edge,areas)) goal=edge.position;
            else if(UnityEngine.AI.NavMesh.SamplePosition(goal,out var floor,.6f,areas)) goal=floor.position;
            var step=goal-transform.position;
            transform.position=goal;
            presentation.MovePassage(toward,step/Time.deltaTime,0,false,true);
        }
        internal ShallowsPresentation Presentation => presentation;
        internal bool CanSpeak => presentation && isActiveAndEnabled && !returning && transform.position.y>(Summoned ? -1.3f : -.7f);
        internal bool CanGrasp => CanSpeak && !Stunned && coverPath==null && !Adversary && transform.position.y>(Summoned ? -1.3f : -.35f);
        internal void BeginGrasp()
        {
            grasping=true;
            if(InPassage || route!=null) presentation.HoldPassage();
        }
        internal void EndGrasp()
        {
            grasping=false;
            if(presentation) presentation.LetGo();
        }
        void Update()
        {
            if(coverPath!=null || grasping && !returning)return;
            if(Stunned && !returning)
            {
                if((InPassage || route!=null) && Time.deltaTime>0) presentation.MovePassage(presentation.transform.forward,Vector3.zero,0,false,false);
                return;
            }
            if(Adversary && CanContest)
            {
                if(Time.deltaTime>0)
                    presentation.MovePassage(Adversary.position-transform.position,Vector3.zero,0,false,Reaching);
                return;
            }
            if (route!=null && !returning)
            {
                route.Tick(presentationAllowed && !Seen,DoorTarget);
                if (AtDoor && !doorAnnounced)
                {
                    doorAnnounced=true;
                    GameEvents.RaiseFigureAtDoor(this);
                }
                return;
            }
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
        public bool AtDoor => DoorTarget && (route==null || route.Arrived) && (!InPassage || passage.Arrived);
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
            if (coverPath==null && presentation && !InPassage && route==null) presentation.SetAuthorized(presentationAllowed && !Seen);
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
            if(Seen || Stunned || returning || grasping || !isActiveAndEnabled || path is not {Length: > 1}) return false;
            bool rejoining=AtPathEnd && diverted;
            if(AtPathEnd && !rejoining) return false;
            Vector3 from=transform.position;
            if (route!=null && !route.Set(path[rejoining ? step : step+1])) return false;
            if(!rejoining) step++;
            diverted=false;
            if(InPassage) passage.Target(step,DoorTarget);
            else if(route==null)
            {
                transform.position=path[step];
                if (presentation) presentation.Step(transform.position - from, false, AtDoor);
            }
            if (rejoining) return true;
            GameEvents.RaiseFigureAdvanced(new(figureId,from,path[step],step));
            if(everSeen)GameEvents.RaiseStorySignal("figure-advanced");
            if(route==null && !InPassage && AtDoor) GameEvents.RaiseFigureAtDoor(this);
            return true;
        }
        internal void WitnessBlock(Vector3 position,float radius)
        {
            if(returning || !isActiveAndEnabled || !presentation) return;
            Vector3 chest=transform.position+Vector3.up*1.3f;
            Vector3 target=position+Vector3.up*1.25f;
            if((chest-target).sqrMagnitude>radius*radius ||
                Physics.Linecast(chest,target,CollisionLayers.PlayerClearanceMask & ~LayerMask.GetMask("Drowned","Player","Enemy"),QueryTriggerInteraction.Ignore)) return;
            presentation.WitnessBlock(target);
        }

        internal void Repelled(bool byKeeper=false)
        {
            if (!returning && presentation && isActiveAndEnabled) presentation.Repelled(byKeeper);
        }

        public void StepBack()
        {
            if (returning || grasping || path == null || step <= 0) return;
            diverted=false;
            Vector3 from = transform.position;
            if (route!=null && !route.Set(path[step-1])) return;
            --step;
            doorAnnounced=false;
            if (route!=null) return;
            if(InPassage) { passage.Target(step,false); return; }
            transform.position = path[step];
            if (presentation) presentation.Step(transform.position - from, true);
        }

        public void Divert(Vector3 target, float distance)
        {
            if (Seen || returning || grasping || !isActiveAndEnabled || distance<=0) return;
            Vector3 flat = target - transform.position;
            flat.y = 0;
            if (flat.sqrMagnitude <= .01f) return;
            Vector3 offset = flat.normalized * Mathf.Min(distance, flat.magnitude);
            diverted=true;
            if(InPassage) { passage.Divert(target,distance); return; }
            var landing=transform.position+offset;
            if (Floor(landing,out float ground)) landing.y=ground;
            offset=landing-transform.position;
            transform.position=landing;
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
