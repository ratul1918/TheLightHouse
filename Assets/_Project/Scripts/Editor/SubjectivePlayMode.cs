using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static partial class SubjectivePlayMode
    {
        const string KeyName = "Harrow.Subjective";
        static T Find<T>() where T : Component => Object.FindAnyObjectByType<T>();
        static readonly BindingFlags Private = BindingFlags.NonPublic|BindingFlags.Instance;
        static Camera Eye => Find<FirstPersonController>().GetComponentInChildren<Camera>();
        static string Mode => Environment.GetEnvironmentVariable("CINEMA_PASS");
        static void Capture(string name) => FinalUiPlaybackCapture.Save(name, camera:Eye);
        static void Check(bool condition,string text)
        {
            if (!condition) throw new InvalidOperationException(text);
            Debug.Log("SUBJECTIVE PASS "+text);
        }

        [InitializeOnLoadMethod]
        static void Register() => EditorApplication.playModeStateChanged += Play;

        public static void Run()
        {
            if (!PlayerSettings.productName.EndsWith(" Subjective QA",StringComparison.Ordinal))
                throw new InvalidOperationException("Use a separate project copy ending in Subjective QA. Tests create a campaign.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(KeyName,true);
            EditorApplication.EnterPlaymode();
        }

        public static void Rebuild()
        {
            if (!PlayerSettings.productName.EndsWith(" Subjective QA",StringComparison.Ordinal))
                throw new InvalidOperationException("Only regenerate a disposable Subjective QA copy.");
            BuildFullGameScenes.Build();
            for (int act=1; act<=5; act++)
            {
                EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Act{act}.unity");
                Check(Find<FirstPersonController>() && Eye && Find<StoryDirector>(), $"Act {act} regenerated camera and story");
                if (act==1 || act==5) Check(Find<Boatman>() && Find<BoatmanPresentation>(), "ferry");
                if (act>=3) Check(Find<CraneForms>(), "Crane forms");
                if (act==4) Check(Find<FamilyPhoto>() && new SerializedObject(Find<FamilyPhoto>()).FindProperty("photoPrint").objectReferenceValue, "photograph and physical print");
                if (act==5) Check(Find<ShorelineEnding>() && Find<BoatEnding>(), "ending");
            }
            Verify();
        }

        public static void Verify()
        {
            var campaign = CampaignPlaythroughVerifier.RunCampaignPlaythrough();
            Check(campaign.OverallSuccess, $"campaign {campaign.TotalBeatsChecked} beats {campaign.TotalTransitionsChecked} transitions");
            var movement = TheLightHouse.EditorTests.MovementAndAIBehaviourTest.RunAllTests();
            Check(movement.Failures.Count==0,"movement and AI "+string.Join(", ",movement.Failures));
            var sound = AudioSystemValidationTest.RunAudioTests();
            Check(sound.AllPassed, "voice database, threat cues and farewell " + string.Join(", ", sound.Errors));
        }

        static async Awaitable Until(Func<bool> condition,string label, float timeout=35)
        {
            double end = Time.realtimeSinceStartupAsDouble+timeout;
            while (!condition() && Time.realtimeSinceStartupAsDouble<end) await Awaitable.NextFrameAsync();
            Check(condition(),label);
        }

        static async Awaitable Load(string scene)
        {
            await SceneManager.LoadSceneAsync(scene);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Check(Find<CinematicView>() && Object.FindObjectsByType<AudioListener>().Length==1,scene+" one listener and camera owner");
        }

        static void InspectActor(Transform subject,string shot)
        {
            var eye = Eye;
            var original = new Pose(eye.transform.position,eye.transform.rotation);
            Vector3 focus = subject.position + Vector3.up*1.22f;
            Vector3 at = focus + subject.forward*2.6f + subject.right*.28f + Vector3.up*.24f;
            eye.transform.SetPositionAndRotation(at,Quaternion.LookRotation(focus-at));
            try { Capture(shot); }
            finally { eye.transform.SetPositionAndRotation(original.position,original.rotation); }
        }

        static async Awaitable Review()
        {
            var save=Find<SaveSystem>();
            save.NewGame();
            if (Mode!="reviewPhoto")
            {
                Time.timeScale = 2;
                await Load("Act2");
                GameEvents.RaiseStorySignal("fuel-low");
                GameEvents.RaiseStorySignal("cellar-hum");
                GameEvents.RaiseStorySignal("footprints");
                await Until(()=>Find<StalkerAI>(),"footprint milestone activates Crane");
                await Awaitable.WaitForSecondsAsync(.65f);
                Check(!Find<CraneForms>().IsBoss,"normal form for Act 2");
                InspectActor(Find<StalkerAI>().transform,"10-presence");
                save.SaveActEntry("Act3");
                await Load("Act3");
                await Until(()=>save.Data.checkpointId=="A3-B02","live generator fails");
                Capture("11-blackout");
                var actor=Find<StalkerAI>();
                Rig(actor);
                var form=Find<CraneForms>();
                var agent=actor.GetComponent<UnityEngine.AI.NavMeshAgent>();
                InspectActor(actor.transform,"12-before-darkness");
                GameEvents.RaiseStoryBeatTriggered(new("A3-B04"));
                await Until(()=>form.IsBoss,"live form change");
                InspectActor(actor.transform,"13-mist");
                await Awaitable.WaitForSecondsAsync(.6f);
                Rig(actor);
                InspectActor(actor.transform,"14-after-darkness");
                Check(agent==actor.GetComponent<UnityEngine.AI.NavMeshAgent>() && actor.GetComponentsInChildren<Animator>().Length==1,"one agent and active animator after reveal");
                await Until(()=>save.Data.checkpointId=="A3-B04","darkness checkpoint");
            }
            save.SaveActEntry("Act4");
            await Load("Act4");
            var photo=Find<FamilyPhoto>();
            if (Mode=="reviewPhoto") Find<CraneForms>().RequestBoss(true,false);
            var father=Find<StalkerAI>();
            var director=Find<StoryDirector>();
            typeof(StoryDirector).GetMethod("RestoreCommitted",Private).Invoke(director,new object[]{
                new System.Collections.Generic.HashSet<string>{"A4-B01","A4-B02","A4-B03","A4-B04"}});
            typeof(FamilyPhoto).GetMethod("Restore",Private).Invoke(photo,new object[]{true,false});
            Time.timeScale=1;
            var rest=photo.transform.position;
            photo.Interact();
            await Awaitable.WaitForSecondsAsync(3.8f);
            Capture("15-family");
            Check(Vector3.Distance(rest,photo.transform.position)>.1f,"physical frame lifted");
            var memory=Find<CraneMemory>();
            await Until(()=>memory.Showing,"memory borrows human visual");
            await Awaitable.WaitForSecondsAsync(2);
            Check(father.GetComponentsInChildren<Animator>().Length==1 && !father.PostRevealMode,"one active animator and no premature protection");
            Capture("16-memory");
            await Until(()=>!memory.Showing,"memory ends");
            await Awaitable.WaitForSecondsAsync(1.25f);
            Capture("17-return");
            await Until(()=>father.PostRevealMode && save.Data.checkpointId=="A4-B05","recognition commits protection");
            Check(Find<CraneForms>().IsBoss && Find<FirstPersonController>().MovementEnabled,"normal gameplay and shared form restored");
            Check(Vector3.Distance(rest,photo.transform.position)<.001f,"frame restored");
            if (Mode=="reviewPhoto") return;
            save.SaveActEntry("Act5");
            await Load("Act5");
            var finale=Find<CraneFinale>();
            var start=finale.transform.position;
            GameEvents.RaiseStorySignal("courtyard-floods");
            GameEvents.RaiseStorySignal("hold-light");
            await Until(()=>Vector3.Distance(start,finale.transform.position)>.35f,"Crane moves in the finale");
            InspectActor(finale.transform,"18-protector");
            await Until(()=>save.Data.flags.Contains("A5-B03"),"intervention commits");
            GameEvents.RaiseDawnThresholdReached(90);
            await Until(()=>save.Data.checkpointId=="A5-B04","first light checkpoint");
            Time.timeScale=4;
            await Awaitable.WaitForSecondsAsync(16);
            Time.timeScale=1;
            var player=Find<FirstPersonController>();
            var capsule=player.GetComponent<CharacterController>();
            capsule.enabled=false;
            player.transform.position=Find<ShorelineEnding>().GetComponent<Collider>().bounds.center;
            capsule.enabled=true;
            Physics.SyncTransforms();
            await Until(()=> (bool)typeof(ShorelineEnding).GetProperty("IsPresenting",Private).GetValue(Find<ShorelineEnding>()),"shoreline trigger");
            await Awaitable.WaitForSecondsAsync(2.45f);
            Capture("19-farewell");
            await Awaitable.WaitForSecondsAsync(3.4f);
            Capture("20-sinking");
            var boat=Find<BoatEnding>();
            await Until(()=>boat.Prompt!=null,"farewell unlocks ferry",55);
            Capture("21-silence");
            boat.Interact();
            await Until(()=>player.transform.parent,"player boards");
            await Awaitable.WaitForSecondsAsync(6.6f);
            Capture("22-departure");
            var book=Find<LogbookReaderUI>();
            await Until(()=>book.IsOpen,"final ledger");
            Capture("23-ledger");
            book.Close();
            await Until(()=>Find<GameStateMachine>().Current==GameState.Ending,"ledger closes into ending");
            await Until(()=>GameObject.Find("Return to Main Menu"),"credits appear");
            Capture("24-credits");
            GameObject.Find("Return to Main Menu").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            await Until(()=>SceneManager.GetActiveScene().name=="MainMenu","credits return to menu");
        }

        static void Rig(Component actor)
        {
            var rig=actor.GetComponentInChildren<Animator>();
            if (!rig && actor.TryGetComponent<BoatmanPresentation>(out var presenter))
                rig=(Animator)typeof(BoatmanPresentation).GetField("animator",Private).GetValue(presenter);
            Check(rig,"production character animator");
            Debug.Log($"SUBJECTIVE RIG {rig.name} human={rig.isHuman} jaw={rig.isHuman && rig.GetBoneTransform(HumanBodyBones.Jaw)!=null}");
            foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
                Debug.Log($"SUBJECTIVE SKIN {skin.name} shapes={skin.sharedMesh.blendShapeCount}");
        }

        static async Awaitable Skip(Keyboard keyboard, FirstPersonController player)
        {
            var eye=Eye;
            var origin=player.transform.position;
            var voyage=Find<FerryVoyage>();
            await Until(()=>voyage.Seconds>3.4f,"reduced motion passage");
            Check((bool)typeof(CinematicView).GetProperty("Reduced",Private).GetValue(Find<CinematicView>()),"reduced motion applied");
            Rig(voyage);
            const int n=105;
            var samples=new double[n];
            double start=Time.realtimeSinceStartupAsDouble, last=start;
            for (int i=0;i<n;i++)
            {
                await Awaitable.NextFrameAsync();
                double now=Time.realtimeSinceStartupAsDouble;
                samples[i]=(now-last)*1000;
                last=now;
            }
            Array.Sort(samples);
            Debug.Log($"SUBJECTIVE TIMING {eye.pixelWidth}x{eye.pixelHeight} {n} frames meanFPS={n/(last-start):F2} median={samples[52]:F2} p95={samples[99]:F2} p99={samples[103]:F2} max={samples[104]:F2} textures={Texture.currentTextureMemory}");
            var save=Find<SaveSystem>();
            await FinalUiCinematicValidation.HoldSkip(keyboard);
            await Until(()=>player.MovementEnabled,"hold skips voyage",5);
            await Until(()=>save.Data.checkpointId=="A1-B02","dock checkpoint",6);
            Check(Vector3.Distance(player.transform.position,origin)<.2f && voyage.Seconds<46,"skip restores original spawn early");
            var outfit=(KeeperProfile)typeof(KeeperProfile).GetProperty("Current",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            Check(outfit.jacket==2 && outfit.boots==3 && outfit.difficulty==2,"customization and difficulty preserved");
            var line=new DialogueLine("Test","Unrecorded fallback test"){duration=.3f};
            GameEvents.RequestDialogue(line);
            Check(SubtitleUI.Instance.IsPending(line),"unrecorded line queued");
            await Until(()=>!SubtitleUI.Instance.IsPending(line),"missing voice completed",12);
            await SceneManager.LoadSceneAsync("MainMenu");
            await Awaitable.NextFrameAsync();
            Find<ActFlowController>().Continue();
            await Until(()=>SceneManager.GetActiveScene().name=="Act1" && Find<FirstPersonController>() && Find<FirstPersonController>().MovementEnabled,"Continue loads dock gameplay");
            await Awaitable.WaitForSecondsAsync(.65f);
            Check(!Find<FerryVoyage>() && !Find<EyelidCurtain>().enabled,"Continue bypasses voyage and lids");
        }

        static async Awaitable Film(FerryVoyage voyage,FirstPersonController player)
        {
            var camera=Eye;
            const int fps=12;
            int frame=0, shot=0;
            float[] times={1.9f,4f,10f,16f,24f,30.2f,41f,44.3f};
            string[] names={"01-open","02-hands","03-conversation","04-warning","05-island","06-answer","07-approach","08-closed"};
            Rig(voyage);
            double deadline=Time.realtimeSinceStartupAsDouble+120;
            while (!player.MovementEnabled && Time.realtimeSinceStartupAsDouble<deadline)
            {
                await Awaitable.NextFrameAsync();
                if (voyage.Seconds*fps < frame) continue;
                FinalUiPlaybackCapture.Save($"cine{frame:D4}",854,480,camera);
                frame++;
                if (shot<times.Length && voyage.Seconds>=times[shot]) Capture(names[shot++]);
            }
            Check(player.MovementEnabled,"voyage complete");
            await Awaitable.WaitForSecondsAsync(.5f);
            Capture("09-dock");
            Debug.Log($"SUBJECTIVE FILM {frame} frames {voyage.Seconds:F2}s");
        }

        static async void Play(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(KeyName,false)) return;
            SessionState.EraseBool(KeyName);
            int exit = 0;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var settings = InputSystem.settings;
            var previous = settings.editorInputBehaviorInPlayMode;
            var focus = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            try
            {
                if(Mode is "sound" or "soundPanel" or "soundEnd" or "voiceRadio" or "voiceTakes" or "opening" or "takesReturn" or "takesPhoto" or "tideNear" or "takesStorm")
                    CinematicTake.PrepareMixer();
                await Awaitable.NextFrameAsync();
                if(Mode is "sound" or "soundPanel" or "soundEnd") { await SoundReview(keyboard); return; }
                if(Mode is "voiceRadio" or "voiceTakes") { await VoiceTakes(); return; }
                if (Mode!=null && Mode.StartsWith("tide")) { await TideReview(); return; }
                if (Mode=="survival") { await Survival(keyboard); return; }
                if (Mode!=null && Mode.StartsWith("body")) { await MovementTakes(keyboard); return; }
                if (Mode!=null && Mode.StartsWith("takes")) { await StoryTakes(); return; }
                if (Mode is "measure" or "finaleTiming") { await Measure(); return; }
                if (Mode != null && Mode.StartsWith("review"))
                {
                    await Review();
                    Debug.Log("SUBJECTIVE REVIEW PASSED");
                    return;
                }
                var flow = Find<ActFlowController>();
                bool skip=Mode!=null && Mode.StartsWith("skip");
                if (skip)
                {
                    typeof(KeeperProfile).GetMethod("Enter",BindingFlags.Static|BindingFlags.NonPublic)
                        .Invoke(null,new object[]{null,new KeeperProfile{jacket=2,boots=3,difficulty=2}});
                    GameSettingsManager.Instance.CurrentOptions.motionSicknessReduction=true;
                }
                GameEvents.ObjectiveChanged += objective=>Debug.Log("SUBJECTIVE OBJECTIVE "+objective);
                flow.StartNew();
                await Until(()=>Find<FerryVoyage>(),"New Game starts the ferry");
                var voyage = Find<FerryVoyage>();
                var player = Find<FirstPersonController>();
                var origin = player.transform.position;
                if (Mode is "probe" or "opening")
                {
                    var camera = Eye;
                    await Until(()=>voyage.Seconds>0,"voyage clock started");
                    Rig(voyage);
                    var presenter=Find<BoatmanPresentation>();
                    var aperture=typeof(BoatmanPresentation).GetProperty("Aperture",Private);
                    float maximum=0;
                    using var take = new CinematicTake(Mode,camera);
                    for (int i=0; i<(Mode=="probe" ? 12 : Environment.GetEnvironmentVariable("ACTOR_LENS")=="1" ? 20 : 51)*CinematicTake.Fps; i++)
                    {
                        await take.Next();
                        float gate=(float)aperture.GetValue(presenter);
                        if (gate>maximum) maximum=gate;
                        if (i%6==0) Debug.Log($"SPEECH {i} {gate:F4}");
                        if (i==10*CinematicTake.Fps || i==16*CinematicTake.Fps)
                        {
                            var fov = camera.fieldOfView;
                            camera.fieldOfView=20;
                            Capture(i<300 ? "boat-face" : "boat-warning");
                            camera.fieldOfView=fov;
                        }
                    }
                    Check(maximum>.075f,$"voice moves Boatman mouth peak {maximum:F3}");
                    return;
                }
                if (skip) { await Skip(keyboard,player); return; }
                if (Mode=="film") { await Film(voyage,player); return; }
                Time.timeScale = 3;
                await Until(()=>voyage.Seconds>1.65f,"lids part");
                Capture("01-open");
                await Until(()=>voyage.Seconds>4,"hands");
                Capture("02-hands");
                var pause=Find<PauseMenu>();
                pause.Pause();
                float elapsed=voyage.Seconds;
                for(int j=0;j<8;j++) await Awaitable.NextFrameAsync();
                Check(voyage.Seconds==elapsed,"pause freezes the voyage");
                pause.Resume();
                Time.timeScale=2;
                await Until(()=>voyage.Seconds>9,"first line");
                Capture("03-conversation");
                await Until(()=>voyage.Seconds>15.5f,"warning");
                Capture("04-warning");
                await Until(()=>voyage.Seconds>24,"island reveal");
                Capture("05-island");
                await Until(()=>voyage.Seconds>30.2f,"Daniel answers");
                Capture("06-answer");
                await Until(()=>voyage.Seconds>42,"dock approach");
                Capture("07-approach");
                await Until(()=>voyage.Seconds>44.3f,"dock transfer");
                Capture("08-closed");
                await Until(()=>player.MovementEnabled,"controls returned");
                Check(Vector3.Distance(player.transform.position,origin)<.15f,"original spawn");
                Capture("09-dock");
                Debug.Log("SUBJECTIVE FIXTURE PASSED");
            }
            catch(Exception ex) { Debug.LogException(ex); exit=1; }
            finally
            {
                settings.editorInputBehaviorInPlayMode=previous;
                settings.backgroundBehavior=focus;
                InputSystem.RemoveDevice(keyboard);
                Time.timeScale=1;
                EditorApplication.Exit(exit);
            }
        }
    }
}
