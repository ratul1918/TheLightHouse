using UnityEngine;
using TheLightHouse.Voice;

namespace TheLightHouse
{
    // The receiver has its own channel. Its filters never touch a tape, a
    // mechanism on the parent, or Daniel's next line on the screen bus.
    [DefaultExecutionOrder(250)]
    [RequireComponent(typeof(AudioSource))]
    internal sealed class RadioReceiver : MonoBehaviour
    {
        [SerializeField,Range(0,1)] float clickGain=.145f;
        [SerializeField,Range(.01f,1)] float previewGain=.94f;
        [SerializeField] Vector2 passBandHz=new(245,4200);
        AudioSource output;
        AudioHighPassFilter high;
        AudioLowPassFilter low;
        AudioDistortionFilter colour;
        float strength, reception, elapsed, length;
        bool preview, keyed;
        static RadioReceiver scanning;

        internal static RadioReceiver For(Transform owner,bool positional)
        {
            var receiver=owner.GetComponentInChildren<RadioReceiver>(true);
            if(receiver) return receiver;
            var host=new GameObject("Harbor relay");
            host.transform.SetParent(owner,false);
            receiver=host.AddComponent<RadioReceiver>();
            SpatialAudio.Route(receiver.output,"Radio",positional ? "World" : "Screen");
            receiver.output.minDistance=2.75f;
            return receiver;
        }

        void Awake()
        {
            output=GetComponent<AudioSource>();
            output.playOnAwake=false;
            output.priority=15;
            low=gameObject.AddComponent<AudioLowPassFilter>();
            high=gameObject.AddComponent<AudioHighPassFilter>();
            colour=gameObject.AddComponent<AudioDistortionFilter>();
            var speaker=gameObject.AddComponent<AudioEchoFilter>();
            speaker.delay=16;
            speaker.decayRatio=.08f;
            speaker.wetMix=.045f;
            speaker.dryMix=1;
        }

        internal static void InterruptPreview()
        {
            if(scanning) scanning.StopPreview();
        }

        internal void StopPreview()
        {
            if(!preview) return;
            if(output) output.Stop();
            Off();
        }

        internal void Tune(float clarity) => strength=Mathf.Clamp01(clarity);

        internal AudioSource Key(AudioClip clip,bool tuning)
        {
            if(!clip || tuning && (keyed || SubtitleUI.Instance && SubtitleUI.Instance.Busy)) return null;
            InterruptPreview();
            preview=tuning;
            if(preview) scanning=this;
            else strength=1;
            elapsed=0;
            length=clip.length;
            reception=tuning ? 0 : 1;
            keyed=true;
            output.clip=clip;
            low.cutoffFrequency=Mathf.Lerp(1480,passBandHz.y,reception);
            output.loop=false;
            output.pitch=1;
            Colour();
            Click(1);
            output.Play();
            return output;
        }

        void Click(float pitch) => GameEvents.RaiseAudioCue(new("device.radio",transform.position,clickGain,pitch));

        void Off()
        {
            if(scanning==this) scanning=null;
            if(keyed) Click(.82f);
            keyed=preview=false;
        }

        void OnDisable()
        {
            if(scanning==this) scanning=null;
            keyed=preview=false;
            if(output) output.Stop();
        }

        void Update()
        {
            if(!keyed || Time.timeScale<=0) return;
            if(preview && SubtitleUI.Instance && SubtitleUI.Instance.Busy) { StopPreview(); return; }
            elapsed+=Time.deltaTime;
            if(elapsed>.12f && !output.isPlaying) { Off(); return; }
            reception=Mathf.Lerp(reception,strength,1-Mathf.Exp(-Time.deltaTime*13));
            Colour();
        }

        // Preserve any stronger filtering from walls or the listener mix.
        void LateUpdate()
        {
            if(!keyed) return;
            float upper=Mathf.Lerp(1480,passBandHz.y,reception);
            low.cutoffFrequency=output.spatialBlend>0 ? Mathf.Min(low.cutoffFrequency,upper) : upper;
        }

        void Colour()
        {
            var settings=GameSettingsManager.ActiveAudioOptions;
            float voice=Mathf.Min(settings.voiceVolume,settings.dialogueVolume);
            float dip=Mathf.Max(0,1-Mathf.Abs(elapsed-2.61f)/.095f);
            float quality=Mathf.Clamp01(reception-.18f*dip);
            high.cutoffFrequency=Mathf.Lerp(1100,passBandHz.x,quality);
            colour.distortionLevel=.045f+.14f*(1-quality);
            output.volume=voice*(preview ? previewGain : 1)*Mathf.Lerp(.055f,1,quality)
                *Mathf.Clamp01((length-elapsed)/.045f);
        }
    }
}
