using UnityEngine;
using TheLightHouse.Voice;

namespace TheLightHouse
{
    internal sealed class SpeechExpression
    {
        static readonly string[] Channels=FacialChannels.Names;
        readonly Animator rig;
        FacialGaze gaze;
        readonly SkinnedMeshRenderer[] skins;
        readonly int[,] slots;
        readonly int[] snarl, scowl;
        readonly SpeakerId speaker;
        readonly System.Random blinkSequence;
        VoiceLine previous;
        PhonemeTrack track;
        float nextBlink,blinkTime=1, brow;
        internal float Aperture { get; private set; }

        internal SpeechExpression(Animator rig,SpeakerId speaker)
        {
            this.speaker=speaker;
            this.rig=rig;
            blinkSequence=new System.Random(speaker==SpeakerId.Boatman ? 137 : 731);
            nextBlink=speaker==SpeakerId.Boatman ? 2.8f : 1.55f;
            skins=rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            slots=new int[skins.Length,Channels.Length];
            snarl=new int[skins.Length];
            scowl=new int[skins.Length];
            for(int i=0;i<skins.Length;i++)
            {
                var mesh=skins[i].sharedMesh;
                snarl[i]=mesh ? mesh.GetBlendShapeIndex("Snarl") : -1;
                scowl[i]=mesh ? mesh.GetBlendShapeIndex("Scowl") : -1;
                for(int j=0;j<Channels.Length;j++) slots[i,j]=mesh ? mesh.GetBlendShapeIndex(Channels[j]) : -1;
            }
        }

        static float Lid(float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.066f,t)) *
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.102f,.228f,t)));

        internal void Apply(float articulation,float interval,float concern,float fury=0)
        {
            if(Time.timeScale<=0) return;
            SubtitleUI queue=SubtitleUI.Instance;
            var line=queue ? queue.Performance : null;
            if(line && line.Speaker!=speaker) line=null;
            if(previous!=line)
            {
                previous=line;
                track=line ? PhonemeTrack.Find(line.LineId) : null;
            }
            var pose=track!=null && line ? track.At(queue.PerformanceSeconds) : default;
            bool hum=line && line.AudioType==VoiceAudioType.Hum;
            float dt=Time.deltaTime;
            blinkTime+=dt;
            nextBlink-=dt;
            if(nextBlink<=0)
            {
                // He does not blink while he is hurting someone.
                if(fury<.5f) blinkTime=0;
                nextBlink=interval*Mathf.Lerp(.68f,1.36f,(float)blinkSequence.NextDouble());
            }
            // Use the existing performance clock. A sealed hum changes cheek
            // tension through the pauses without cycling the speech visemes.
            float warmth=0;
            if(hum)
            {
                float at=queue.PerformanceSeconds;
                warmth=Mathf.SmoothStep(0,1,at/.66f)*(1-Mathf.SmoothStep(0,1,(at-4.14f)/1.3f));
                warmth*=1-.65f*Mathf.Clamp01(1-Mathf.Abs(at-3.15f)/.29f);
            }
            float seal = hum ? 1 : Mathf.SmoothStep(0,1,pose.press);
            float target = pose.open*articulation*(1-seal);
            float response = target>Aperture ? 38f : 52f;
            Aperture = seal>.9f ? 0 : Mathf.Lerp(Aperture,target,1-Mathf.Exp(-dt*response));
            if (Aperture < .002f) Aperture = 0;
            brow=Mathf.Lerp(brow,concern+pose.open*.15f,1-Mathf.Exp(-dt*4));
            // He pants through his open mouth.
            float heave=fury*(.84f+.16f*Mathf.Sin(Time.time*4.6f));
            bool torn=false;
            for(int i=0;i<skins.Length;i++)
                if(snarl[i]>=0 && skins[i]) { skins[i].SetBlendShapeWeight(snarl[i],heave*100); torn=true; }
            if(torn) fury=0;
            float open=Mathf.Max(Aperture,heave*(torn ? 0 : .42f)), bared=Mathf.Clamp01(fury*1.3f);
            Set(0,open);
            Set(1,pose.round*(1-seal));
            Set(2,Mathf.Max(pose.wide*(1-seal),bared*.6f));
            Set(3,hum ? .32f+.24f*warmth : pose.press*(1-bared));
            Set(4,pose.bite);
            Set(5,(brow+.076f*warmth)*(1-bared));
            for(int i=0;i<skins.Length;i++)
                if(scowl[i]>=0 && skins[i]) skins[i].SetBlendShapeWeight(scowl[i],bared*100);
            Set(6,Lid(blinkTime));
            Set(7,Lid(blinkTime-.012f));
            Set(8,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.03f,.14f,open)));
            Set(9,Mathf.Max(pose.teeth*articulation*(1-seal),bared*.5f));
            Set(10,pose.lift*Aperture);
            Set(11,pose.forward*Mathf.Clamp01(Aperture*3));
        }

        internal void Look(Vector3 target,float attention)
        {
            if(Time.deltaTime<=0 || !rig || !rig.isInitialized) return;
            gaze??=new FacialGaze(rig,speaker==SpeakerId.Boatman);
            gaze.Follow(target,attention,CinematicView.Current && CinematicView.Current.Reduced);
            SetEye(12,gaze.Left);
            SetEye(16,gaze.Right);
        }

        void SetEye(int start,Vector2 direction)
        {
            Set(start,-direction.x);
            Set(start+1,direction.x);
            Set(start+2,direction.y);
            Set(start+3,-direction.y);
        }

        void Set(int channel,float value)
        {
            for(int i=0;i<skins.Length;i++)
                if(slots[i,channel]>=0 && skins[i]) skins[i].SetBlendShapeWeight(slots[i,channel],Mathf.Clamp01(value)*100);
        }

        internal void Clear()
        {
            previous=null;
            track=null;
            brow=Aperture=0;
            for(int j=0;j<Channels.Length;j++) Set(j,0);
            for(int i=0;i<skins.Length;i++)
            {
                if(snarl[i]>=0 && skins[i]) skins[i].SetBlendShapeWeight(snarl[i],0);
                if(scowl[i]>=0 && skins[i]) skins[i].SetBlendShapeWeight(scowl[i],0);
            }
        }
    }
}
