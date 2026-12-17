using System;
using System.IO;
using Unity.Collections;
using UnityEngine;
using TheLightHouse.Voice;

namespace TheLightHouse.Editor
{
    // Editor-only, clock the picture and Unity mixer from the same simulation frames.
    internal sealed class CinematicTake : IDisposable
    {
        internal const int Fps = 24;
        readonly string name;
        readonly Camera eye;
        readonly BinaryWriter output;
        readonly int rate, previous;
        int frame, samples;
        float peak;
        readonly bool audioOnly = Environment.GetEnvironmentVariable("CINEMA_PASS") is "sound" or "soundPanel" or "soundEnd";
        readonly bool portraits = Environment.GetEnvironmentVariable("ACTOR_LENS") == "1";
        readonly bool detail = Environment.GetEnvironmentVariable("ACTOR_DETAIL") == "1";
        bool startedTrace;
        public int Frame => frame;
        const string Folder = "evidence/final-ui-cinematic";

        internal static void PrepareMixer()
        {
            var config=AudioSettings.GetConfiguration();
            if(config.sampleRate is 44100 or 48000 && config.speakerMode==AudioSpeakerMode.Stereo) return;
            config.sampleRate=48000;
            config.speakerMode=AudioSpeakerMode.Stereo;
            config.dspBufferSize=512;
            if(!AudioSettings.Reset(config)) throw new InvalidOperationException("Cannot open a full-bandwidth stereo capture device");
        }

        public CinematicTake(string title, Camera camera)
        {
            name = title;
            eye = camera;
            rate = AudioSettings.outputSampleRate;
            if (rate is not (44100 or 48000) || AudioSettings.speakerMode != AudioSpeakerMode.Stereo)
                throw new InvalidOperationException("The preview recorder requires stereo at 44.1 or 48 kHz.");
            Directory.CreateDirectory(Path.Combine(Folder,name));
            output = new BinaryWriter(File.Create(Path.Combine(Folder,name,"mix.f32")));
            previous = Time.captureFramerate;
            if (!AudioRenderer.Start()) { output.Dispose(); throw new InvalidOperationException("Mixer already recording"); }
            Time.captureFramerate = Fps;
            GameEvents.VoiceLineStarted += StartVoice;
            GameEvents.VoiceLineEnded += EndVoice;
            Debug.Log($"TAKE begin {name} fps={Fps} rate={rate}");
        }

        void StartVoice(VoiceLine line) => Debug.Log($"TAKE {name} start {line.name} frame={frame}");
        void EndVoice(VoiceLine line) => Debug.Log($"TAKE {name} end {line.name} frame={frame}");

        public async Awaitable Next()
        {
            await Awaitable.NextFrameAsync();
            int n = AudioRenderer.GetSampleCountForCaptureFrame();
            using (var audio = new NativeArray<float>(n*2,Allocator.Temp))
            {
                if (!AudioRenderer.Render(audio)) throw new InvalidOperationException("Unity mixer capture failed");
                for (int i=0;i<audio.Length;i++) peak = Mathf.Max(peak,Mathf.Abs(audio[i]));
                output.Write(audio.Reinterpret<byte>(sizeof(float)).ToArray());
                samples+=n;
            }
            bool acting=name=="opening" && frame>=174 && (portraits || frame<480) ||
                name=="shore" && frame<258 || name=="memory" && frame>167 && frame<307;
            if (!audioOnly && acting && (portraits || detail))
                Portrait();
            else if (!audioOnly) FinalUiPlaybackCapture.Save($"{name}/{frame:D5}",camera:eye);
            frame++;
            if(AudioSettings.outputSampleRate!=rate || AudioSettings.speakerMode!=AudioSpeakerMode.Stereo ||
                Math.Abs(samples/(double)rate-frame/(double)Fps) > 1d/Fps)
                throw new InvalidOperationException($"Invalid capture clock in {name} at frame {frame}. Check the mixer rate and buffer size.");
        }

        void Portrait()
        {
            Component owner = name=="opening" ? (Component)UnityEngine.Object.FindAnyObjectByType<BoatmanPresentation>() :
                UnityEngine.Object.FindAnyObjectByType<CraneAnimation>();
            var animator = owner ? owner.GetComponentInChildren<Animator>() : null;
            var head = owner is BoatmanPresentation presenter
                ? (Transform)typeof(BoatmanPresentation).GetProperty("Face", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(presenter)
                : animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            var rotation = eye.transform.rotation;
            var fov = eye.fieldOfView;
            var hands = eye.transform.Find("First Person Overlay")?.GetComponent<Camera>();
            bool overlay = hands && hands.enabled;
            try
            {
                if (head)
                {
                    if (detail) RecordFace(head.GetComponentInParent<Animator>());
                    if(!portraits)
                    {
                        FinalUiPlaybackCapture.Save($"{name}/{frame:D5}",camera:eye);
                        return;
                    }
                    var focus = head.position + Vector3.up * .075f;
                    eye.transform.LookAt(focus);
                    eye.fieldOfView = Mathf.Clamp(2*Mathf.Rad2Deg*Mathf.Atan2(detail ? .148f : .215f,Vector3.Distance(eye.transform.position,focus)),3,38);
                    if (overlay) hands.enabled=false;
                }
                FinalUiPlaybackCapture.Save($"{name}/{frame:D5}",camera:eye);
            }
            finally
            {
                if (overlay) hands.enabled=true;
                eye.transform.rotation=rotation;
                eye.fieldOfView=fov;
            }
        }

        void RecordFace(Animator animator)
        {
            if(!animator) throw new InvalidDataException("Missing actor animator");
            string file=Path.Combine(Folder,name,"face.csv");
            foreach(var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh=skin.sharedMesh;
                if(!mesh || mesh.GetBlendShapeIndex("Interior")<0) continue;
                if(!startedTrace) File.WriteAllText(file,"frame,skin,"+string.Join(",",FacialChannels.Names)+"\n");
                startedTrace=true;
                var row=new System.Text.StringBuilder().Append(frame).Append(',').Append(mesh.name);
                foreach(string channel in FacialChannels.Names)
                {
                    int index=mesh.GetBlendShapeIndex(channel);
                    if(index<0) throw new InvalidDataException(mesh.name+" lacks "+channel);
                    row.Append(',').Append(skin.GetBlendShapeWeight(index).ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
                }
                File.AppendAllText(file,row.AppendLine().ToString());
            }
        }

        public void Dispose()
        {
            GameEvents.VoiceLineStarted -= StartVoice;
            GameEvents.VoiceLineEnded -= EndVoice;
            Time.captureFramerate = previous;
            AudioRenderer.Stop();
            output.Dispose();
            Debug.Log($"TAKE finish {name} frames={frame} samples={samples} peak={peak:F5} rate={rate} drift={samples/(double)rate-frame/(double)Fps:F4}s");
        }
    }
}
