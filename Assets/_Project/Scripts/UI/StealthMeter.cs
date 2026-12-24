using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class StealthMeter : MaskableGraphic
    {
        [SerializeField, Min(1)] float normalRadius = 4f;
        [SerializeField, Min(1)] float loudRadius = 9f;
        [SerializeField, Min(1)] float dangerRadius = 16f;
        [SerializeField, Min(.1f)] float peakSeconds = .52f;
        [SerializeField, Min(.1f)] float decaySeconds = 1.05f;
        [SerializeField, Min(.1f)] float messageSeconds = 1.65f;
        [SerializeField, Min(1)] float warningInterval = 8f;

        static readonly Color32[] Colors =
        {
            new(150,211,166,255), new(249,243,224,255),
            new(255,190,83,255), new(255,103,96,255)
        };
        static readonly string[] Levels = { "QUIET", "AUDIBLE", "LOUD", "DANGEROUS" };
        const int Segments = 16;
        TMP_Text status, advice;
        float peak, holdUntil, displayed, messageUntil, nextDanger, nextDetection;
        bool detected;
        string threat;
        float threatUntil;
        StalkerAI.StalkerState prior;
        void Threat(StalkerAI.StalkerState state)
        {
            threat=state switch
            {
                StalkerAI.StalkerState.Hunt=>"Break sight  ·  RMB push close",
                StalkerAI.StalkerState.Investigate=>"Investigating",
                StalkerAI.StalkerState.Search or StalkerAI.StalkerState.CheckHidingSpot=>"Searching",
                StalkerAI.StalkerState.Patrol when prior==StalkerAI.StalkerState.Search=>"Lost contact",
                _=>null
            };
            prior=state;
            threatUntil=Time.time+messageSeconds;
        }
        int band;
        float emphasis;

        internal void Bind(TMP_Text font)
        {
            raycastTarget = false;
            var title = KeeperBanner.Caption(transform,font,"NOISE",new(.137f,.43f),new(.36f,.96f));
            title.fontSizeMax = 24;
            title.color = KeeperBanner.Ivory;
            status = KeeperBanner.Caption(transform,font,Levels[0],new(.36f,.43f),new(.95f,.96f));
            status.alignment = TextAlignmentOptions.MidlineRight;
            status.fontSizeMax = 22;
            status.characterSpacing = 1;
            status.textWrappingMode = TextWrappingModes.NoWrap;
            status.color = Colors[0];
            advice=KeeperBanner.Caption(transform,font,"",new(0,1.03f),new(1,1.49f));
            advice.fontSizeMax=19;
            advice.color=KeeperBanner.Ivory;
            advice.raycastTarget=false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            GameEvents.StalkerStateChanged+=Threat;
            GameEvents.NoiseHeard += Pulse;
            GameEvents.NoiseRegistered += Registered;
        }

        protected override void OnDisable()
        {
            GameEvents.StalkerStateChanged-=Threat;threat=null;
            GameEvents.NoiseHeard -= Pulse;
            GameEvents.NoiseRegistered -= Registered;
            peak = displayed = holdUntil = messageUntil = emphasis = 0;
            detected = false;
            band = 0;
            if (status)
            {
                status.text = Levels[0];
                status.color = Colors[0];
            }
            base.OnDisable();
        }

        void Pulse(NoiseEmittedEvent sound)
        {
            if (!sound.PlayerAction || sound.Loudness <= 0) return;
            float now = Time.time;
            // Paired door leaves and quieter simultaneous footsteps must not erase a peak.
            if (now >= holdUntil || sound.Loudness >= peak)
            {
                peak = sound.Loudness;
                holdUntil = now + peakSeconds;
            }
            if (sound.Loudness < dangerRadius || now < messageUntil || now < nextDanger) return;
            detected = false;
            messageUntil = now + messageSeconds;
            nextDanger = now + warningInterval;
        }

        void Registered(NoiseEmittedEvent sound)
        {
            if (!sound.PlayerAction || Time.time < nextDetection) return;
            detected = true;
            messageUntil = Time.time + messageSeconds;
            nextDetection = nextDanger = Time.time + warningInterval;
        }

        void Update()
        {
            float now = Time.time;
            if (!status || Time.deltaTime <= 0) return;
            float target = peak * Mathf.Clamp01(1 - (now - holdUntil) / decaySeconds);
            float level = Mathf.Lerp(displayed, target, 1 - Mathf.Exp(-Time.deltaTime * (target > displayed ? 25 : 12)));
            if (Mathf.Abs(level-target) < .01f) level = target;
            bool warning = now < messageUntil;
            int nextBand = level >= dangerRadius - .01f ? 3 : level >= loudRadius - .01f ? 2 : level >= normalRadius - .01f ? 1 : 0;
            float accent = warning && detected && gameObject.scene.name == "Act2" ? 1f : warning ? Mathf.Clamp01(1 - (now + messageSeconds - messageUntil) * 2) : 0;
            if (level != displayed || accent != emphasis || band != nextBand)
            {
                displayed = level;
                band = nextBand;
                emphasis = accent;
                SetVerticesDirty();
            }
            string caption = warning ? detected ? "Noise detected" : "Too loud — slow down" : now<threatUntil && threat!=null ? threat : Levels[band];
            if(advice && advice.text!=(caption==Levels[band]?"":caption)) advice.text=caption==Levels[band]?"":caption;
            caption=Levels[band];
            if (status.text != caption)
            {
                status.text = caption;
                status.color = Colors[band];
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;

            Color32 ink = new(104,129,133,225);
            Color32 tint = Color.Lerp(Colors[band],Color.white,emphasis*.4f);
            float fill = Mathf.Clamp01(displayed/dangerRadius)*Segments;
            float stride = r.width*.90f/Segments;
            for (int i=0; i<Segments; i++)
            {
                float x = r.xMin + r.width*.05f + i*stride;
                float y = r.yMin + r.height*.17f;
                float h = r.height*(.21f + emphasis*.055f);
                float w = stride*.84f;
                float fraction = Mathf.Clamp01(fill-i);
                if (fraction < 1) Quad(mesh,x,y,w,h,ink);
                if (fraction > 0) Quad(mesh,x,y,w*fraction,h,tint);
            }
            for (int i=0; i<5; i++)
            {
                float h = r.height*(i==2 ? .31f : i==1 || i==3 ? .19f : .09f);
                Quad(mesh,r.xMin+r.width*(.05f+i*.016f),r.yMin+r.height*.69f-h*.5f,r.width*.009f,h,tint);
            }
        }

        static void Quad(VertexHelper mesh, float x, float y, float width, float height, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x,y),tint,Vector2.zero);
            mesh.AddVert(new Vector3(x,y+height),tint,Vector2.zero);
            mesh.AddVert(new Vector3(x+width,y+height),tint,Vector2.zero);
            mesh.AddVert(new Vector3(x+width,y),tint,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);
            mesh.AddTriangle(start,start+2,start+3);
        }
    }
}
