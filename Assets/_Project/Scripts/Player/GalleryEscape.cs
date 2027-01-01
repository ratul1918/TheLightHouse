using UnityEngine;

namespace TheLightHouse
{
    [DisallowMultipleComponent]
    public sealed class GalleryEscape : MonoBehaviour
    {
        const float Court=.15f, Deck=LighthouseLayoutSettings.LanternDeckHeight;
        const int Rungs=88;
        const float Step=(Deck-Court)/Rungs;
        [SerializeField,Min(.1f)] float ascent=1.10f, descent=1.34f, mountTime=1.15f;
        [SerializeField,Min(0)] float audibleRadius=7, exertion=2;
        [SerializeField] float cameraRoll=1.25f;
        [SerializeField,Range(0,20)] float descentPitch=10f, idlePitch=5f;
        FirstPersonController player;
        PlayerHealthState health;
        NoiseEmitter noise;
        SaveSystem save;
        Transform rail;
        FPVFlashlightHandsController torch;
        CampaignAxeEquipment weapon;
        bool equipped,lightOn,upper,firstAct;
        FinaleDirector finale;
        float progress,height,speed,look;
        Transform eye;
        internal float Reach => stage==Stage.Climb?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,1,stage==Stage.Exit?1-progress:progress));
        int contact;
        Vector3 origin;
        Quaternion facing;
        float pitch;
        enum Stage { Free, Mount, Climb, Exit }
        Stage stage;
        internal bool Active=>stage!=Stage.Free;
        internal bool Ready=>rail && (!firstAct || save && (save.HasCommittedStoryFlag("A1-B03") || save.Data.flags.Contains("A1-B03")));
        internal Transform UpperMark {get;private set;}
        internal Transform LowerMark {get;private set;}
        internal bool CanDescend => Ready && (!finale || !finale.ThreatActive);
        Transform Mark(bool high)
        {
            var point=new GameObject(high?"Gallery ladder":"Courtyard ladder").transform;
            point.SetParent(rail,false);
            point.position=Landing(high);
            return point;
        }
        internal Vector3 Landing(bool high)=>rail.TransformPoint(0,high?Deck-Court+.07f:.07f,high?1.84f:-1.26f);
        internal bool CarryingTorch=>Active && equipped;
        internal bool Lit=>lightOn;
        internal Vector3 SafePosition=>origin;
        internal bool OnRungs=>stage==Stage.Climb;

        internal static GalleryEscape Install(FirstPersonController owner)
        {
            if(!owner.gameObject.scene.name.StartsWith("Act"))return null;
            var guard=GameObject.Find("Gameplay Gallery Guard Collider");
            if(!guard)return null;
            var prefab=Resources.Load<GameObject>("EscapeLadder");
            if(!prefab)return null;
            var self=owner.gameObject.AddComponent<GalleryEscape>();
            self.eye=owner.GetComponentInChildren<Camera>().transform;self.player=owner; self.health=owner.GetComponent<PlayerHealthState>();
            self.noise=owner.GetComponent<NoiseEmitter>();self.save=FindAnyObjectByType<SaveSystem>();
            self.finale=FindAnyObjectByType<FinaleDirector>();
            self.firstAct=owner.gameObject.scene.name=="Act1";
            // Between posts 10 and 11, east of the generator partition in Acts 3–5.
            var turn=Quaternion.Euler(0,-22.5f,0);
            self.rail=Instantiate(prefab,Vector3.up*Court-turn*Vector3.forward*7.18f,turn).transform;
            self.AttachWallShoes();
            self.UpperMark=self.Mark(true);
            self.LowerMark=self.Mark(false);
            self.Lamp(new(.66f,Deck-Court+1.28f,.06f),Quaternion.identity);
            self.Lamp(new(.5f,2.35f,-.08f),Quaternion.Euler(0,180,0));
            foreach(var part in new[]{"Handrail","Iron Curb","Guard Collider"})
            {
                var ring=GameObject.Find("Gameplay Gallery "+part);
                ring.transform.rotation=Quaternion.Euler(0,-7.5f,0);
                var replacement=self.rail.Find(part).GetComponent<MeshFilter>().sharedMesh;
                if(ring.TryGetComponent<MeshFilter>(out var filter))filter.sharedMesh=replacement;
                if(ring.TryGetComponent<MeshCollider>(out var solid))solid.sharedMesh=replacement;
            }

            self.OpenStairRail();
            return self;
        }

        // The stairs end beside the ladder, with their own rail in between. The last steps open straight onto the gallery.
        void OpenStairRail()
        {
            var stairs=GameObject.Find("Upper Tower Spiral");
            if(!stairs)return;
            var done=new System.Collections.Generic.Dictionary<Mesh,Mesh>();
            foreach(Transform part in stairs.transform)
            {
                if(part.name.Contains("Tread"))continue;
                if(part.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh)filter.sharedMesh=Opened(filter.sharedMesh,part,done);
                if(part.TryGetComponent<MeshCollider>(out var solid) && solid.sharedMesh)solid.sharedMesh=Opened(solid.sharedMesh,part,done);
            }
        }

        [SerializeField] Vector2 stairGap=new(151,173);
        Mesh Opened(Mesh source,Transform part,System.Collections.Generic.Dictionary<Mesh,Mesh> done)
        {
            if(done.TryGetValue(source,out var ready))return ready;
            done[source]=source;
            if(!source.isReadable)return source;
            var points=source.vertices;
            for(int i=0;i<points.Length;i++)points[i]=part.TransformPoint(points[i]);
            Mesh copy=null;
            var kept=new System.Collections.Generic.List<int>();
            for(int s=0;s<source.subMeshCount;s++)
            {
                var corners=source.GetTriangles(s);
                kept.Clear();
                for(int i=0;i<corners.Length;i+=3)
                {
                    var at=(points[corners[i]]+points[corners[i+1]]+points[corners[i+2]])/3;
                    float round=Mathf.Repeat(Mathf.Atan2(at.x,at.z)*Mathf.Rad2Deg,360),out_=new Vector2(at.x,at.z).magnitude;
                    if(at.y>Deck-.55f && out_ is >4.45f and <4.9f && round>stairGap.x && round<stairGap.y)continue;
                    kept.Add(corners[i]);kept.Add(corners[i+1]);kept.Add(corners[i+2]);
                }
                if(kept.Count==corners.Length)continue;
                if(!copy){copy=Instantiate(source);copy.name=source.name+" Open";}
                copy.SetTriangles(kept,s);
            }
            return done[source]=copy ? copy : source;
        }

        // A lamp beside the gap, so the way down is the brightest thing on the rail, and one where it lands.
        void Lamp(Vector3 at,Quaternion facing)
        {
            var body=new GameObject("Ladder lamp");
            body.transform.SetParent(rail,false);
            body.transform.SetLocalPositionAndRotation(at,facing);
            body.AddComponent<MeshFilter>().sharedMesh=lampMesh ? lampMesh : lampMesh=HarrowJoinery.StairLamp();
            var iron=rail.GetComponent<MeshRenderer>().sharedMaterial;
            if(!lampGlass)
            {
                lampGlass=new Material(Shader.Find("Universal Render Pipeline/Lit")) { name="Ladder lamp glass" };
                lampGlass.SetColor("_BaseColor",new(1,.78f,.45f));
                lampGlass.EnableKeyword("_EMISSION");
                lampGlass.SetColor("_EmissionColor",new Color(1,.58f,.24f)*2.1f);
            }
            body.AddComponent<MeshRenderer>().sharedMaterials=new[]{iron,lampGlass};
            var glow=new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(body.transform,false);
            glow.transform.localPosition=new(0,0,.34f);
            glow.type=LightType.Point;
            glow.color=new(1,.66f,.36f);
            glow.intensity=lampStrength;
            glow.range=4.6f;
            glow.shadows=LightShadows.None;
        }
        static Mesh lampMesh;
        static Material lampGlass;
        [SerializeField,Min(0)] float lampStrength=1.7f;

        [SerializeField,Min(.2f)] float wallSpan=1.68f;
        void AttachWallShoes()
        {
            var asset=Resources.Load<GameObject>("WallShoe");
            if(!asset)return;
            var source=asset.GetComponentInChildren<MeshFilter>().sharedMesh;
            var size=source.bounds.size;
            var material=rail.GetComponent<MeshRenderer>().sharedMaterial;
            foreach(float x in new[]{-.38f,.38f})
            {
                var shoe=new GameObject("Stone anchor");
                shoe.transform.SetParent(rail,false);
                shoe.transform.localPosition=new Vector3(x,.16f,wallSpan*.5f-.055f);
                shoe.transform.localScale=new Vector3(.19f/size.x,.30f/size.y,wallSpan/size.z);
                shoe.AddComponent<MeshFilter>().sharedMesh=source;
                shoe.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
        }

        internal string Prompt()
        {
            if(Active)return Controls.Pad ? "Stick  Up and down" : "W  Up    S  Down";
            if(!Ready || !player.MovementEnabled || player.InteractionBlocked || !player.Grounded ||
                player.IsCrouching || health && health.IsCaught || CinematicView.Current && CinematicView.Current.Busy)return null;
            var local=rail.InverseTransformPoint(transform.position);
            upper=local.y>Deck-Court-.18f;
            if(upper && !CanDescend)return null;
            if(Mathf.Abs(local.y-(upper?Deck-Court:0))>.19f || Mathf.Abs(local.x)>1.02f)return null;
            float range=upper?local.z:-local.z;
            if(range<.24f || range>(upper?2.7f:2.1f))return null;
            if(Vector3.Dot(transform.forward,rail.forward)*(upper?-1:1)<-.05f)return null;
            return upper?"Climb Down · Courtyard":"Climb Up · Lantern";
        }

        internal void Mount()
        {
            if(Active || Prompt()==null)return;
            torch=player.FpvHands;
            if(torch && torch.IsTransitioning)return;
            weapon=player.GetComponent<CampaignAxeEquipment>();
            if(weapon && !weapon.BeginHandling())return;
            equipped=torch && torch.IsEquipped;lightOn=equipped && torch.IsOn;
            if(equipped)torch.Unequip();
            origin=transform.position;facing=transform.rotation;pitch=player.ViewPitch;
            player.LockControls(this,true);
            height=upper?Deck-Court-1.55f:Step;
            contact=Mathf.RoundToInt(height/Step);
            look=upper?descentPitch:0;speed=progress=0;stage=Stage.Mount;
        }

        void OnDisable(){if(Active)Release(false);}
        internal void Release(bool restore)
        {
            stage=Stage.Free;player.UnlockControls(this);
            if(weapon)weapon.EndHandling();
            if(restore && equipped && torch)torch.RestoreAfterPickup(lightOn);
            equipped=false;
        }

        internal void Tick(float input)
        {
            if(health && (health.IsCaught || health.CurrentHealth<=0) || !player.enabled ||
                CinematicView.Current && CinematicView.Current.Busy)
            { Release(false);return; }
            if(Time.timeScale==0 || !player.CanReadChart(this))return;
            float dt=Time.deltaTime;
            if(stage==Stage.Climb)
            {
                look=Mathf.MoveTowards(look,input<-.1f?descentPitch:input>.1f?0:idlePitch,dt*65);
                speed=Mathf.MoveTowards(speed,input*(input>0?ascent:descent),dt*3.8f);
                float old=height/Step;
                height=Mathf.Clamp(height+speed*dt,Step,Deck-Court-1.55f);
                int next=Mathf.RoundToInt(height/Step);
                if(next!=contact)
                {
                    contact=next;
                    noise.EmitAt(transform.position,audibleRadius,true);
                }
                if(Mathf.Abs(input)>.1f) RungSounds(old,height/Step);
                if(height<=Step && speed<0 || height>=Deck-Court-1.55f && speed>0)
                {
                    upper=speed>0;stage=Stage.Exit;progress=0;
                    origin=Landing(upper);pitch=8;facing=rail.rotation;
                }
            }
            player.Stamina.Tick(false,dt);
            if(speed>0 && stage==Stage.Climb)player.Stamina.Spend(exertion*dt,.25f);
            if(stage!=Stage.Climb)progress=Mathf.Min(1,progress+dt/(upper?mountTime:mountTime*.72f));
            float phase=stage==Stage.Climb?1:stage==Stage.Exit?1-progress:progress;
            float t=Mathf.SmoothStep(0,1,phase);
            var seat=rail.TransformPoint(0,height,-.54f);
            var at=Vector3.Lerp(origin,seat,t);
            if(upper && stage!=Stage.Climb)
            {
                at=Vector3.Lerp(origin,seat,Mathf.SmoothStep(0,1,phase*1.55f));
                at.y=Mathf.Lerp(origin.y,seat.y,Mathf.SmoothStep(0,1,(phase-.6f)*2.5f))+.1f*Mathf.Sin(phase*Mathf.PI);
            }
            float lean=player.Settings.disableBobAndFov?0:Mathf.Sin(height*Mathf.PI/Step)*t;
            transform.SetPositionAndRotation(at+rail.right*(lean*.018f),Quaternion.Slerp(facing,rail.rotation,t));
            player.RestorePitch(Mathf.Lerp(pitch,look,t));
            eye.localRotation*=Quaternion.Euler(0,0,lean*cameraRoll);
            if(progress<1)return;
            if(stage==Stage.Mount)stage=Stage.Climb;
            else if(stage==Stage.Exit)Release(true);
        }

        // Acoustic evidence above stays on the original cadence. Sound only
        // the arriving limb as it enters the planted phase of Contact().
        float bootAt, palmAt;
        void RungSounds(float from,float to)
        {
            bool up=to>from;
            float now=Time.time;
            float effort=Mathf.Clamp01(Mathf.Abs(speed)/descent);
            float gain=GameSettingsManager.ActiveAudioOptions.footstepsVolume;
            int landing=Mathf.FloorToInt(to-.5f);
            if(landing!=Mathf.FloorToInt(from-.5f) && now>=bootAt)
            {
                bootAt=now+.15f;
                int rung=landing+(up?0:1);
                bool right=(rung&1)!=0;
                // One boot takes the load, the other seats softly.
                bool loaded=((rung/4+ (right?1:0))&1)==0;
                string cue=loaded ? (right?"footstep.metal.crouch.01":"footstep.metal.crouch.02")
                    : (right?"footstep.metal.walk.02":"footstep.metal.walk.01");
                GameEvents.RaiseAudioCue(new(cue,Contact(right,false),gain*(loaded?.078f:.029f)*(.6f+.4f*effort),
                    (up?.84f:.76f)+.09f*Mathf.Sin(rung*1.83f)));
            }
            float bias=5.55f+(up?.12f:-.12f);
            int palm=Mathf.FloorToInt(to+bias);
            if(palm!=Mathf.FloorToInt(from+bias) && now>=palmAt && palm<Rungs)
            {
                palmAt=now+.58f;
                GameEvents.RaiseAudioCue(new("movement.cloth",Contact((palm&1)==(up?0:1),true),
                    gain*.078f*effort,.89f+.08f*Mathf.Sin(palm)));
            }
        }

        internal float FreeHand(bool right)
        {
            float phase=height/Step+5.55f;
            float u=Mathf.InverseLerp(.12f,.88f,Mathf.Repeat(phase-(right?0:1),2)-1);
            return Mathf.Sin(Mathf.PI*u);
        }

        internal Vector3 Contact(bool right,bool hand)
        {
            float phase=height/Step+(hand?5.55f:-.5f);
            int parity=right==hand?0:1;
            float start=Mathf.Floor((phase-parity)*.5f)*2+parity;
            float travel=Mathf.Clamp01(phase-start-1);
            float slide=hand ? Mathf.InverseLerp(.12f,.88f,travel) : travel;
            float y=(start+.5f+2*Mathf.SmoothStep(0,1,slide))*Step;
            if(hand)
            {
                // Stay on a real rung at the gallery instead of clamping a grip between rungs.
                y=Mathf.Min(y,(Rungs-.5f)*Step);
                y-=(1-Reach)*1.15f;
            }
            return rail.TransformPoint((right?1:-1)*(hand?.205f:.14f),hand ? y : Mathf.Min(y,Deck-Court-.15f)+.115f,
                (hand?0:-.15f)-(hand?.091f*FreeHand(right):.105f*Mathf.Pow(Mathf.Sin(travel*Mathf.PI),2)));
        }
    }
}
