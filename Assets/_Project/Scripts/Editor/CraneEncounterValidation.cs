using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class CraneEncounterValidation
    {
        const string Session = "TheLightHouse.CraneEncounterValidation";
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        [InitializeOnLoadMethod]
        static void Subscribe() => EditorApplication.playModeStateChanged += OnPlay;

        public static void Run()
        {
            if (!PlayerSettings.productName.EndsWith(" Crane QA", StringComparison.Ordinal))
                throw new InvalidOperationException("Run in a project copy with a separate product name ending in Crane QA.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Session, true);
            EditorApplication.EnterPlaymode();
        }

        static async void OnPlay(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Session, false)) return;
            SessionState.EraseBool(Session);
            int exit = 0;
            try
            {
                await Awaitable.NextFrameAsync();
                Time.timeScale = 3f;
                Object.FindAnyObjectByType<SaveSystem>().NewGame();
                await Load("Act1");
                Check(!Object.FindAnyObjectByType<CraneForms>(), "Act 1 has no active Crane");
                await Load("Act2");
                Check(!Object.FindAnyObjectByType<CraneForms>(FindObjectsInactive.Include).IsBoss,
                    "Act 2 uses normal Crane");
                Check(!Object.FindObjectsByType<Pickup>().Any(p=>p.IsFireAxe), "retired axe unavailable");
                Object.FindAnyObjectByType<SaveSystem>().SaveActEntry("Act3");
                await Load("Act3");
                await VerifyUnarmed("normal");
                await Until(() => Object.FindAnyObjectByType<SaveSystem>().Data.checkpointId == "A3-B02",
                    "the failed generator commits the normal-form checkpoint");
                await ContinueCheckpoint("Act3");
                Check(!Object.FindAnyObjectByType<CraneForms>().IsBoss,
                    "Continue from the generator failure restores normal Crane");
                await VerifyStorm();
                await ContinueCheckpoint("Act3");
                var stormForm = Object.FindAnyObjectByType<CraneForms>();
                Check(stormForm.IsBoss && ((ParticleSystem)Read(stormForm, "mist")).particleCount == 0 &&
                    Object.FindAnyObjectByType<Generator>().Prompt == "Try generator restart",
                    "Continue restores supernatural Crane and the failed generator without mist");
                await VerifyUnarmed("supernatural");
                Object.FindAnyObjectByType<SaveSystem>().SaveActEntry("Act4");
                await Load("Act4");
                await VerifyProtection();
                await ContinueCheckpoint("Act4");
                var protector = Object.FindAnyObjectByType<StalkerAI>();
                Check(protector.PostRevealMode && protector.GetComponent<CraneForms>().IsBoss,
                    "Continue restores the photograph's protection and the supernatural form");
                Object.FindAnyObjectByType<SaveSystem>().SaveActEntry("Act5");
                await Load("Act5");
                await VerifyFarewell();
                await ContinueCheckpoint("Act5");
                Check(Object.FindAnyObjectByType<CraneForms>().IsBoss &&
                    Object.FindAnyObjectByType<GameStateMachine>().Current == GameState.Dawn,
                    "Continue after dawn restores the supernatural farewell");
                // A5-B04 is the start of the retreat. Only the boarding checkpoint
                // can restore directly to an empty shore.
                var figures=(DrownedFigure[])Read(Object.FindAnyObjectByType<DrownedManager>(), "figures");
                Check(figures.Length==14 && figures.All(figure=>figure && figure.gameObject.activeSelf &&
                    (bool)Read(figure,"returning")), "Continue restores fourteen active retreat tracks");
                var paths=figures.Select(figure=>(TidalPassage)Read(figure,"passage")).ToArray();
                var starts=figures.Select(figure=>figure.transform.position).ToArray();
                await Until(()=>figures.All(figure=>figure && !figure.gameObject.activeSelf),
                    "restored Drowned finish the retreat", 95f);
                Check(Enumerable.Range(0,14).All(i=>paths[i]!=null && paths[i].Concealed &&
                    Vector3.Distance(figures[i].transform.position,starts[i])>1f),
                    "all restored tracks move and finish below the sea");
                await VerifyBoardingResume();
                GameEvents.RaiseStorySignal("next-keeper");
                await Until(() => Object.FindAnyObjectByType<SaveSystem>().Data.checkpointId == "A5-B06",
                    "the completed ending commits its final checkpoint");
                await ContinueCheckpoint("Act5");
                var retired = Object.FindAnyObjectByType<CraneFinale>(FindObjectsInactive.Include);
                Check(retired && !retired.gameObject.activeSelf,
                    "Continue from the completed ending keeps Crane retired");
                Debug.Log("CRANE ENCOUNTER FIXTURE PASSED");
            }
            catch (Exception ex) { Debug.LogException(ex); exit = 1; }
            finally
            {
                Time.timeScale = 1f;
                if (Application.isBatchMode) EditorApplication.Exit(exit);
                else EditorApplication.ExitPlaymode();
            }
        }

        static async Awaitable VerifyUnarmed(string form)
        {
            await Awaitable.NextFrameAsync();
            var player=Object.FindAnyObjectByType<FirstPersonController>();
            Check(!player.GetComponent<Inventory>().Contains(CampaignAxeEquipment.ItemId) &&
                player.GetComponent<AxeCombat>() is not {isActiveAndEnabled:true}, "unarmed against "+form+" Crane");
        }
        static async Awaitable VerifyStorm()
        {
            var actor = Object.FindAnyObjectByType<StalkerAI>();
            var form = actor.GetComponent<CraneForms>();
            var agent = actor.GetComponent<NavMeshAgent>();
            var generator = Object.FindAnyObjectByType<Generator>();
            var options = Object.FindAnyObjectByType<AccessibilityOptions>();
            var skin = (SkinnedMeshRenderer[])Read(form, "bossSkins");
            var mist = (ParticleSystem)Read(form, "mist");
            var profile = Object.Instantiate((CraneFormSettings)Read(form, "settings"));
            Write(form, "settings", profile);
            await Until(() => generator.Prompt == "Try generator restart", "Act 3 generator fails through its own authority");
            Check(!form.IsBoss && Object.FindObjectsByType<StalkerAI>().Length == 1 &&
                actor.GetComponentsInChildren<NavMeshAgent>(true).Single() == agent, "one AI and one agent start in normal form");
            var save = Object.FindAnyObjectByType<SaveSystem>();
            await Until(() => save.Data.checkpointId == "A3-B02", "generator failure commits the pre-reveal checkpoint");
            Check((bool)Read(profile, "campaignRevealEnabled"), "the shared production asset enables A3-B04");
            Write(profile, "campaignRevealEnabled", false);
            typeof(CraneForms).GetMethod("Beat", Hidden).Invoke(form, new object[] { new StoryBeatTriggeredEvent("A3-B04") });
            await Awaitable.WaitForSecondsAsync(.5f);
            Check(!form.IsBoss && mist.particleCount == 0, "disabled configuration suppresses the darkness cue");

            int hums = 0;
            void Heard(AudioCueEvent cue) { if (cue.Id == "crane.hum") hums++; }
            GameEvents.AudioCueRequested += Heard;
            try
            {
                Write(profile, "campaignRevealEnabled", true);
                options.SetReduced(true);
                GameEvents.RaiseStoryBeatTriggered(new("A3-B04"));
                GameEvents.RaiseStoryBeatTriggered(new("A3-B04"));
                Check(!form.IsBoss && hums == 1, "authorized darkness cues one positional hum before the swap");
                await Until(() => form.IsBoss, "authorized darkness swaps the production visual");
                Check(skin.Any(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy) && !((bool)Read(form, "flaring")), "reduced flashing suppresses the eye flare");
                await Until(() => save.Data.checkpointId == "A3-B04",
                    "darkness commits the post-reveal checkpoint");
                typeof(CraneForms).GetMethod("RestoreForm", Hidden).Invoke(form, null);
                Check(form.IsBoss && mist.particleCount == 0 && hums == 1, "darkness checkpoint restores silently");
                Check(actor.GetComponentsInChildren<Animator>().Length == 1 &&
                    actor.GetComponent<NavMeshAgent>() == agent, "only one animator is active and the agent is retained");
                await Until(() => Equals(Read(actor, "breathCue"), "crane.boss.breath"), "alternate form selects the routed supernatural breath");
                var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                Check(NavMesh.SamplePosition(new Vector3(0f, .25f, -12f), out var courtyard, 1.5f, filter) &&
                    agent.Warp(courtyard.position), "preview camera comparison uses the courtyard floor");
                agent.ResetPath();
                actor.transform.rotation = Quaternion.LookRotation(Vector3.back);
                actor.TakeHit(1f, actor.transform.position, Vector3.zero, true);
                int heavyHit = Animator.StringToHash("Base Layer.Heavy Hit");
                var bossAnimator = actor.GetComponentInChildren<Animator>();
                await Until(() =>
                {
                    var state = bossAnimator.GetCurrentAnimatorStateInfo(0);
                    return state.fullPathHash == heavyHit && state.normalizedTime >= .25f;
                }, "the supernatural rig plays the accepted heavy stagger");
                Capture(actor.transform, "09-act3-heavy-stagger", true);
                float retreatUntil = (float)Read(actor, "retreatUntil");
                actor.TakeHit(1f, actor.transform.position, Vector3.zero, true);
                Check(form.RequestBoss(false, false) && actor.CurrentState == StalkerAI.StalkerState.Retreat &&
                    (float)Read(actor, "retreatUntil") == retreatUntil,
                    "a repeated hit and an appearance swap preserve the existing stagger deadline");
                Check(!form.IsBoss && mist.particleCount == 0 && hums == 1 && !skin.Any(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy),
                    "restoration clears reveal FX without replaying sound");
                await Until(() => actor.CurrentState != StalkerAI.StalkerState.Retreat, "normal recovery timer owns stagger release");
                await Until(() => Equals(Read(actor, "breathCue"), "crane.breath"), "normal form restores the routed human breath");
                actor.TakeHit(1f, actor.transform.position, Vector3.zero, false);
                Check(actor.CurrentState == StalkerAI.StalkerState.Retreat, "normal Crane accepts the existing light stagger");
                await Until(() => actor.CurrentState != StalkerAI.StalkerState.Retreat && actor.gameObject.activeSelf,
                    "normal Crane returns to live behavior after the light stagger");
                Check(agent.Warp(courtyard.position), "both visual captures share the courtyard comparison floor");
                agent.ResetPath();
                actor.transform.rotation = Quaternion.LookRotation(Vector3.back);
                Capture(actor.transform, "01-act3-normal", true);
                options.SetReduced(false);
                Check(form.RequestBoss(true), "full presentation preview starts");
                await Until(() => form.IsBoss, "preview shows supernatural form in gameplay");
                var settings = GameSettingsManager.Instance;
                if (!settings || !settings.CurrentOptions.reducedFlashing)
                    Check((bool)Read(form, "flaring"), "ordinary preview allows the brief eye flare");
                Capture(actor.transform, "02-act3-supernatural", true);
                Capture(actor.transform, "03-act3-blackout", false);
                var player = Object.FindAnyObjectByType<FirstPersonController>();
                player.enabled = false;
                var capsule = player.GetComponent<CharacterController>();
                capsule.enabled = false;
                player.transform.position = new Vector3(-3.2f, .24f, -33.5f);
                Physics.SyncTransforms();
                await VerifyBalcony(actor, agent);
                Write(profile, "campaignRevealEnabled", false);
                typeof(CraneForms).GetMethod("RestoreForm", Hidden).Invoke(form, null);
                Check(!form.IsBoss && hums == 1, "disabled profile restores normal even with a stored darkness beat");
            }
            finally
            {
                GameEvents.AudioCueRequested -= Heard;
                Object.Destroy(profile);
            }
        }

        static async Awaitable VerifyBalcony(StalkerAI actor, NavMeshAgent agent)
        {
            var door = Object.FindObjectsByType<Door>().Single(item => item.name == "Lantern Balcony Door");
            var leaf = door.GetComponentsInChildren<BoxCollider>().First(collider => collider.enabled && !collider.isTrigger);
            Vector3 center = leaf.bounds.center;
            float floor = LighthouseLayoutSettings.LanternDeckHeight;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            var path = new NavMeshPath();
            foreach (float side in new[] { 1f, -1f })
            {
                Vector3 source = new(center.x, floor, center.z + .85f * side);
                Vector3 aim = new(center.x, floor, center.z - 1.7f * side);
                if (!NavMesh.SamplePosition(source, out var from, .55f, filter) ||
                    !NavMesh.SamplePosition(aim, out var to, .55f, filter) ||
                    !NavMesh.CalculatePath(from.position, to.position, filter, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                Check(!door.IsLocked && !door.IsOpen && agent.Warp(from.position), "live door probe starts at the closed, unlocked balcony");
                GameEvents.RaiseNoiseHeard(new(to.position, 12f, null));
                try
                {
                    await Until(() => door.IsOpen && actor.transform.position.z * side < center.z * side - .2f,
                        "supernatural Crane opens the balcony door and walks through");
                }
                catch (InvalidOperationException)
                {
                    Debug.Log($"CRANE BALCONY actor={actor.transform.position:F2}; from={from.position:F2}; " +
                              $"to={to.position:F2}; door={center:F2}; opened={door.IsOpen}; " +
                              $"obstruction={door.Obstruction}; state={actor.StateName}; hasPath={agent.hasPath}");
                    throw;
                }
                return;
            }
            throw new InvalidOperationException("No opposite-side balcony path found for the live door probe.");
        }

        static async Awaitable VerifyProtection()
        {
            var actor = Object.FindAnyObjectByType<StalkerAI>();
            var form = actor.GetComponent<CraneForms>();
            var health = Object.FindAnyObjectByType<PlayerHealthState>();
            Check(form.IsBoss, "Act 4 loads the committed supernatural visual on the same actor");
            Write(actor, "currentState", StalkerAI.StalkerState.Hunt);
            GameEvents.RaiseStoryBeatTriggered(new("A4-B05"));
            Check(actor.CurrentState != StalkerAI.StalkerState.Hunt, "the photograph ends an active hostile pursuit");
            typeof(StalkerAI).GetMethod("ReachPlayer", Hidden).Invoke(actor, null);
            await Awaitable.NextFrameAsync();
            Check(form.IsBoss && actor.PostRevealMode && !health.IsCaught, "photo protection prevents a hostile catch in supernatural form");
            await Until(() => Object.FindAnyObjectByType<SaveSystem>().Data.checkpointId == "A4-B05",
                "the photograph commits its protective checkpoint");
        }

        static async Awaitable VerifyFarewell()
        {
            var finale = Object.FindAnyObjectByType<CraneFinale>();
            var form = finale.GetComponent<CraneForms>();
            var agent = finale.GetComponent<NavMeshAgent>();
            var manager = Object.FindAnyObjectByType<DrownedManager>();
            var figures = (DrownedFigure[])Read(manager, "figures");
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            Check(figures.Length == 14 && form.IsBoss,
                "the finale restores the supernatural protector with all fourteen Drowned");
            int lures = 0;
            bool knelt = false;
            void Lure(DrownedLureEvent _) => lures++;
            void Animation(Transform owner, CraneAnimationCue cue)
            {
                if (owner == finale.transform && cue == CraneAnimationCue.Farewell) knelt = true;
            }

            GameEvents.DrownedLureRequested += Lure;
            GameEvents.CraneAnimationRequested += Animation;
            try
            {
                var start = finale.transform.position;
                GameEvents.RaiseStorySignal("courtyard-floods");
                GameEvents.RaiseStorySignal("hold-light");
                await Until(() => lures > 0 && Vector3.Distance(finale.transform.position, start) > .35f,
                    "protective intervention moves the same agent and publishes a Drowned lure");
                Capture(finale.transform, "04-act5-protective-lure", true);
                GameEvents.RaiseStorySignal("crane-remembers");
                GameEvents.RaiseStorySignal("first-light");
                await Until(() => !agent.enabled, "dawn releases the finale agent to the ending");
                var shore = Object.FindAnyObjectByType<ShorelineEnding>();
                var controller = player.GetComponent<CharacterController>();
                controller.enabled = false;
                player.transform.position = shore.GetComponent<Collider>().bounds.center;
                controller.enabled = true;
                Physics.SyncTransforms();
                await Until(() => knelt, "the shoreline trigger requests the authored kneel on the same actor", 60f);
                var animator = finale.GetComponentInChildren<Animator>();
                int kneel = Animator.StringToHash("Base Layer.Farewell");
                await Until(() =>
                {
                    var state = animator.GetCurrentAnimatorStateInfo(0);
                    return state.fullPathHash == kneel && state.normalizedTime >= .55f;
                }, "the supernatural rig plays the kneeling clip");
                var gameplayCamera = player.GetComponentInChildren<Camera>();
                Vector3 kneelScreen = gameplayCamera.WorldToViewportPoint(finale.transform.position + Vector3.up * .85f);
                Check(kneelScreen.z > 0f && kneelScreen.x is > .12f and < .88f && kneelScreen.y is > .10f and < .90f,
                    $"Daniel's gameplay camera frames the shoreline kneel ({kneelScreen:F2})");
                var doorway = Object.FindAnyObjectByType<DoorwayBlock>();
                Check(!doorway || !(bool)typeof(DoorwayBlock).GetProperty("IsBlocking", Hidden).GetValue(doorway),
                    "doorway releases Crane before the shoreline owns the kneel");
                Vector3 kneelRoot = finale.transform.position;
                int groundMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player", "Props", "Viewmodel", "Triggers");
                Check(Physics.Raycast(kneelRoot + Vector3.up * .20f, Vector3.down, out var deck, .30f,
                    groundMask, QueryTriggerInteraction.Ignore) &&
                    Mathf.Abs(deck.point.y - kneelRoot.y) <= .08f, "the farewell kneel rests on the actual island bed");
                var sea = GameObject.Find("Open Sea")?.GetComponent<Renderer>();
                Check(sea && gameplayCamera.transform.position.y > sea.bounds.center.y,
                    "Daniel's camera stays above the sea at the farewell");
                Capture(finale.transform, "05-act5-shoreline-kneel", true);
                Check(kneelRoot.y < sea.bounds.center.y && deck.collider.name == "Harrow Rock Island",
                    "Crane has left the dock and entered the water before kneeling");
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                await Until(() => head.position.y < sea.bounds.center.y - .08f && form.IsBoss &&
                    finale.gameObject.activeSelf, "the same visible actor's head passes beneath the sea");
                Capture(finale.transform, "06-act5-shoreline-sinking", true);
                await Until(() => !finale.gameObject.activeSelf, "authored lullaby finishes and the actor is retired", 55f);
                Check(Shader.GetGlobalVector("_FarewellSubmersion") == Vector4.zero,
                    "the farewell clears the local sea mask");
                Check(figures.All(figure => !figure || !figure.gameObject.activeSelf), "all fourteen Drowned retire at dawn");
                Check(Object.FindAnyObjectByType<SaveSystem>().Data.checkpointId == "A5-B04", "dawn commits the escape checkpoint");
            }
            finally
            {
                GameEvents.DrownedLureRequested -= Lure;
                GameEvents.CraneAnimationRequested -= Animation;
            }
        }

        static async Awaitable VerifyBoardingResume()
        {
            var shore = Object.FindAnyObjectByType<ShorelineEnding>();
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var capsule = player.GetComponent<CharacterController>();
            var dock = shore.GetComponent<Collider>().bounds;
            var active = typeof(ShorelineEnding).GetProperty("IsPresenting", Hidden);
            var keys = InputSystem.AddDevice<Keyboard>();
            int lastLines = 0;
            void Count(StoryBeatTriggeredEvent e) { if (e.Id == "A5-B05") lastLines++; }
            GameEvents.StoryBeatTriggered += Count;
            try
            {
                capsule.enabled = false;
                player.transform.position = new Vector3(dock.min.x + .06f, dock.min.y + .26f, dock.center.z);
                capsule.enabled = true;
                Physics.SyncTransforms();
                await Until(() => (bool)active.GetValue(shore), "Continue at dawn allows the farewell");
                await FinalUiCinematicValidation.HoldSkip(keys);
                await Until(() => Object.FindAnyObjectByType<SaveSystem>().Data.checkpointId == "A5-B05",
                    "skip commits the boarding checkpoint");
                await ContinueCheckpoint("Act5");
                await Awaitable.WaitForSecondsAsync(.5f);
                var restored = Object.FindAnyObjectByType<FirstPersonController>().transform.position;
                Check(dock.SqrDistance(restored) < 1f && Object.FindAnyObjectByType<BoatEnding>().Prompt != null,
                    "Continue restores Daniel at the pier with boarding available");
                Check(lastLines == 1 && !Object.FindAnyObjectByType<CraneFinale>() &&
                    !(bool)active.GetValue(Object.FindAnyObjectByType<ShorelineEnding>()),
                    "Continue cannot replay the last line or resurrect Crane");
            }
            finally
            {
                GameEvents.StoryBeatTriggered -= Count;
                InputSystem.RemoveDevice(keys);
            }
        }

        static async Awaitable ContinueCheckpoint(string act)
        {
            await Load("MainMenu");
            int hums = 0;
            void Heard(AudioCueEvent cue) { if (cue.Id == "crane.hum") hums++; }
            GameEvents.AudioCueRequested += Heard;
            try
            {
                var flow = Object.FindAnyObjectByType<ActFlowController>();
                flow.Continue();
                await Until(() => SceneManager.GetActiveScene().name == act, "Main Menu Continue loads " + act);
                await Until(() => !(bool)Read(flow, "transitioning"), act + " releases its finished Continue transition");
                Check(hums == 0, "Main Menu Continue into " + act + " does not replay the reveal");
            }
            finally
            {
                GameEvents.AudioCueRequested -= Heard;
            }
        }

        static async Awaitable Load(string scene)
        {
            await SceneManager.LoadSceneAsync(scene);
            await Awaitable.NextFrameAsync();
        }

        static async Awaitable Until(Func<bool> condition, string message, float timeoutSeconds = 14f)
        {
            float timeout = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < timeout) await Awaitable.NextFrameAsync();
            Check(condition(), message);
        }

        static object Read(object owner, string name) => owner.GetType().GetField(name, Hidden).GetValue(owner);
        static void Write(object owner, string name, object value) => owner.GetType().GetField(name, Hidden).SetValue(owner, value);

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            Debug.Log("CRANE ENCOUNTER PASS " + message);
        }

        static void Capture(Transform actor, string name, bool comparisonLight)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var camera = player.GetComponentInChildren<Camera>();
            var oldPosition = player.transform.position;
            var oldRotation = camera.transform.rotation;
            var capsule = player.GetComponent<CharacterController>();
            bool wasEnabled = capsule.enabled;
            capsule.enabled = false;
            Vector3 focus = actor.position + Vector3.up * 1.1f;
            Vector3 eye = focus + actor.forward * 2.65f + actor.right * .25f + Vector3.up * .28f;
            player.transform.position += eye - camera.transform.position;
            camera.transform.rotation = Quaternion.LookRotation(focus - eye);
            var render = camera.GetUniversalAdditionalCameraData();
            bool shadows = render.renderShadows;
            var target = RenderTexture.GetTemporary(960, 540, 24);
            var oldTarget = camera.targetTexture;
            var previous = RenderTexture.active;
            Light fill = null;
            if (comparisonLight)
            {
                fill = new GameObject("QA comparison light").AddComponent<Light>();
                fill.type = LightType.Spot;
                fill.transform.SetPositionAndRotation(eye, camera.transform.rotation);
                fill.range = 5f;
                fill.spotAngle = 60f;
                fill.intensity = 4.5f;
                fill.color = new Color(.86f, .91f, 1f);
            }
            var pixels = new Texture2D(960, 540, TextureFormat.RGB24, false);
            try
            {
                if (comparisonLight) render.renderShadows = false;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                const string folder = "evidence/crane-activation";
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                player.transform.position = oldPosition;
                camera.transform.rotation = oldRotation;
                capsule.enabled = wasEnabled;
                render.renderShadows = shadows;
                camera.targetTexture = oldTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(pixels);
                if (fill) Object.Destroy(fill.gameObject);
            }
        }
    }
}
