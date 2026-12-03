using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLightHouse
{
    public static class NativeCampaignQa
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static Keyboard keyboard;
        static Mouse mouse;
        static readonly HashSet<string> Beats = new();
        static int deaths;
        static int retries;
        static bool pursuitWalk, pursuitSprint, quickDescent;
        static float routePulse, guardReady;
        static float traceStart;
        static float lastFootstep;
        static string Frame()
        {
            var player = Player;
            var crane = Object.FindAnyObjectByType<StalkerAI>();
            if (!player) return "no player";
            var flags = (BindingFlags.Instance | BindingFlags.NonPublic);
            var sprint = player.GetType().GetProperty("IsSprinting", flags)?.GetValue(player);
            var crouch = player.GetType().GetProperty("IsCrouching", flags)?.GetValue(player);
            var agent = crane ? crane.GetComponent<NavMeshAgent>() : null;
            return $"sim={Time.time - traceStart:F2}s player={player.transform.position:F2} sprint={sprint} crouch={crouch} crane={(crane ? crane.transform.position.ToString("F2") : "inactive")} ai={crane?.StateName} remaining={(agent && agent.isOnNavMesh ? agent.remainingDistance : -1):F2}";
        }

        static void ObserveNoise(NoiseEmittedEvent e)
        {
            if ((!pursuitWalk && SceneManager.GetActiveScene().name != "Act2") || Time.time - lastFootstep < .45f) return;
            var crane = Object.FindAnyObjectByType<StalkerAI>();
            if (!crane) return;
            lastFootstep = Time.time;
            Debug.Log($"PHASE7B HEARD-BUS source={e.Source?.name} origin={e.Position:F2} loudness={e.Loudness:F2} craneDistance={Vector3.Distance(e.Position, crane.transform.position):F2} {Frame()}");
        }
        static void HidingEntered(HidingEnteredEvent e) => Debug.Log($"PHASE7B HIDE id={e.Spot.Id} {Frame()}");
        static void KnockingFinished() => Debug.Log($"PHASE7B KNOCK FINISHED {Frame()}");
        static void LogHidingRoutes()
        {
            foreach (var spot in Object.FindObjectsByType<HidingSpot>())
            {
                var choices = Stances(spot);
                var route = choices.FirstOrDefault();
                Debug.Log($"PHASE7B SPOT id={spot.Id} pose={spot.Pose.position:F2} direct={Vector3.Distance(spot.Pose.position,Player.transform.position):F2} ray={TryFocus(spot, out _)} length={(route.path == null ? -1 : route.cost):F2} stance={(route.path == null ? "none" : route.path.corners.Last().ToString("F2"))}");
            }
        }
        static FirstPersonController Player => Object.FindAnyObjectByType<FirstPersonController>();
        static Camera View => Player.GetComponentInChildren<Camera>();
        static Interactor Interactor => Player.GetComponent<Interactor>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static async void Play()
        {
            if (!Application.productName.EndsWith(" Native Campaign QA", StringComparison.Ordinal) ||
                string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_CAMPAIGN_CSV"))) return;
            await Awaitable.NextFrameAsync();
            var manager = GameSettingsManager.Instance;
            var options = manager.CurrentOptions;
            options.qualityPreset = Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8B_QUALITY") == "medium" ? 1 : 0;
            options.renderScale = 1f;
            options.vSync = false;
            options.frameRateLimit = 60;
            manager.ApplyAll(options);
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            Debug.Log($"NATIVE QA START Metal={SystemInfo.graphicsDeviceType} {Screen.width}x{Screen.height} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} cap={Application.targetFrameRate}");
            int exit = 0;
            bool collect = true;
            CampaignFrames(() => collect);
            float started = Time.realtimeSinceStartup;
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            Beats.Clear();
            deaths = 0;
            retries = 0;
            traceStart = Time.time;
            SceneManager.sceneLoaded += SceneLoaded;
            GameEvents.NoiseHeard += ObserveNoise;
            GameEvents.HidingEntered += HidingEntered;
            GameEvents.ActTwoKnockingFinished += KnockingFinished;
            void Beat(StoryBeatTriggeredEvent value)
            {
                Beats.Add(value.Id);
                Debug.Log($"PHASE7 BEAT {value.Id} t={Time.realtimeSinceStartup - started:F1}s");
                if (value.Id == "A5-B02")
                    Debug.Log($"NATIVE QA FINALE activeDrowned={Object.FindObjectsByType<DrownedFigure>().Length} protectionBeat={value.Id}");

            }
            void Goal(string value) => Debug.Log($"PHASE7 OBJECTIVE {value}");
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.ObjectiveChanged += Goal;
            GameEvents.PlayerDeath += Caught;
            void Caught() { deaths++; Debug.Log($"PHASE7B CAUGHT {Frame()}"); }
            try
            {
                await Until(() => Object.FindAnyObjectByType<MainMenu>() && !Object.FindAnyObjectByType<StudioIntroduction>(), "studio completes naturally");
                var save = Object.FindAnyObjectByType<SaveSystem>();
                string replay = Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8B_REPLAY");
                if (!string.IsNullOrEmpty(replay))
                {
                    await ReplayEndurance(replay);
                    return;
                }

                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE7_ARMED_PURSUIT") == "1")
                {
                    await Click(Object.FindObjectsByType<Button>().First(b => b.name == "CONTINUE"));
                    await Until(() => SceneManager.GetActiveScene().name == "Act2" && Player && Player.MovementEnabled,
                        "real Continue restores Act 2 for optional axe pickup");
                    await ActTwo();
                    await Until(() => Player && Player.MovementEnabled && !GameObject.Find("Loading overlay"), "Act 3 hands off the carried axe");
                    await Tap(Key.Digit2);
                    await Until(() => Player.GetComponent<AxeCombat>().isActiveAndEnabled, "keyboard equips the naturally collected axe");
                    await ConnectedPursuit();
                    return;
                }
                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE7_CONNECTED_PURSUIT") == "1")
                {
                    await Click(Object.FindObjectsByType<Button>().First(b => b.name == "CONTINUE"));
                    await Until(() => SceneManager.GetActiveScene().name == "Act3" && Player && Player.MovementEnabled,
                        "real Continue hands off Act 3 pursuit");
                    await ConnectedPursuit();
                    return;
                }
                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE7_ACT4_CONTINUE") == "1")
                {
                    await Click(Object.FindObjectsByType<Button>().First(b => b.name == "CONTINUE"));
                    await Until(() => SceneManager.GetActiveScene().name is "Act4" or "Act5", "Continue restores the investigation or finale");
                    if (SceneManager.GetActiveScene().name == "Act4") await ActFourWithRetry();
                    await ActFive();
                    return;
                }
                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE7_LATER_CONTINUE") == "1")
                {
                    Require(save && save.HasSave, "disposable campaign retains the real Act 3 checkpoint");
                    await Click(Object.FindObjectsByType<Button>().First(b => b.name == "CONTINUE"));
                    await Until(() => SceneManager.GetActiveScene().name == "Act3" && Player && !GameObject.Find("Loading overlay"),
                        "normal Continue restores the real Act 3 checkpoint", 35);
                    await ActThree();
                    await ActFour();
                    await ActFive();
                    return;
                }
                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE7_ACT2_CONTINUE") == "1")
                {
                    Require(save && save.HasSave, "disposable Act 2 checkpoint exists");
                    var resume = Object.FindObjectsByType<Button>().First(b => b.name == "CONTINUE");
                    await Click(resume);
                    await Until(() => SceneManager.GetActiveScene().name == "Act2" && Player && !GameObject.Find("Loading overlay"),
                        "normal Continue restores the Act 2 checkpoint", 30);
                    await ActTwo();
                    return;
                }
                Require(save != null && !save.HasSave, "fresh offline profile");
                var button = Object.FindObjectsByType<Button>().First(b => (b.name == "NEW GAME" || b.GetComponentInChildren<Text>()?.text == "NEW GAME"));
                await Click(button);
                await Until(() => SceneManager.GetActiveScene().name == "Act1" && Player, "normal New Game begins Act 1", 30);
                await Until(() => Beats.Contains("A1-B01"), "ferry begins");
                await Awaitable.WaitForSecondsAsync(.65f);
                Capture("continuous-arrival");
                await Until(() => Beats.Contains("A1-B02") && Player.MovementEnabled, "dawn arrival hands off normal movement", 55);
                Capture("continuous-dock");
                await ActOne();
                await ActTwo();
                await ActThreeWithRetry();
                await ActFourWithRetry();
                await ActFive();
            }
            catch (Exception failure) { exit = 1; Debug.LogException(failure); }
            finally
            {
                Debug.Log($"PHASE7 CONTINUOUS SUMMARY {Time.realtimeSinceStartup - started:F1}s, sim={Time.time - traceStart:F2}s, acts={SceneManager.GetActiveScene().name}, deaths={deaths}, retries={retries}, beats={string.Join(",", Beats)}");
                collect = false;
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                GameEvents.StoryBeatTriggered -= Beat;
                GameEvents.ObjectiveChanged -= Goal;
                GameEvents.PlayerDeath -= Caught;
                SceneManager.sceneLoaded -= SceneLoaded;
                GameEvents.NoiseHeard -= ObserveNoise;
                GameEvents.HidingEntered -= HidingEntered;
                GameEvents.ActTwoKnockingFinished -= KnockingFinished;
                await Awaitable.NextFrameAsync();
                Application.Quit(exit);
            }
        }

        static async Awaitable ActOne()
        {
            var doors = Object.FindObjectsByType<Door>();
            var entry = doors.Single(door => door.DoorId == "tower-front-door");
            await Interact(entry);
            if (!Beats.Contains("A1-B03"))
                await Interact(doors.Single(door => door.DoorId == "keeper-tower-gate"));
            await Until(() => Beats.Contains("A1-B03"), "entrance commits the authored beat");
            var cottage = doors.Single(door => door.DoorId == "Keeper House Front Door");
            await Interact(cottage);
            await Until(() => cottage.IsOpen && Mathf.Abs(cottage.SwingAngle) > 55f, "cottage entrance opens");
            await Interact(Object.FindAnyObjectByType<MealTable>());
            await Until(() => Beats.Contains("A1-B04"), "hot meal inspected");
            await Interact(Object.FindAnyObjectByType<Radio>());
            await Until(() => Beats.Contains("A1-B05"), "Marta opens the lamp objective");
            var towerGate = doors.Single(door => door.DoorId == "keeper-tower-gate");
            if (!towerGate.IsOpen)
            {
                await Interact(towerGate);
                await Until(() => towerGate.IsOpen && Mathf.Abs(towerGate.SwingAngle) > 55f, "keeper tower gate opens");
            }
            await Interact(Control("Fuse box latch"));
            await Awaitable.WaitForSecondsAsync(.45f);
            await Interact(Control("Spare cartridge holder"));
            await Interact(Control("Select fuse C"));
            await Interact(Control("Select fuse C"));
            foreach (string letter in new[] { "A", "B", "C" }) await Interact(Control("Set switch " + letter));
            Require(Object.FindAnyObjectByType<LampController>().CircuitReady, "live fuse repair restores all three switches");
            var shed = doors.Single(door => door.DoorId == "boat-shed-door-left");
            await Interact(shed);
            await Until(() => shed.IsOpen && Mathf.Abs(shed.SwingAngle) > 55f, "boat shed entrance opens");
            var fuel = Object.FindObjectsByType<FuelCan>().Single(can => can.name == "Fuel Can");
            await Interact(fuel);
            Require(Player.GetComponent<Inventory>().Contains("FuelCan"), "fuel comes from the boat shed");
            await Interact(Object.FindAnyObjectByType<LanternInteract>(), 3.4f);
            await Until(() => Beats.Contains("A1-B06"), "first light commits");
            Capture("continuous-first-light");
            await Until(() => SceneManager.GetActiveScene().name == "Act2", "transition to Act 2", 40);
            Capture("continuous-act2-entry");
        }

        static async Awaitable ActTwo()
        {
            var save = Object.FindAnyObjectByType<SaveSystem>();
            var doors = Object.FindObjectsByType<Door>();
            var lamp = Object.FindAnyObjectByType<LampController>();
            Debug.Log($"PHASE7 ACT2 ENTRY at {Player.transform.position:F2} fuel={lamp.CurrentFuel:F1}");
            await Until(() => Beats.Contains("A2-B01") || save.Data.flags.Contains("A2-B01"), "night fuel naturally reaches the reserve threshold", 130);
            if (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE7_ACT2_CONTINUE") != "1")
                await ObserveShallowsBeforeCrane(doors);
            var cellar = doors.Single(door => door.DoorId == "cellar-door");
            if (!cellar.IsOpen) await Interact(cellar);
            await Until(() => cellar.IsOpen && Mathf.Abs(cellar.SwingAngle) > 55f, "cellar door opens");
            var shanty = Object.FindAnyObjectByType<CellarHum>();
            await WalkTo(new Vector3(shanty.transform.position.x, -4.35f, shanty.transform.position.z));
            Debug.Log($"PHASE7 CELLAR ARRIVAL at {Player.transform.position:F2} trigger={shanty.GetComponent<Collider>().bounds}");
            await Until(() => Beats.Contains("A2-B02") || save.Data.flags.Contains("A2-B02"), "player enters the shanty trigger");
            if (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE7_ARMED_PURSUIT") == "1")
            {
                var axePickup = Object.FindObjectsByType<Pickup>().SingleOrDefault(pickup => pickup.ItemId == CampaignAxeEquipment.ItemId);
                if (axePickup) await Interact(axePickup, .42f);
                Require(Player.GetComponent<Inventory>().Contains(CampaignAxeEquipment.ItemId), "ordinary hand pickup collects the optional axe");
            }
            var track = Object.FindAnyObjectByType<WetFootprints>();
            if (!save.Data.flags.Contains("A2-B03")) await Interact(track);
            await Until(() => Beats.Contains("A2-B03") || save.Data.flags.Contains("A2-B03"), "final footprint activates Crane");
            Capture("continuous-act2-tracks");
            Debug.Log($"PHASE7B TRACKS {Frame()}");
            LogHidingRoutes();
            var pack = Player.GetComponent<Inventory>();
            var cabinet = Object.FindAnyObjectByType<FuelStorageLock>();
            if (!pack.Contains("FuelCan"))
            {
                if (!cabinet.Unlocked)
                {
                    await Interact(Control("Read storage tag"));
                    await Interact(Control("Test shackle"));
                    foreach (var (digit, index) in new[] { 1, 7, 4, 6 }.Select((value, index) => (value, index)))
                        for (int turn = 0; turn < digit; turn++) await Interact(Control($"Dial {index + 1}"));
                    await Interact(Control("Test shackle"));
                }
                var reserve = Object.FindObjectsByType<FuelCan>().Single(item => item.name == "Reserve Fuel Can");
                await Interact(reserve);
                Require(pack.Contains("FuelCan"), "natural play recovers the reserve can");
            }
            await WalkTo(new Vector3(-8f, -4.35f, 1.85f));
            await WalkTo(new Vector3(-8.2f, .16f, -5.7f));
            var locker = Object.FindObjectsByType<HidingSpot>().Single(spot => spot.Id == "generator-locker");
            var stage = Stances(locker).Where(choice => Mathf.Abs(choice.path.corners.Last().y - locker.Pose.position.y) < .5f)
                .OrderBy(choice => Vector3.Distance(choice.path.corners.Last(), new Vector3(1.8f, .2f, -2.9f)))
                .First();
            await Walk(stage.path);
            Debug.Log($"PHASE7B LOCKER ESCAPE READY {Frame()} ray={TryFocus(locker, out _)}");
            LogHidingRoutes();
            var crane = Object.FindAnyObjectByType<StalkerAI>();
            var deadline = Time.realtimeSinceStartup + 22f;
            while (!Beats.Contains("A2-B04") && Time.realtimeSinceStartup < deadline)
            {
                if (Player.GetComponent<PlayerHealthState>().IsCaught) throw new InvalidOperationException("caught while setting up the locker route");
                if (Vector3.Distance(Player.transform.position, crane.transform.position) < 9f)
                    await Tap(Key.Space, .06f);
                else await Awaitable.NextFrameAsync();
            }
            await Until(() => Beats.Contains("A2-B04"), "player noise starts the stalker encounter", 40);
            Debug.Log($"PHASE7B HIDING ROUTE id={locker.Id} {Frame()} ray={TryFocus(locker, out _)}");
            await Interact(locker);
            await Until(() => locker.Occupied, "player enters a normal hiding spot");
            Capture("act2-generator-locker");
            if (!Beats.Contains("A2-B05") && !Object.FindObjectsByType<DrownedFigure>().Any(item => item.HasBeenSeen))
            {
                await Awaitable.WaitForSecondsAsync(1.5f);
                Keys(Key.R);
                await Awaitable.WaitForSecondsAsync(3f);
                Keys();
                if (!Beats.Contains("A2-B05") && !Object.FindObjectsByType<DrownedFigure>().Any(item => item.HasBeenSeen))
                {
                    var shadow = Object.FindAnyObjectByType<StalkerAI>();
                    await Until(() => !shadow || Vector3.Distance(shadow.transform.position, Player.transform.position) > 4.5f,
                        "Crane clears the locker before Daniel steps out", 18f);
                    await Tap(Key.E);
                    await Until(() => !locker.Occupied, "normal input leaves the generator locker");
                    var tower = doors.Single(door => door.DoorId == "tower-front-door");
                    if (!tower.IsOpen) await Interact(tower);
                    await WalkTo(new Vector3(-.2f, .26f, -11f));
                    foreach (var figure in Object.FindObjectsByType<DrownedFigure>()
                        .OrderBy(item => Vector3.Distance(item.transform.position, Player.transform.position)))
                    {
                        await Aim(figure.transform.position + Vector3.up);
                        await Awaitable.WaitForSecondsAsync(.35f);
                        if (figure.HasBeenSeen) break;
                    }
                    var cupboard = Object.FindObjectsByType<HidingSpot>().Single(spot => spot.Id == "keeper-wardrobe");
                    await Interact(cupboard);
                    Capture("act2-keeper-wardrobe");
                }
            }
            await Until(() => Beats.Contains("A2-B06"), "unobserved figures advance into the knock", 55);
            Keys(Key.R);
            Capture("act2-knock-hold-breath");
            await Until(() => Beats.Contains("A2-B07") || SceneManager.GetActiveScene().name == "Act3",
                "post-knock hide advances the campaign", 55);
            Keys();
            await Until(() => SceneManager.GetActiveScene().name == "Act3", "transition to Act 3", 45);
        }

        static async Awaitable ConnectedPursuit()
        {
            pursuitWalk = true;
            var crane = Object.FindAnyObjectByType<StalkerAI>();
            var doors = Object.FindObjectsByType<Door>();
            await EquipPursuitAxe();
            quickDescent = true;
            await WalkTo(new Vector3(-6.5f, .23f, -5.8f));
            quickDescent = false;
            var cellar = doors.Single(door => door.DoorId == "cellar-door");
            if (!cellar.IsOpen) await Interact(cellar);
            await Until(() => cellar.IsOpen && Mathf.Abs(cellar.SwingAngle) > 55f, "the real storage doorway clears");
            await EquipPursuitAxe();
            await WalkTo(new Vector3(-8f, -4.35f, 1.95f));
            Debug.Log($"PHASE7B PURSUIT MARK storage lower stairs {Frame()}");
            await WalkTo(new Vector3(-8.2f, .23f, -5.7f));
            var houseExit = doors.Single(door => door.DoorId == "keeper-house-front-door-right");
            await WalkTo(new Vector3(-8.15f, .23f, -7.9f));
            if (!houseExit.IsOpen) await Interact(houseExit);
            await Until(() => houseExit.IsOpen && Mathf.Abs(houseExit.SwingAngle) > 55f, "keeper house door opens to the courtyard");
            await EquipPursuitAxe();
            await WalkTo(new Vector3(-5.7f, .23f, -10.8f));
            await WalkTo(new Vector3(1.1f, .23f, -11.5f));
            await WalkTo(new Vector3(3f, .23f, -8.17f));
            var generator = Object.FindAnyObjectByType<Generator>();
            await Interact(generator);
            await EquipPursuitAxe();
            Debug.Log($"PHASE7B PURSUIT MARK failed generator {Frame()}");
            var tower = doors.Single(door => door.DoorId == "tower-front-door");
            pursuitSprint = true;
            await WalkTo(new Vector3(2.35f,.23f,-8.4f));
            Debug.Log($"PHASE7B PURSUIT MARK courtyard return from machinery {Frame()}");
            await WalkTo(new Vector3(-.2f,.23f,-8.40f));
            if (!tower.IsOpen) await Interact(tower);
            await EquipPursuitAxe();
            var hiding = Object.FindObjectsByType<HidingSpot>().Single(spot => spot.Id == "generator-locker");
            await WalkTo(new Vector3(1.65f,.23f,-2.9f));
            Debug.Log($"PHASE7B PURSUIT MARK corridor and generator locker {Frame()} ray={TryFocus(hiding, out _)}");
            await WalkTo(new Vector3(-.22f,26.52f,-2.92f));
            Debug.Log($"PHASE7B PURSUIT MARK upper stairs and lantern {Frame()}");
            var crank = Object.FindAnyObjectByType<CrankStation>();
            var cover = Object.FindObjectsByType<HidingSpot>().Single(spot => spot.Id == "lantern-cabinet");
            // Let the normal dynamo noise draw the same actor upstairs.
            while (!Caught() && 26.6f - crane.transform.position.y > 1.15f)
            {
                await Interact(crank, 1.6f);
                Debug.Log($"PHASE7B PURSUIT MARK dynamo lure {Frame()}");
                if (crane.transform.position.y > 24.3f) break;
                Require(Time.time - traceStart < 176f, "Crane reaches the lantern approach");
            }
            Vector3 exitPosition = Player.transform.position;
            await Interact(cover);
            await Until(() => cover.Occupied && !Caught(), "ordinary input occupies the lantern cabinet");
            Capture("phase7b-connected-lantern-hide");
            float hideStart = Time.time;
            bool onDeck = false, searched = false, clearExit = false;
            while (!Caught() && cover.Occupied && Time.time - hideStart < 50f)
            {
                float elapsed = Time.time - hideStart;
                float breathPulse = elapsed % 2f;
                Keys(breathPulse > 1.45f || breathPulse < .60f ? Key.R : Key.None);
                onDeck |= crane.transform.position.y >= 25.2f;
                searched |= crane.CurrentState == StalkerAI.StalkerState.Search;
                if (Time.time > routePulse)
                {
                    routePulse = Time.time + 1f;
                    Debug.Log($"PHASE7B PURSUIT HIDDEN {Frame()} separation={Vector3.Distance(crane.transform.position, Player.transform.position):F2}");
                }
                if (elapsed >= 5f && onDeck && crane.transform.position.y < 15f &&
                    crane.CurrentState is not StalkerAI.StalkerState.Hunt and not StalkerAI.StalkerState.CheckHidingSpot)
                {
                    clearExit = true;
                    break;
                }
                await Awaitable.NextFrameAsync();
            }
            Keys();
            Require(cover.Occupied && !Caught() && onDeck, "Crane reaches the top while Daniel remains hidden");
            Require(clearExit, "Crane descends below the safe exit landing");
            Debug.Log($"PHASE7B PURSUIT CLEAR EXIT {Frame()} exitGap={Vector3.Distance(crane.transform.position, exitPosition):F2} searchWhileHidden={searched}");
            await Tap(Key.E);
            await Until(() => !cover.Occupied && Player.MovementEnabled, "ordinary input exits safe cover and restores movement");
            Capture("phase7b-connected-lantern-exit");
            Debug.Log($"PHASE7B PURSUIT CABINET EXIT {Frame()}");
            await EquipPursuitAxe();
            pursuitSprint = false;
            await WalkTo(new Vector3(2.79f,24.06f,2.31f));
            await WalkTo(new Vector3(-3.17f,21.63f,1.88f));
            Require(!Caught() && crane.CurrentState != StalkerAI.StalkerState.Hunt &&
                Vector3.Distance(crane.transform.position, Player.transform.position) > 3.5f,
                "Daniel remains alive and separated after leaving the lantern room");
            Debug.Log($"PHASE7B PURSUIT SUCCESS {Frame()} separation={Vector3.Distance(crane.transform.position, Player.transform.position):F2}");
            Capture("phase7b-connected-lantern-escape");
        }

        static async void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Debug.Log($"NATIVE QA SCENE state=activated act={scene.name} realtime={Time.realtimeSinceStartupAsDouble:F3}");
            await Awaitable.NextFrameAsync();
            foreach (var agent in Object.FindObjectsByType<NavMeshAgent>())
                Debug.Log($"NATIVE QA NAV scene={scene.name} actor={agent.name} enabled={agent.enabled} onMesh={agent.isOnNavMesh}");
            if (scene.name == "Act5")
            {
                var drowned = Object.FindObjectsByType<DrownedFigure>(FindObjectsInactive.Include);
                Debug.Log($"NATIVE QA DROWNED authored={drowned.Length} active={drowned.Count(figure => figure.gameObject.activeInHierarchy)}");
            }
        }

        static async Awaitable ReplayEndurance(string source)
        {
            double start = Time.realtimeSinceStartupAsDouble;
            int segment = 0;
            do
            {
                bool pursuit = segment % 2 == 0;
                string checkpoint = pursuit ? "A3-B02" : "A5-B01";
                string save = System.IO.Path.Combine(Application.persistentDataPath, "thelighthouse-save.json");
                System.IO.File.Copy(System.IO.Path.Combine(source, checkpoint + ".json"), save, true);
                if (SceneManager.GetActiveScene().name != "MainMenu" || segment == 0)
                    await SceneManager.LoadSceneAsync("MainMenu");
                await Until(() => Object.FindAnyObjectByType<MainMenu>() && !Object.FindAnyObjectByType<StudioIntroduction>(),
                    "checkpoint segment menu ready", 25);
                var button = Object.FindObjectsByType<Button>().Single(b => b.name == "CONTINUE");
                await Until(() => button && button.interactable, "earned checkpoint Continue available", 15);
                Debug.Log($"NATIVE QA REPLAY BEGIN segment={segment + 1} checkpoint={checkpoint} wall={Time.realtimeSinceStartupAsDouble-start:F1}s");
                await Click(button);
                string expected = pursuit ? "Act3" : "Act5";
                await Until(() => SceneManager.GetActiveScene().name == expected && Player && Player.MovementEnabled,
                    "ordinary Continue restores " + expected, 40);
                traceStart = Time.time;
                routePulse = 0;
                pursuitWalk = false;
                pursuitSprint = false;
                quickDescent = false;
                if (pursuit) await ConnectedPursuit();
                else await ActFive();
                segment++;
                Debug.Log($"NATIVE QA REPLAY END segment={segment} wall={Time.realtimeSinceStartupAsDouble-start:F1}s");
            }
            while (Time.realtimeSinceStartupAsDouble - start < 1200 || segment % 2 != 0);
        }

        static async Awaitable EquipPursuitAxe()
        {
            if (Player.GetComponent<Inventory>().Contains(CampaignAxeEquipment.ItemId) &&
                Player.GetComponent<AxeCombat>() is { isActiveAndEnabled: false })
            {
                await Tap(Key.Digit2, .08f);
                Debug.Log($"PHASE7B PURSUIT AXE ready={Player.GetComponent<AxeCombat>().isActiveAndEnabled} {Frame()}");
            }
        }

        static async Awaitable ActThreeWithRetry()
        {
            while (true)
            {
                try { await ActThree(); return; }
                catch (InvalidOperationException) when (Caught() && retries < 2)
                {
                    retries++;
                    Button retry = null;
                    await Until(() => retry = Object.FindObjectsByType<Button>().FirstOrDefault(
                        button => button.name == "RetryButton" && button.interactable), "death screen shows normal checkpoint Retry", 10);
                    await Click(retry);
                    await Until(() => SceneManager.GetActiveScene().name == "Act3" && Player && !Caught(),
                        "normal Retry returns to the saved Act 3 checkpoint", 30);
                }
            }
        }

        static async Awaitable ActThree()
        {
            await Until(() => Player && Player.MovementEnabled && !GameObject.Find("Loading overlay"), "Act 3 hands off normal input", 35);
            var generator = Object.FindAnyObjectByType<Generator>();
            await Until(() => generator && generator.Prompt == "Try generator restart", "the authored storm stops the generator", 40);
            var lamp = Object.FindAnyObjectByType<LampController>();
            var dynamo = Object.FindAnyObjectByType<CrankStation>();
            await Interact(dynamo, 2.2f);
            Capture("fresh-act3-dynamo");
            await Until(() => Committed("A3-B03"), "dynamo input advances the storm", 8);
            if (!Committed("A3-B04"))
                await Until(() => Committed("A3-B04") || Caught(), "an advancing Drowned commits the real darkness cue", 55);
            Require(!Caught(), "Daniel survives to the supernatural reveal");
            Capture("real-act3-reveal");
            await DriveCrank("Act3", lamp, dynamo, () => Committed("A3-B09"), 185f);
            await Until(() => SceneManager.GetActiveScene().name == "Act4", "the healthy-beacon objective advances to Act 4", 35);
        }

        static bool Committed(string id) =>
            Beats.Contains(id) || Object.FindAnyObjectByType<SaveSystem>().Data.flags.Contains(id);

        static bool Caught() => Player && Player.GetComponent<PlayerHealthState>().IsCaught;

        static async Awaitable DriveCrank(string act, LampController lamp, CrankStation dynamo, Func<bool> complete, float allowed)
        {
            if (!TryFocus(dynamo, out var point))
            {
                var approach = Stances(dynamo).First();
                await Walk(approach.path);
                Require(TryFocus(dynamo, out point), "walked approach focuses the real dynamo");
            }
            await Aim(point);
            float start = Time.realtimeSinceStartup;
            float report = start;
            bool working = false;
            bool tookCover = false;
            float heldAt = 0f;
            bool finale = act == "Act5";
            while (SceneManager.GetActiveScene().name == act && !complete() && !Caught() && Time.realtimeSinceStartup - start < allowed)
            {
                if (act == "Act3" && !tookCover && lamp.Charge > .97f)
                {
                    var crane = Object.FindAnyObjectByType<StalkerAI>();
                    if (crane && Player.transform.position.y - crane.transform.position.y < 1.1f)
                    {
                        Keys();
                        working = false;
                        tookCover = true;
                        var cover = Object.FindObjectsByType<HidingSpot>().Single(spot => spot.Id == "lantern-cabinet");
                        Debug.Log($"PHASE7B UPPER COVER START charge={lamp.Charge:F2} {Frame()}");
                        await Interact(cover);
                        await Until(() => cover.Occupied, "Daniel hides on the lantern level");
                        Capture("act3-upper-cabinet");
                        float holdUntil = Time.time + 3.5f;
                        while (!complete() && !Caught() && lamp.Charge > .351f && cover.Occupied)
                        {
                            Keys(Time.time < holdUntil ? Key.R : Key.None);
                            await Awaitable.NextFrameAsync();
                        }
                        Keys();
                        if (Caught() || complete()) break;
                        if (cover.Occupied) await Tap(Key.E);
                        if (!TryFocus(dynamo, out point))
                        {
                            var retry = Stances(dynamo).First();
                            await Walk(retry.path);
                            Require(TryFocus(dynamo, out point), "normal exit returns to the dynamo");
                        }
                        await Aim(point);
                    }
                }
                float stamina = Player.Stamina.Normalized;
                if (!working && (stamina > .66f || lamp.Charge < .62f) && (!finale || lamp.Charge < .88f))
                {
                    if (finale)
                    {
                        if (!TryFocus(dynamo, out point))
                        {
                            await Walk(Stances(dynamo).First().path);
                            Require(TryFocus(dynamo, out point), "finale approach recovers the actual dynamo interaction");
                        }
                        await Aim(point);
                    }
                    Keys(Key.E);
                    working = true;
                    heldAt = Time.time;
                }
                if (working && (!finale || Time.time - heldAt >= .35f) &&
                    (lamp.Charge >= .997f || stamina < .20f && lamp.Charge > .79f))
                {
                    Keys();
                    working = false;
                }
                if (Time.realtimeSinceStartup >= report)
                {
                    report = Time.realtimeSinceStartup + 2f;
                    var storm = Object.FindAnyObjectByType<StormEndCondition>();
                    float healthy = storm ? (float)typeof(StormEndCondition).GetField("total", Private).GetValue(storm) : -1f;
                    Debug.Log($"PHASE7B {act} CRANK healthy={healthy:F2} charge={lamp.Charge:F3} stamina={stamina:F3} holding={working} {Frame()}");
                }
                await Awaitable.NextFrameAsync();
            }
            Keys();
            Require(!Caught() && (SceneManager.GetActiveScene().name != act || complete()), $"{act} reaches its authored survival objective");
        }

        static async Awaitable ActFourWithRetry()
        {
            while (true)
            {
                try { await ActFour(); return; }
                catch (InvalidOperationException) when (Caught() && retries < 2)
                {
                    retries++;
                    Button retry = null;
                    await Until(() => retry = Object.FindObjectsByType<Button>().FirstOrDefault(
                        button => button.name == "RetryButton" && button.interactable), "Act 4 exposes the actual Retry action", 10);
                    await Click(retry);
                    await Until(() => SceneManager.GetActiveScene().name == "Act4" && Player && !Caught(),
                        "Act 4 normal Retry restores the active checkpoint", 35);
                }
            }
        }

        static async Awaitable ActFour()
        {
            await Until(() => Player && Player.MovementEnabled && !GameObject.Find("Loading overlay"), "Act 4 hands off normal input", 35);
            if (!Committed("A4-B01")) await Read("marguerite-wreck");
            if (!Committed("A4-B02")) await Read("lighthouse-leash");
            if (!Committed("A4-B03"))
            {
                var radio = Object.FindAnyObjectByType<RadioSignalTracker>();
                await Interact(radio);
                bool tuned = false;
                void Signal(string id) => tuned |= id == "signal-tuned";
                GameEvents.StorySignal += Signal;
                try
                {
                    var target = (float)radio.GetType().GetField("targetFrequency", Private).GetValue(radio);
                    Keys(radio.Frequency > target ? Key.Q : Key.T);
                    await Until(() => tuned, "ordinary radio tuning locates the cellar signal", 6);
                }
                finally
                {
                    Keys();
                    GameEvents.StorySignal -= Signal;
                }
                Capture("real-act4-radio");
                var cellar = Object.FindObjectsByType<Door>().Single(door => door.DoorId == "cellar-door");
                await WalkTo(new Vector3(-6.5f, .2f, -5.8f));
                Debug.Log($"PHASE7B CELLAR BEFORE OPEN door={cellar.transform.position:F2} locked={cellar.IsLocked} open={cellar.IsOpen} angle={cellar.SwingAngle:F2} {Frame()}");
                if (!cellar.IsOpen) await Interact(cellar);
                Debug.Log($"PHASE7B CELLAR AFTER OPEN locked={cellar.IsLocked} open={cellar.IsOpen} angle={cellar.SwingAngle:F2} blocker={cellar.Obstruction} {Frame()}");
                await Until(() => cellar.IsOpen && Mathf.Abs(cellar.SwingAngle) > 55f, "ordinary Interact opens Act 4 cellar door", 6);
                await WalkTo(new Vector3(-8f, -4.35f, 1.90f));
                await Interact(Object.FindAnyObjectByType<HiddenCellarRoom>());
                var tape = Object.FindAnyObjectByType<RecordedTransmitter>();
                await Until(() => tape.IsPlaying, "physical shelf reveals the playing recorder");
                await Interact(Control("STOP control"));
                await Until(() => Committed("A4-B03"), "STOP discovers the recorded Marta");
            }
            var reader = Object.FindAnyObjectByType<LogbookReaderUI>();
            if (!Committed("A4-B04"))
            {
                await Interact(Object.FindAnyObjectByType<Ledger>());
                Require(reader.IsOpen, "the physical ledger opens");
                await ClosePage(reader);
            }
            await Until(() => Committed("A4-B04"), "reading the ledger reveals Daniel's entry");
            if (!Committed("A4-B05"))
            {
                var key = Object.FindAnyObjectByType<KeyItem>();
                if (key)
                {
                    var shed = Object.FindObjectsByType<Door>().Single(door => door.DoorId == "boat-shed-door-left");
                    await WalkTo(new Vector3(4.32f, .23f, -11.61f));
                    if (!shed.IsOpen) await Interact(shed);
                    await Until(() => shed.IsOpen && Mathf.Abs(shed.SwingAngle) > 55f,
                        "the paired shed leaves open from the clear exterior stance");
                    await Interact(key);
                }
                var room = Object.FindAnyObjectByType<LockedRoomDoor>();
                var keyway = (room as IDanielInteractionPose).ViewmodelAnchor;
                Debug.Log($"PHASE7B ROOM OWNER door={room.transform.position:F2} keyway={(keyway ? keyway.position.ToString("F2") : "none")} locked={room.IsLocked} {Frame()}");
                await Interact(room, 1.35f);
                await Until(() => !room.IsLocked, "physical key turns and unlocks Crane's room", 8f);
                await Interact(Object.FindAnyObjectByType<FamilyPhoto>(), 1.7f);
            }
            await Until(() => Committed("A4-B05") && Player.MovementEnabled, "family photograph restores input after the reveal", 25);
            Capture("real-act4-photo");
            await Read("crane-final-entry");
            await Until(() => SceneManager.GetActiveScene().name == "Act5", "diary advances to Act 5", 40);
        }

        static async Awaitable Read(string id)
        {
            var page = Object.FindObjectsByType<LogbookPickup>().Single(pickup =>
                ((LogbookPage)typeof(LogbookPickup).GetField("page", Private).GetValue(pickup)).id == id);
            await Interact(page);
            var reader = Object.FindAnyObjectByType<LogbookReaderUI>();
            await Until(() => reader.IsOpen, "real document opens " + id);
            await ClosePage(reader);
        }

        static async Awaitable ClosePage(LogbookReaderUI reader)
        {
            await Awaitable.WaitForSecondsAsync(.45f);
            await Tap(Key.Escape);
            await Until(() => !reader.IsOpen && Player.MovementEnabled, "closing the reader returns normal input", 6f);
        }

        static async Awaitable ActFive()
        {
            await Until(() => Player && !GameObject.Find("Loading overlay") && (Player.MovementEnabled || Committed("A5-B06")), "Act 5 finishes loading", 35);
            if (!Committed("A5-B04"))
            {
                var courtyard = Object.FindObjectsByType<RoomTrigger>().Single(room => room.RoomId == "courtyard");
                await WalkTo(courtyard.GetComponent<Collider>().bounds.center - Vector3.up);
                await Until(() => Committed("A5-B01"), "walking into the courtyard owns the flood beat");
                var dynamo = Object.FindAnyObjectByType<CrankStation>();
                var lamp = Object.FindAnyObjectByType<LampController>();
                await DriveCrank("Act5", lamp, dynamo, () => Committed("A5-B04"), 185f);
                Capture("real-act5-first-light");
            }
            if (!Committed("A5-B06"))
            {
                var shore = Object.FindAnyObjectByType<ShorelineEnding>();
                var boat = Object.FindAnyObjectByType<BoatEnding>();
                bool FarewellActive() => (bool)typeof(ShorelineEnding).GetProperty("IsPresenting", Private).GetValue(shore);
                if (!Committed("A5-B05"))
                {
                    Debug.Log($"PHASE7B SHORE APPROACH player={Player.transform.position:F2} trigger={shore.GetComponent<Collider>().bounds}");
                    if (!FarewellActive())
                    {
                        await WalkTo(new Vector3(-3.45f, .24f, -24.30f), FarewellActive);
                        if (!FarewellActive()) await WalkTo(new Vector3(-3.35f, .20f, -26.10f), FarewellActive);
                    }
                    Debug.Log($"VISUAL DOCK ARRIVAL player={Player.transform.position:F3} camera={View.transform.position:F3}");
                    await Until(() => FarewellActive() || Committed("A5-B05"), "normal approach enters the authorized shoreline trigger", 12);
                    if (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE7C_DAWN_MOTION") == "1")
                        await RecordDawnMotion("cove-contact-after", FarewellActive, 45f);
                    else
                    {
                        await Awaitable.WaitForSecondsAsync(2f);
                        if (FarewellActive()) Capture("real-act5-shoreline");
                    }
                }
                await Until(() => Committed("A5-B05") && boat.Prompt != null, "the farewell plays through and the ferry becomes available", 75);
                await Interact(boat);
                var reader = Object.FindAnyObjectByType<LogbookReaderUI>();
                await Until(() => reader.IsOpen, "the morning departure presents the actual final ledger", 90);
                Capture("real-act5-ledger");
                await Awaitable.WaitForSecondsAsync(.45f);
                await Tap(Key.Escape);
                await Until(() => !reader.IsOpen, "ordinary input closes the final ledger", 8);
                await Until(() => Committed("A5-B06"), "closing the final ledger commits the final beat", 35);
            }
            Button returnButton = null;
            await Until(() => returnButton = Object.FindObjectsByType<Button>().FirstOrDefault(
                button => button.name == "Return to Main Menu" && button.interactable), "the credits offer a return to Main Menu", 65);
            Capture("real-act5-credits");
            await Click(returnButton);
            await Until(() => SceneManager.GetActiveScene().name == "MainMenu", "normal credits button returns to the real Main Menu", 25);
        }

        static async Awaitable ObserveShallowsBeforeCrane(Door[] doors)
        {
            var tower = doors.Single(door => door.DoorId == "tower-front-door");
            await WalkTo(new Vector3(.1f, .23f, -4.5f));
            if (!tower.IsOpen) await Interact(tower);
            var figures = Object.FindObjectsByType<DrownedFigure>();
            foreach (var figure in figures)
                Debug.Log($"PHASE7B FIGURE world={figure.transform.position:F2} shore={figure.ShorePosition:F2} observed={figure.HasBeenSeen}");
            if (figures.Any(figure => figure.HasBeenSeen)) return;
            var plans = new List<(float length, NavMeshPath path, DrownedFigure figure)>();
            var collision = typeof(DrownedFigure).Assembly.GetType("TheLightHouse.CollisionLayers");
            int clearance = (int)collision.GetProperty("PlayerClearanceMask", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            if (!NavMesh.SamplePosition(Player.transform.position, out var start, .8f, NavMesh.AllAreas))
                throw new InvalidOperationException("no player NavMesh while seeking first view of the Drowned");
            foreach (var figure in figures)
            foreach (float distance in new[] {7f, 10f, 14f, 18f})
            for (int i = 0; i < 12; i++)
            {
                float yaw = i * 30f;
                var sample = figure.transform.position + Quaternion.Euler(0, yaw, 0) * Vector3.forward * distance;
                sample.y = .2f;
                if (!NavMesh.SamplePosition(sample, out var node, 1.5f, NavMesh.AllAreas)) continue;
                var eye = node.position + Vector3.up * Player.Settings.standingCameraHeight;
                var target = figure.transform.position + Vector3.up;
                var delta = target - eye;
                bool blocked = Physics.RaycastAll(eye, delta.normalized, delta.magnitude, clearance, QueryTriggerInteraction.Ignore)
                    .Any(hit => !hit.transform.IsChildOf(figure.transform) && !hit.collider.CompareTag("Window"));
                if (blocked) continue;
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(start.position, node.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete || path.corners.Length < 2) continue;
                plans.Add((path.corners.Zip(path.corners.Skip(1), Vector3.Distance).Sum(), path, figure));
            }
            Require(plans.Count > 0, "an unobstructed path leads to the original shore sighting");
            var plan = plans.OrderBy(candidate => candidate.length).First();
            Debug.Log($"PHASE7B FIRST VIEW route={plan.length:F2} stance={plan.path.corners.Last():F2} target={plan.figure.transform.position:F2}");
            await Walk(plan.path);
            await Aim(plan.figure.transform.position + Vector3.up);
            await Until(() => plan.figure.HasBeenSeen, "the camera observes a Drowned before approaching Crane", 5);
            Capture("fresh-act2-shallows");
        }

        static async Awaitable WalkTo(Vector3 goal, Func<bool> arrived = null)
        {
            var path = new NavMeshPath();
            Require(NavMesh.SamplePosition(Player.transform.position, out var start, 1f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(goal, out var end, 2f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete, $"no open path to {goal:F2}");
            await Walk(path, arrived: arrived);
        }

        static MonoBehaviour Control(string name) => GameObject.Find(name).GetComponent<PhysicalControl>();

        static async Awaitable Interact(MonoBehaviour target, float hold = .14f)
        {
            Require(target, "authored target exists");
            var stancesTested = new List<Vector3>();
            while (!TryFocus(target, out _) && stancesTested.Count < 5)
            {
                var choices = Stances(target).Where(stance =>
                    stancesTested.All(tested => Vector3.Distance(tested, stance.path.corners.Last()) > .24f)).ToList();
                Require(choices.Count != 0, $"no usable approach for {target.name} from {Player.transform.position:F2}");
                var path = choices[0].path;
                stancesTested.Add(path.corners.Last());
                Debug.Log($"PHASE7 WALK {target.name} from {Player.transform.position:F2} toward {path.corners.Last():F2}");
                await Walk(path, .09f);
            }
            Require(TryFocus(target, out var look), $"cannot focus {target.name} at {Player.transform.position:F2}");
            await Aim(look);
            await Awaitable.NextFrameAsync();
            var selected = typeof(Interactor).GetField("focusedInteractable", Private).GetValue(Interactor);
            Require(ReferenceEquals(selected, target), $"actual ray selected {selected} instead of {target.name}");
            await Tap(Key.E, hold);
            Debug.Log($"PHASE7 USED {target.name} at {Player.transform.position:F2}");
        }

        static bool TryFocus(MonoBehaviour target, out Vector3 look)
        {
            foreach (var point in AimPoints(target))
            {
                Vector3 direction = point - View.transform.position;
                if (direction.sqrMagnitude > 9f || !CanRayReach(target, View.transform.position, direction)) continue;
                look = point;
                return true;
            }
            look = default;
            return false;
        }

        static IEnumerable<Vector3> AimPoints(MonoBehaviour target)
        {
            foreach (var collider in target.GetComponentsInChildren<Collider>())
                if (collider.enabled) yield return collider.bounds.center;
            var proxy = GameObject.Find(target.name + " interaction");
            if (proxy) yield return proxy.transform.position;
            yield return target.transform.position + Vector3.up * .2f;
        }

        static bool CanRayReach(MonoBehaviour target, Vector3 origin, Vector3 direction)
        {
            var method = typeof(Interactor).GetMethod("FocusFrom", Private);
            var surface = typeof(Interactor).GetField("contactSurface", Private);
            var point = typeof(Interactor).GetField("localContact", Private);
            var previousSurface = surface.GetValue(Interactor);
            var previousPoint = point.GetValue(Interactor);
            try { return ReferenceEquals(method.Invoke(Interactor, new object[] { new Ray(origin, direction.normalized) }), target); }
            finally { surface.SetValue(Interactor, previousSurface); point.SetValue(Interactor, previousPoint); }
        }

        static List<(NavMeshPath path, float cost)> Stances(MonoBehaviour target)
        {
            var choices = new List<(NavMeshPath path, float cost)>();
            if (!NavMesh.SamplePosition(Player.transform.position, out var start, .8f, NavMesh.AllAreas))
                return choices;
            foreach (var point in AimPoints(target))
            foreach (float distance in new[] { 1.1f, 1.65f, 2.3f })
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                var guess = point + new Vector3(Mathf.Sin(angle) * distance, -.8f, Mathf.Cos(angle) * distance);
                if (!NavMesh.SamplePosition(guess, out var end, 1.05f, NavMesh.AllAreas)) continue;
                Vector3 eye = end.position + Vector3.up * Player.Settings.standingCameraHeight;
                if ((point - eye).sqrMagnitude > 7.5f || !CanRayReach(target, eye, point - eye)) continue;
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete || path.corners.Length < 2) continue;
                float cost = path.corners.Zip(path.corners.Skip(1), Vector3.Distance).Sum();
                choices.Add((path, cost));
            }
            return choices.OrderBy(choice => choice.cost).ToList();
        }

        static async Awaitable Walk(NavMeshPath path, float endpointTolerance = .18f, Func<bool> arrived = null)
        {
            foreach (var point in path.corners.Skip(1))
            {
                float tolerance = point == path.corners.Last() ? endpointTolerance : .18f;
                float deadline = Time.realtimeSinceStartup + 12f;
                var lastPosition = Player.transform.position;
                float noProgressAt = Time.realtimeSinceStartup + .9f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    if (arrived?.Invoke() == true) { Keys(); return; }
                    Vector3 delta = point - Player.transform.position;
                    delta.y = 0;
                    if (delta.sqrMagnitude < tolerance * tolerance) break;
                    if (Vector3.Distance(Player.transform.position, lastPosition) > .15f)
                    {
                        lastPosition = Player.transform.position;
                        noProgressAt = Time.realtimeSinceStartup + .9f;
                    }
                    else if (Time.realtimeSinceStartup > noProgressAt)
                    {
                        var door = Object.FindObjectsByType<Door>().Where(d => !d.IsOpen && !d.IsLocked)
                            .OrderBy(d => Vector3.Distance(d.transform.position, Player.transform.position))
                            .FirstOrDefault(d => TryFocus(d, out _));
                        if (door && TryFocus(door, out var handle))
                        {
                            Keys();
                            await Aim(handle);
                            await Tap(Key.E);
                            Debug.Log($"PHASE7B PATH DOOR id={door.DoorId} open={door.IsOpen} angle={door.SwingAngle:F2} blocker={door.Obstruction} {Frame()}");
                            if (door.IsOpen) await Awaitable.WaitForSecondsAsync(.4f);
                            else if (door.Obstruction == "Player")
                            {
                                await Tap(Key.S, .28f);
                                if (TryFocus(door, out handle))
                                {
                                    await Aim(handle);
                                    await Tap(Key.E);
                                    Debug.Log($"PHASE7B DOOR CLEARANCE id={door.DoorId} open={door.IsOpen} blocker={door.Obstruction} {Frame()}");
                                    if (door.IsOpen) await Awaitable.WaitForSecondsAsync(.4f);
                                }
                            }
                        }
                        if (pursuitWalk && door) await EquipPursuitAxe();
                        noProgressAt = Time.realtimeSinceStartup + 1f;
                    }
                    if (pursuitWalk && Time.time > routePulse)
                    {
                        routePulse = Time.time + 1.75f;
                        Debug.Log($"PHASE7B PURSUIT SAMPLE {Frame()}");
                    }
                    if (pursuitWalk && Time.time >= guardReady &&
                        Player.GetComponent<AxeCombat>() is { isActiveAndEnabled: true } &&
                        Object.FindAnyObjectByType<StalkerAI>() is { } threat &&
                        threat.CurrentState is StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.Climb or StalkerAI.StalkerState.Investigate &&
                        Player.Stamina.Current >= 19f &&
                        Vector3.Distance(threat.transform.position, Player.transform.position) < 4.0f &&
                        Mathf.Abs(threat.transform.position.y - Player.transform.position.y) < 1.35f)
                    {
                        Keys();
                        float stamina = Player.Stamina.Current;
                        mouse.MakeCurrent();
                        InputState.Change(mouse, new MouseState().WithButton(MouseButton.Right), InputUpdateType.Dynamic);
                        float guardTimeout = Time.time + 3.35f;
                        while (!Caught() && Time.time < guardTimeout && threat.CurrentState != StalkerAI.StalkerState.Retreat &&
                            Vector3.Distance(threat.transform.position, Player.transform.position) < 4.6f &&
                            (threat.CurrentState == StalkerAI.StalkerState.Hunt || Vector3.Distance(threat.transform.position, Player.transform.position) < 2.1f))
                        {
                            Rotate(threat.transform.position - Player.transform.position);
                            await Awaitable.NextFrameAsync();
                        }
                        InputState.Change(mouse, new MouseState(), InputUpdateType.Dynamic);
                        guardReady = Time.time + (threat.CurrentState == StalkerAI.StalkerState.Retreat ? 1.45f : .08f);
                        Debug.Log($"PHASE7B PURSUIT GUARD stamina={stamina:F1}->{Player.Stamina.Current:F1} {Frame()}");
                        deadline += 3.45f;
                        continue;
                    }
                    Rotate(delta);
                    if (Vector3.Angle(Player.transform.forward, delta) < 40f && Beats.Contains("A2-B04") &&
                        !Beats.Contains("A2-B07")) Keys(Key.W, Key.LeftShift);
                    else if (pursuitWalk)
                        Keys(quickDescent ? (Player.Stamina.Normalized > .43f && Player.transform.position.y < 10f ? Key.LeftShift : Key.None) :
                            pursuitSprint ? (Player.Stamina.Normalized > .28f && Player.transform.position.y < 6f ? Key.LeftShift : Key.None) : Key.C,
                            Vector3.Angle(Player.transform.forward, delta) < 40f ? Key.W : Key.None);
                    else if (SceneManager.GetActiveScene().name == "Act4" && !Committed("A4-B05"))
                        Keys(Key.C, Vector3.Angle(Player.transform.forward, delta) < 40f ? Key.W : Key.None);
                    else Keys(Vector3.Angle(Player.transform.forward, delta) < 40f ? Key.W : Key.None);
                    if (Player.GetComponent<PlayerHealthState>().IsCaught)
                        throw new InvalidOperationException("caught during ordinary player movement");
                    await Awaitable.NextFrameAsync();
                }
                Keys();
                Vector3 offset = point - Player.transform.position;
                offset.y = 0;
                Require(offset.magnitude < .26f, $"walk stalled approaching {point:F2}, player {Player.transform.position:F2}");
            }
            await Awaitable.WaitForSecondsAsync(.17f);
        }

        static async Awaitable Aim(Vector3 lookAt)
        {
            for (int frame = 0; frame < 20; frame++)
            {
                var direction = lookAt - View.transform.position;
                if (Vector3.Angle(direction, View.transform.forward) < .55f) return;
                Rotate(direction);
                await Awaitable.NextFrameAsync();
            }
            Require(Vector3.Angle(lookAt - View.transform.position, View.transform.forward) < 1.2f, "mouse can aim at target");
        }

        static void Rotate(Vector3 direction)
        {
            float yaw = Vector3.SignedAngle(Player.transform.forward, Vector3.ProjectOnPlane(direction, Vector3.up), Vector3.up);
            float pitch = Mathf.DeltaAngle(View.transform.localEulerAngles.x, Quaternion.LookRotation(direction).eulerAngles.x);
            float sensitivity = Player.Settings.lookSensitivity * Player.LookSensitivityMultiplier;
            Vector2 delta = new Vector2(Mathf.Clamp(yaw, -35f, 35f), -Mathf.Clamp(pitch, -33f, 33f)) / sensitivity;
            InputSystem.QueueDeltaStateEvent(mouse.delta, delta);
        }

        static async Awaitable Tap(Key key, float seconds = .12f)
        {
            Debug.Log($"PHASE7B INPUT TAP {key} hold={seconds:F2} sim={Time.time - traceStart:F2}");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Awaitable.WaitForSecondsAsync(seconds);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Awaitable.WaitForSecondsAsync(.14f);
        }

        static async Awaitable Click(Button button)
        {
            var rect = (RectTransform)button.transform;
            Canvas.ForceUpdateCanvases();
            Debug.Log($"PHASE7B INPUT CLICK {button.name} sim={Time.time - traceStart:F2}");
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            await Awaitable.WaitForSecondsAsync(.10f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
            await Awaitable.WaitForSecondsAsync(.10f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
        }

        static string previousKeys = string.Empty;

        static void Keys(params Key[] keys)
        {
            var active = keys.Where(key => key != Key.None).ToArray();
            string description = string.Join("+", active);
            if (description != previousKeys)
            {
                Debug.Log($"PHASE7B INPUT KEYS {(description.Length == 0 ? "release" : description)} sim={Time.time - traceStart:F2}");
                previousKeys = description;
            }
            InputState.Change(keyboard, new KeyboardState(active), InputUpdateType.Dynamic);
        }

        static async Awaitable Until(Func<bool> ready, string label, float seconds = 20)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
            Require(ready(), label);
            Debug.Log("PHASE7 INPUT PASS " + label);
        }

        static void Require(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
        }

        static async Awaitable RecordDawnMotion(string name, Func<bool> active, float allowed)
        {
            float next = Time.time;
            float end = next + allowed;
            int frame = 0;
            while (active() && Time.time < end)
            {
                if (Time.time >= next)
                {
                    var actor = Object.FindAnyObjectByType<CraneFinale>();
                    if (frame % 5 == 0 && actor)
                    {
                        var rig = actor.GetComponentInChildren<Animator>();
                        if (rig && rig.isHuman)
                        {
                            var knee = rig.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position;
                            var foot = rig.GetBoneTransform(HumanBodyBones.LeftFoot).position;
                            Debug.Log($"VISUAL DOCK MOTION time={Time.time:F2} root={actor.transform.position:F3} camera={View.transform.position:F3} knee={knee:F3} foot={foot:F3} kneeOccluder={Occluder(knee, actor.transform)} footOccluder={Occluder(foot, actor.transform)}");
                        }
                    }
                    frame++;
                    next += 1f / 18f;
                }
                await Awaitable.NextFrameAsync();
            }
        }

        static string Occluder(Vector3 point, Transform actor)
        {
            var delta = point - View.transform.position;
            var blocker = Physics.RaycastAll(View.transform.position, delta.normalized, delta.magnitude - .025f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Where(hit => !hit.transform.IsChildOf(actor) && !hit.transform.IsChildOf(Player.transform))
                .OrderBy(hit => hit.distance).FirstOrDefault();
            return blocker.collider ? blocker.collider.name : "none";
        }

        static async void CampaignFrames(Func<bool> running)
        {
            var output = Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_CAMPAIGN_CSV");
            if (string.IsNullOrEmpty(output)) return;
            using var file = new System.IO.StreamWriter(output);
            file.WriteLine("scene,elapsed_s,wall_ms,main_ms,gpu_ms,focused,loading,allocated,reserved,gc0");
            var timing = new FrameTiming[1];
            var buffer = new System.Text.StringBuilder(65536);
            double started = Time.realtimeSinceStartupAsDouble;
            double prior = started;
            double next = started;
            long used = 0, reserved = 0;
            bool loading = false;
            while (running())
            {
                FrameTimingManager.CaptureFrameTimings();
                await Awaitable.NextFrameAsync();
                double now = Time.realtimeSinceStartupAsDouble;
                if (now >= next)
                {
                    file.Write(buffer);
                    file.Flush();
                    buffer.Clear();
                    next = now + 1;
                    used = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
                    reserved = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong();
                    loading = GameObject.Find("Loading overlay");
                }
                var sample = FrameTimingManager.GetLatestTimings(1, timing) == 1 ? timing[0] : default;
                buffer.AppendLine(FormattableString.Invariant($"{SceneManager.GetActiveScene().name},{now-started:F3},{(now-prior)*1000:F3},{sample.cpuMainThreadFrameTime:F3},{sample.gpuFrameTime:F3},{Application.isFocused},{loading},{used},{reserved},{GC.CollectionCount(0)}"));
                prior = now;
            }
            file.Write(buffer);
        }

        static void Capture(string name)
        {
            if (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8B_SCREENSHOTS") == "1")
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8B_EVIDENCE"), name + ".png"));
        }
    }
}
