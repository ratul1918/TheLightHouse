using UnityEngine;

namespace TheLightHouse
{
    // Foot targets stay in world space between heel strikes, including during the pivot.
    internal sealed class ShoreStride
    {
        sealed class Boot
        {
            readonly HumanLeg leg;
            internal readonly Transform thigh;
            internal Vector3 point;
            internal Quaternion heading;
            internal float pitch;
            internal HumanLeg Leg => leg;
            internal Vector3 Goal => point + leg.Roll(pitch, heading);

            internal Boot(Animator rig, bool left)
            {
                leg = HumanLeg.Measure(rig, left);
                thigh = rig.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            }

            internal void Place(Vector3 goal, Quaternion roll) => leg.Solve(goal, heading, roll, 1);
            internal void Fit() => leg.Solve(Goal, heading, Quaternion.Euler(pitch, 0, 0), 1);
        }

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Walk = Animator.StringToHash("Base Layer.Locomotion");
        static readonly int Tint = Shader.PropertyToID("_BaseColor");
        static readonly int Gloss = Shader.PropertyToID("_Smoothness");
        readonly Transform actor, hips, chest, head;
        readonly Transform[] arms;
        float rise, swinging, arm, armLate, stepping;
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
        internal Vector3 Course => direction;
        internal Vector3 End => start + direction * distance;
        internal float Water => tide + FerrySwell.Field(actor.position, sea).y;
        internal float Depth => Mathf.Max(0, Water - actor.position.y);

        internal ShoreStride(Transform owner, Animator animator, Vector3 origin, Vector3 end, Vector3 eye,
            Collider island, float restHeight, float pace, float length, float pivotSeconds, float width, float clearance)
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
            arms = new[] { Bone(HumanBodyBones.LeftUpperArm), Bone(HumanBodyBones.LeftLowerArm), Bone(HumanBodyBones.LeftHand),
                Bone(HumanBodyBones.RightUpperArm), Bone(HumanBodyBones.RightLowerArm), Bone(HumanBodyBones.RightHand) };
            faceCalibrated = FacialGaze.Calibrate(rig, head, out headRest);
            left = new Boot(rig, true);
            right = new Boot(rig, false);
            skins = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            previous = new MaterialPropertyBlock[skins.Length];
            for (int i = 0; i < skins.Length; i++)
            {
                previous[i] = new MaterialPropertyBlock();
                skins[i].GetPropertyBlock(previous[i]);
            }
            stance = width;
            ankleHeight = left.Leg.Sole;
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
            Ground(p + facing * new Vector3(sign * stance, 0, left.Leg.Ahead)) + Vector3.up * ankleHeight;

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
            // Heel off, through, and heel down again. The other heel starts to rise before this one lands.
            var standing = swing == left ? right : left;
            float bend = (pivot ? .35f : 1) * (1 - .55f * load);
            float off = pivot ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, phase)) * (step == strides - 1 ? .3f : 1);
            standing.pitch = Mathf.Lerp(standing.pitch, 24 * off * bend, 1 - Mathf.Exp(-delta * 22));
            float roll = Mathf.Lerp(24, -15, Mathf.SmoothStep(0, 1, phase / .85f));
            if (step == strides) roll = Mathf.Lerp(24, 0, phase);
            swing.pitch = Mathf.Lerp(swing.pitch, roll * bend, 1 - Mathf.Exp(-delta * 22));
            lift = arc * .012f;
            stepping = Mathf.Cos(Mathf.PI * phase) * -side;
            float plant=Mathf.SmoothStep(0,1,Mathf.Clamp01(phase*1.8f));
            sway=-side*arc*Mathf.Lerp(.022f,.04f,load);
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
                // His own legs take him down. The old clip threw his whole back behind his heels.
                rig.CrossFadeInFixedTime(Walk, .3f);
                settled = actor.position;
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

        // How much higher the hips could be before this leg is straight.
        float Room(Boot boot)
        {
            if (moving && boot == swing && phase > .12f && phase < .9f) return .3f;
            var to = boot.Goal - boot.thigh.position;
            float leg = boot.Leg.Reach * 1.02f, across = new Vector2(to.x, to.z).magnitude;
            return across < leg ? to.y + Mathf.Sqrt(leg * leg - across * across) : 0;
        }

        Vector3 settled;
        static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        /// <summary>
        /// An old man getting down on his knees. The right foot goes back and that knee takes the ground, the left follows,
        /// and he sits back on his heels with his back upright.
        /// </summary>
        void Lower()
        {
            float drop = Smooth(0, .56f, kneeling), rest = Smooth(.78f, 1, kneeling);
            float effort = Mathf.Sin(Mathf.PI * Mathf.Clamp01(kneeling / .9f));
            var facing = actor.rotation;
            Vector3 ahead = facing * Vector3.forward, moved = actor.position - settled;
            float thigh = left.Leg.Thigh, shin = left.Leg.Shin;
            float joint = (left.thigh.position.y + right.thigh.position.y) * .5f - actor.position.y;
            float standing = joint + rise, kneel = .08f + thigh * Mathf.Lerp(.97f, .84f, rest);
            float back = -.30f * drop - .10f * rest;
            hips.position += Vector3.up * (Mathf.Lerp(standing, kneel, drop) - joint) + ahead * back;
            hips.rotation = Quaternion.AngleAxis(3 * drop + 9 * effort, actor.right) * hips.rotation;
            Fold(right, Smooth(.02f, .50f, kneeling));
            Fold(left, Smooth(.48f, .86f, kneeling));

            float heart = Smooth(.12f, .62f, kneeling) * (1 - Smooth(.35f, .95f, sink)), loose = Smooth(.1f, .6f, kneeling);
            StrideGait.Hang(actor, arms[0], arms[1], arms[2], -1, new(.20f + .3f * sink, -1, .22f + .25f * effort), new(.02f + .2f * sink, -.8f, .62f), loose);
            StrideGait.Hang(actor, arms[3], arms[4], arms[5], 1, Vector3.Lerp(new(.20f + .3f * sink, -1, .22f), new(.22f, -1, .30f), heart),
                Vector3.Lerp(new(.02f + .2f * sink, -.8f, .62f), new(-.80f, .62f, .55f), heart), loose);

            void Fold(Boot boot, float amount)
            {
                var hip = boot.thigh.position;
                var folded = hip + ahead * (.13f - shin * .97f);
                folded.y = actor.position.y + .10f;
                var goal = Vector3.Lerp(boot.point + moved, folded, amount) + Vector3.up * (.07f * Mathf.Sin(Mathf.PI * amount));
                boot.Place(goal, Quaternion.Euler(142 * amount, 0, 0));
            }
        }

        float bow, turnLead, coatLag;
        internal void Pose(Vector3 eye, float attention,float nod,float glance=0)
        {
            if (Time.deltaTime <= 0) return;
            if (!moving && !retiring) rig.SetFloat(Speed, 0);
            const float weight = 1;
            HumanLeg.Carry(hips, actor, left.Leg, right.Leg, 1);
            if (retiring) Lower();
            else
            {
                if (!moving && !retiring) preTurn=Mathf.MoveTowards(preTurn,-side*.032f*Mathf.Clamp01(nod/4),Time.deltaTime*.075f);
                float settle= moving || retiring ? 0 : preTurn+.009f*Mathf.Sin(Time.time*.96f)*attention;
                if (!moving) { left.pitch = Mathf.MoveTowards(left.pitch, 0, Time.deltaTime * 90); right.pitch = Mathf.MoveTowards(right.pitch, 0, Time.deltaTime * 90); }
                hips.position += actor.right * ((sway+settle) * weight);
                // Stand him up until the leg that carries him is nearly straight. He bends again as the water takes his weight.
                float room = Mathf.Min(Room(left), Room(right));
                rise = Mathf.Lerp(rise, Mathf.Clamp(room - .045f * load, -.22f, .27f), 1 - Mathf.Exp(-Time.deltaTime * (rise == 0 ? 1000 : 20)));
                hips.position += Vector3.up * ((rise + lift) * weight);
                left.Fit();
                right.Fit();
                // The opposite arm goes with each leg.
                swinging = Mathf.MoveTowards(swinging, moving && index >= pivots ? 1 : moving ? .35f : 0, Time.deltaTime * 1.5f);
                arm = Mathf.Lerp(arm, stepping, 1 - Mathf.Exp(-Time.deltaTime * 14));
                armLate = Mathf.Lerp(armLate, arm, 1 - Mathf.Exp(-Time.deltaTime * 9));
                float reach = .27f * (1 - .45f * load);
                for (int i = 0; i < 2; i++)
                {
                    int s = i == 0 ? -1 : 1;
                    StrideGait.Hang(actor, arms[i * 3], arms[i * 3 + 1], arms[i * 3 + 2], s, new(.17f + .12f * load, -1, .02f - s * reach * arm),
                        new(.05f + .10f * load, -1 + .15f * load, .20f - s * (reach + .05f) * armLate), swinging * weight);
                }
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
                Quaternion.AngleAxis(breathe + bow*.55f + load * 6.5f + sink * 9, actor.right) * chest.rotation;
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
