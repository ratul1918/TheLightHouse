using UnityEngine;

namespace TheLightHouse
{
    // Foot targets stay in world space between heel strikes, including during the pivot.
    internal sealed class ShoreStride
    {
        sealed class Boot
        {
            internal readonly Transform thigh, knee, ankle;
            internal readonly Quaternion rest;
            internal Vector3 point;
            internal Quaternion heading;

            internal Boot(Animator rig, Transform actor, bool left)
            {
                thigh = rig.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                knee = rig.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                ankle = rig.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                rest = Quaternion.Inverse(actor.rotation) * ankle.rotation;
            }

            internal void Fit(Vector3 target, Quaternion facing, float weight)
            {
                var pole = facing * Vector3.forward;
                CraneFootPlant.SolveLimb(thigh, knee, ankle, Vector3.Lerp(ankle.position, target, weight), pole);
                ankle.rotation = Quaternion.Slerp(ankle.rotation, facing * rest, weight);
            }
        }

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Walk = Animator.StringToHash("Base Layer.Locomotion");
        static readonly int Kneel = Animator.StringToHash("Base Layer.Farewell");
        static readonly int Tint = Shader.PropertyToID("_BaseColor");
        static readonly int Gloss = Shader.PropertyToID("_Smoothness");
        readonly Transform actor, hips, chest, head;
        readonly Animator rig;
        readonly RuntimeAnimatorController original;
        readonly CraneAnimation presentation;
        readonly Boot left, right;
        readonly ShoreWake wake;
        readonly Material sea;
        readonly float tide, ankleHeight, stance, stepHeight;
        readonly Collider bed;
        readonly SkinnedMeshRenderer[] skins;
        readonly MaterialPropertyBlock[] previous;
        readonly MaterialPropertyBlock block = new();
        readonly Vector3 start, direction;
        readonly Quaternion introduction, outbound, headRest;
        readonly bool faceCalibrated;
        readonly float distance, restLevel;
        readonly int pivots, strides;
        readonly float stepSeconds, turnSeconds;
        int index;
        float preTurn, phase, load, wetness, kneeling, sink, look, lift, sway, gazeWeight = 1;
        bool moving, retiring;
        Vector3 last, landing;
        Quaternion landingFacing;
        float interval;
        Quaternion lastHeading;
        Boot swing;
        float side;
        internal bool LookingBack => index >= pivots && !AtRest && Depth > .18f && Depth < .37f;
        internal bool AtRest => index >= pivots + strides + 1;
        internal float Water => tide + FerrySwell.Field(actor.position, sea).y;
        internal float Depth => Mathf.Max(0, Water - actor.position.y);

        internal ShoreStride(Transform owner, Animator animator, Vector3 origin, Vector3 end, Vector3 eye,
            Collider island, float restHeight, float pace, float length, float pivotSeconds, float width, float sole, float clearance)
        {
            actor = owner;
            rig = animator;
            original = rig.runtimeAnimatorController;
            var shore = Resources.Load<AnimatorOverrideController>("CraneShore");
            if (shore && shore.runtimeAnimatorController == original) rig.runtimeAnimatorController = shore;
            bed = island;
            presentation = owner.GetComponent<CraneAnimation>();
            if (presentation) presentation.ShorePerformance = true;
            wake = Object.FindAnyObjectByType<ShoreWake>();
            var ocean = GameObject.Find("Open Sea");
            var surface = ocean ? ocean.GetComponent<Renderer>() : null;
            sea = surface ? surface.sharedMaterial : null;
            tide = wake ? wake.Level : surface ? surface.bounds.center.y : -.55f;
            hips = Bone(HumanBodyBones.Hips);
            chest = Bone(HumanBodyBones.Chest);
            head = Bone(HumanBodyBones.Head);
            faceCalibrated = FacialGaze.Calibrate(rig, head, out headRest);
            left = new Boot(rig, owner, true);
            right = new Boot(rig, owner, false);
            skins = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            previous = new MaterialPropertyBlock[skins.Length];
            for (int i = 0; i < skins.Length; i++)
            {
                previous[i] = new MaterialPropertyBlock();
                skins[i].GetPropertyBlock(previous[i]);
            }
            stance = width;
            ankleHeight = sole;
            stepHeight = clearance;
            start = Ground(origin);
            direction = Vector3.ProjectOnPlane(end - start, Vector3.up).normalized;
            distance = Vector3.ProjectOnPlane(end - start, Vector3.up).magnitude;
            introduction = Quaternion.LookRotation(Vector3.ProjectOnPlane(eye - start, Vector3.up));
            outbound = Quaternion.LookRotation(direction);
            restLevel = Mathf.Min(restHeight, tide - 1.55f);
            float turn = Quaternion.Angle(introduction, outbound);
            pivots = Mathf.Max(2, Mathf.CeilToInt(turn / 38f));
            strides = Mathf.Max(2, Mathf.CeilToInt(distance / length));
            stepSeconds = distance / strides / pace;
            turnSeconds = pivotSeconds;
            side = Vector3.SignedAngle(introduction * Vector3.forward, direction, Vector3.up) >= 0 ? 1 : -1;
            actor.SetPositionAndRotation(start, introduction);
            left.heading = right.heading = introduction;
            left.point = Target(start, introduction, -1);
            right.point = Target(start, introduction, 1);
            rig.applyRootMotion = false;
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            rig.speed = 1;
            rig.SetFloat(Speed, 0);
            rig.CrossFadeInFixedTime(Walk, .18f);
        }

        Transform Bone(HumanBodyBones bone) => rig.GetBoneTransform(bone);

        Vector3 Ground(Vector3 p)
        {
            var ray = new Ray(new Vector3(p.x, tide + 4, p.z), Vector3.down);
            return bed.Raycast(ray, out var hit, 10f) ? hit.point : p;
        }

        Vector3 Target(Vector3 p, Quaternion facing, float sign) =>
            Ground(p + facing * Vector3.right * (sign * stance)) + Vector3.up * ankleHeight;

        internal void BeginWalk()
        {
            moving = true;
            rig.SetFloat(Speed, 1.6f, .09f, Time.deltaTime);
            rig.CrossFadeInFixedTime(Walk, .24f, 0);
            StartStep();
        }

        void StartStep()
        {
            swing = side > 0 ? right : left;
            last = swing.point;
            lastHeading = swing.heading;
            bool pivot=index<pivots;
            float station=Mathf.Clamp(index-pivots+1,0,strides)*distance/strides;
            landingFacing=pivot ? Quaternion.Slerp(introduction,outbound,
                Mathf.Min(1,(index+1f)/(pivots-1))) : outbound;
            landing=Target(start+direction*station,landingFacing,side);
            float waterAtBoot=wake ? wake.Height(landing) : Water;
            float nextDepth=Mathf.Max(0,waterAtBoot-landing.y+ankleHeight);
            load=Mathf.SmoothStep(0,1,Mathf.Clamp01((Depth+nextDepth)*.5f/.62f));
            interval=pivot ? turnSeconds : stepSeconds*(1+load*.76f+.04f*load*side);
            if(!pivot && (index==pivots || index==pivots+strides))interval*=1.12f;
        }

        internal void Advance(float delta)
        {
            if (AtRest || delta <= 0) return;
            bool pivot = index < pivots;
            float duration = interval;
            phase = Mathf.Min(1, phase + delta / duration);
            float u = Mathf.SmoothStep(0, 1, phase);
            float swingPhase = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f+.045f*load,.94f,phase));
            float arc = Mathf.Sin(phase * Mathf.PI);
            // Eyes and shoulder lead each short pivot. Keep the first and last
            // plants still and carry some angular velocity across the middle ones.
            float cycle=phase+.085f*Mathf.Sin(2*Mathf.PI*(phase-.5f));
            float turnFraction=Mathf.Lerp(u,cycle,Mathf.Sin(Mathf.PI*(index+phase)/pivots)*.58f);
            var facing = pivot ? Quaternion.Slerp(introduction, outbound, (index+turnFraction)/pivots) : outbound;
            float sign=Mathf.Sign(Vector3.SignedAngle(introduction*Vector3.forward,direction,Vector3.up));
            turnLead=pivot ? sign*7.5f*Mathf.Sin(Mathf.PI*(index+phase)/pivots) : 0;
            coatLag=Mathf.Lerp(coatLag,side*arc*(1-.64f*load),1-Mathf.Exp(-delta*6.8f));
            int step = index - pivots;
            float stride = distance / strides;
            // Move the pelvis between the stationary boot and the next contact.
            float travel = step + phase - .5f;
            if (step == 0) travel = .5f * phase * phase;
            if (step == strides) travel = strides - .5f * (1 - phase) * (1 - phase);
            var center = Ground(start + direction * (Mathf.Max(0, travel) * stride));
            actor.SetPositionAndRotation(center, facing);
            var foot=Vector3.Lerp(last,landing,swingPhase);
            float clearance=stepHeight*(pivot ? .65f : 1+.6f*load);
            foot.y=Mathf.Max(foot.y,Ground(foot).y+ankleHeight)+arc*clearance;
            swing.point=foot;
            swing.heading=Quaternion.Slerp(lastHeading,landingFacing,u);
            float roll=Mathf.Sin(2*Mathf.PI*phase)*arc;
            swing.heading*=Quaternion.Euler(roll*(pivot?3:9)*(1-.55f*load),0,0);
            lift=arc*.028f*(1-.5f*load);
            float plant=Mathf.SmoothStep(0,1,Mathf.Clamp01(phase*1.8f));
            sway=-side*arc*Mathf.Lerp(.026f,.042f,load);
            if(index==0) sway+=preTurn*(1-plant);
            // Short pivot steps and loaded wading steps must not play a full running stride.
            rig.SetFloat(Speed, pivot ? .42f : Mathf.Clamp(stride/duration,.48f,1.6f), .08f, delta);
            rig.speed = Mathf.Clamp(.625f / duration, .55f, 1.36f);
            if (phase < 1) return;
            var contact = swing.point - Vector3.up * ankleHeight;
            float immersion=(wake ? wake.Height(contact) : Water)-contact.y;
            if (wake && immersion>=-.012f) wake.Contact(contact,true,immersion<.09f && load<.15f,true,
                Vector3.ProjectOnPlane(landing-last,Vector3.up)/duration,Mathf.Clamp01(immersion/1.5f),farewell:true);
            else GameEvents.RaiseAudioCue(new(side > 0 ? "footstep.wetstone.walk.01" : "footstep.wetstone.walk.02",
                contact, pivot ? .09f : .18f));
            index++;
            phase = 0;
            side = -side;
            if (!AtRest) StartStep();
            else
            {
                moving = false;
                rig.speed = 1;
                rig.SetFloat(Speed, 0, .12f, delta);
                rig.CrossFadeInFixedTime(Walk, .34f);
            }
        }

        internal void Kneeling(float amount, float immersion)
        {
            if (!retiring)
            {
                retiring = true;
                rig.SetFloat(Speed, 0);
                rig.CrossFadeInFixedTime(Kneel, .46f, 0);
                if (wake) wake.Contact(actor.position,true,false,true,Vector3.down*.56f,.25f,farewell:true);
            }
            kneeling = amount;
            sink = immersion;
            // Ease off the planted knees only after the body settles into the water.
            var basePoint = Ground(start + direction * distance);
            var drift = direction * (.66f * sink) + actor.right * (.11f * Mathf.Sin(Mathf.PI * sink));
            basePoint.y += (Water - tide) * amount;
            basePoint.y = Mathf.Lerp(basePoint.y, restLevel, sink);
            actor.position = basePoint + drift;
        }

        float bow, turnLead, coatLag;
        internal void Pose(Vector3 eye, float attention,float nod,float glance=0)
        {
            if (Time.deltaTime <= 0) return;
            if (!moving && !retiring) rig.SetFloat(Speed, 0);
            float weight = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(kneeling * 2.8f));
            if (weight > 0)
            {
                if (!moving && !retiring) preTurn=Mathf.MoveTowards(preTurn,-side*.032f*Mathf.Clamp01(nod/4),Time.deltaTime*.075f);
                float settle= moving || retiring ? 0 : preTurn+.009f*Mathf.Sin(Time.time*.96f)*attention;
                hips.position += (actor.right * (sway+settle) + Vector3.up * (lift - .05f - .052f * load)) * weight;
                left.Fit(left.point, left.heading, weight);
                right.Fit(right.point, right.heading, weight);
            }
            bow=Mathf.MoveTowards(bow,nod,Time.deltaTime*9);
            float breathe = (Mathf.Sin(Time.time*1.54f)+.17f*Mathf.Sin(Time.time*3.08f+.5f)
                -.38f*Mathf.Clamp01(bow*.25f))*(1-sink);
            chest.position+=actor.up*(.005f*breathe*weight);
            // Turn the eyes and head together, then let the chin fall on the last breath.
            Vector3 gaze = eye - head.position;
            gaze=Quaternion.AngleAxis(glance*32,Vector3.up)*gaze;
            gaze.y-=Mathf.Tan(bow*.65f*Mathf.Deg2Rad)*gaze.magnitude;
            float yaw = Vector3.SignedAngle(actor.forward, Vector3.ProjectOnPlane(gaze, Vector3.up), Vector3.up);
            look = Mathf.MoveTowardsAngle(look, Mathf.Clamp(yaw, -86, 86) * attention, 85 * Time.deltaTime);
            chest.rotation = Quaternion.AngleAxis(look*.38f + turnLead*.45f + coatLag*2.1f, Vector3.up) *
                Quaternion.AngleAxis(-sway*68f + breathe*.45f,actor.forward)*
                Quaternion.AngleAxis(breathe + bow*.55f + load * 6.5f + sink * 20, actor.right) * chest.rotation;
            float pitch = -Mathf.Atan2(gaze.y, Vector3.ProjectOnPlane(gaze,Vector3.up).magnitude) * Mathf.Rad2Deg;
            if (retiring) coatLag=Mathf.MoveTowards(coatLag,0,Time.deltaTime*2f);
            head.rotation = Quaternion.AngleAxis(look*.62f + turnLead, Vector3.up) *
                Quaternion.AngleAxis(Mathf.Clamp(pitch, -18, 15) * attention + 12 * sink, head.right) * head.rotation;
            gazeWeight = Mathf.MoveTowards(gazeWeight, attention, Time.deltaTime * 3.2f);
            if (faceCalibrated && !retiring && gazeWeight > 0 && !AtRest)
            {
                float response = Mathf.SmoothStep(0, 1, gazeWeight) * (1 - Mathf.SmoothStep(0, 1, Mathf.Abs(look) / 25f));
                var target = Quaternion.LookRotation(gaze) * headRest;
                head.rotation = Quaternion.Slerp(head.rotation, target, .93f * response);
            }
            presentation?.FocusEyes(head.position+gaze, gazeWeight);
            float damp = Mathf.Clamp01(Depth / 1.15f);
            if (damp <= wetness + .015f) return;
            wetness = damp;
            foreach (var skin in skins)
            {
                var mat = skin.sharedMaterial;
                if (!mat || !mat.HasProperty(Tint)) continue;
                skin.GetPropertyBlock(block);
                var c = mat.GetColor(Tint);
                block.SetColor(Tint, Color.Lerp(c, new Color(c.r * .70f, c.g * .76f, c.b * .82f, c.a), damp));
                if (mat.HasProperty(Gloss)) block.SetFloat(Gloss, Mathf.Lerp(mat.GetFloat(Gloss), .58f, damp));
                skin.SetPropertyBlock(block);
            }
        }

        internal void Release()
        {
            if (presentation) presentation.ShorePerformance = false;
            if (rig)
            {
                rig.speed = 1;
                rig.runtimeAnimatorController = original;
            }
            for (int i = 0; i < skins.Length; i++) if (skins[i]) skins[i].SetPropertyBlock(previous[i]);
        }
    }
}
