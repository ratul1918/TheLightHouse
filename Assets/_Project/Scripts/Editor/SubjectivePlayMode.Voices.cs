using UnityEngine;
using TheLightHouse.Voice;
using System;

namespace TheLightHouse.Editor
{
    public static partial class SubjectivePlayMode
    {
        // Exercise the receiver at its authored position. The ordinary keyboard test
        // remains separate so this repeatable sweep does not replace input coverage.
        static async Awaitable VoiceTakes()
        {
            var save=Find<SaveSystem>();
            save.NewGame();
            save.SaveActEntry("Act4");
            await Load("Act4");
            var receiver=Find<RadioSignalTracker>();
            await Awaitable.WaitForSecondsAsync(.85f);
            Find<FirstPersonController>().enabled=false;
            MiniGameValidation.Aim(receiver);
            Debug.Log($"RECEIVER at {receiver.transform.position} eye {Eye.transform.position}");
            await Awaitable.WaitForSecondsAsync(.45f);
            var tune=typeof(RadioSignalTracker).GetMethod("Tune",Private);
            float target=(float)typeof(RadioSignalTracker).GetField("targetFrequency",Private).GetValue(receiver);
            float start=receiver.Frequency;
            int recognized=0;
            void Signal(string s) { if(s=="signal-tuned") recognized++; }
            GameEvents.StorySignal+=Signal;
            try
            {
                using var radio=new CinematicTake("tuning",Eye);
                for(int i=0;i<234;i++)
                {
                    if(i==8) { receiver.Interact(); receiver.StopInteract(); }
                    if(i>=26 && i<=98)
                    {
                        float next=Mathf.Lerp(start,target,Mathf.SmoothStep(0,1,(i-26)/72f));
                        tune.Invoke(receiver,new object[]{0f,next-receiver.Frequency});
                    }
                    if(i==206) { receiver.Interact(); receiver.StopInteract(); }
                    await radio.Next();
                    if(i%12==0) Debug.Log($"RECEIVER frame={i} active={receiver.IsTuning} dial={receiver.Frequency:F3}");
                }
                Check(recognized==1 && !receiver.IsTuning,"one signal and released tuning");
            }
            finally { GameEvents.StorySignal-=Signal; }
            if(Mode=="voiceRadio") return;
            save.SaveActEntry("Act3");
            await Load("Act3");
            await Until(()=>save.Data.checkpointId=="A3-B02","generator failure");
            await Until(()=>!SubtitleUI.Instance || !SubtitleUI.Instance.Busy,"queue idle");
            var line=VoiceDatabase.LoadRuntime().GetLine("A3_DAN_GEN_RESTART_GUIDANCE");
            using var fear=new CinematicTake("fear",Eye);
            for(int i=0;i<264;i++)
            {
                if(i==10) GameEvents.RequestDialogue(new DialogueLine("Daniel",line.Text){clip=line.Clip});
                if(i==192) GameEvents.RaiseStaminaChanged(new(4,100,true));
                if(i==216)
                {
                    foreach(var source in UnityEngine.Object.FindObjectsByType<AudioSource>())
                        if(source.isPlaying && source.clip) Debug.Log($"PRESSURE {source.clip.name} gain={source.volume:F3}");
                }
                await fear.Next();
            }
        }
    }
}
