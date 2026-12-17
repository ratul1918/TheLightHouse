// Copy into the runtime Scripts folder of a disposable QA project.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLightHouse
{
    internal sealed class StandaloneMiniGameInputQa
    {
        readonly Keyboard keyboard;
        readonly Mouse mouse;
        static string evidence;
        internal StandaloneMiniGameInputQa(Keyboard keyboard, Mouse mouse)
        { this.keyboard = keyboard; this.mouse = mouse; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static async void Run()
        {
            evidence = Environment.GetEnvironmentVariable("LIGHTHOUSE_STANDALONE_GAMES_QA");
            if (!Application.productName.EndsWith(" Native Campaign QA") || string.IsNullOrEmpty(evidence)) return;
            Application.SetStackTraceLogType(LogType.Log,StackTraceLogType.None);
            Directory.CreateDirectory(evidence);
            await Awaitable.NextFrameAsync();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keys = InputSystem.AddDevice<Keyboard>();
            var pointer = InputSystem.AddDevice<Mouse>();
            foreach (var device in InputSystem.devices.ToArray())
                if ((device is Keyboard || device is Mouse) && device != keys && device != pointer)
                    InputSystem.DisableDevice(device);
            var test = new StandaloneMiniGameInputQa(keys,pointer);
            var timing = test.Record();
            int code = 0;
            try { await test.Showcase(); }
            catch (Exception error) { Debug.LogException(error); code = 1; }
            finally
            {
                test.recording = false;
                await timing;
                Application.Quit(code);
            }
        }

        bool recording = true;
        async Awaitable Record()
        {
            var samples = new StringBuilder("time_s,game,ms,gc_bytes_delta,managed_bytes,focused\n");
            double prior = Time.realtimeSinceStartupAsDouble;
            long priorAlloc = GC.GetAllocatedBytesForCurrentThread();
            while (recording)
            {
                await Awaitable.NextFrameAsync();
                var now = Time.realtimeSinceStartupAsDouble;
                var screen = Object.FindAnyObjectByType<MiniGameScreen>();
                var game = screen ? screen.Session?.Kind.ToString() : "menu";
                long allocated = GC.GetAllocatedBytesForCurrentThread();
                samples.AppendLine(FormattableString.Invariant(
                    $"{now:F4},{game},{(now-prior)*1000:F3},{allocated-priorAlloc},{GC.GetTotalMemory(false)},{Application.isFocused}"));
                prior = now;
                priorAlloc = allocated;
            }
            File.WriteAllText(Path.Combine(evidence,"frames.csv"),samples.ToString());
        }

        async Awaitable Showcase()
        {
            bool online = Environment.GetEnvironmentVariable("LIGHTHOUSE_MINIGAME_ONLINE") == "1";
            await Wait(() => !Object.FindAnyObjectByType<StudioIntroduction>() && Object.FindAnyObjectByType<MainMenu>(), "studio", 32);
            if (!online && !KeeperProfile.Ready) Object.FindAnyObjectByType<MainMenu>().PlayOffline();
            await Wait(() => Find("MINI-GAME SHOWCASE"), "main menu", 32);
            if (online)
            {
                var auth = Object.FindAnyObjectByType<AuthClient>();
                auth.Authenticate(Resources.Load<NetworkConfig>("NetworkConfig"), _ => { });
                await Wait(() => auth.AccountVerified && Object.FindAnyObjectByType<NetworkClient>().IsConnected, "real authenticated WebSocket", 18);
            }
            var save = Object.FindAnyObjectByType<SaveSystem>();
            string state = JsonUtility.ToJson(save.Data);
            var disk = SaveFiles();
            int beats = 0, checkpoints = 0, commits = 0;
            GameEvents.StoryBeatTriggered += _ => beats++;
            GameEvents.CheckpointReached += _ => checkpoints++;
            GameEvents.MiniGameLifecycle += e => { if (e.outcome == "reward_committed") commits++; };
            await Click("MINI-GAME SHOWCASE");
            await Capture("00-showcase");
            if (!online && Environment.GetEnvironmentVariable("LIGHTHOUSE_SERVICE_RETRY") == "1")
            {
                foreach (var device in MiniGameDefinition.All) await CancelAttempt(device);
                Check(commits == 0 && beats == 0 && checkpoints == 0, "cancelled attempts have no commits");
            }
            foreach (var definition in MiniGameDefinition.All)
            {
                if (online && definition.Device == DeviceKind.Fuel &&
                    Environment.GetEnvironmentVariable("LIGHTHOUSE_MINIGAME_OUTAGE") == "1")
                {
                    File.WriteAllText(Path.Combine(evidence,"stop-request"), "");
                    await Wait(() => !Object.FindAnyObjectByType<NetworkClient>().IsConnected, "connection closed during service interruption", 15);
                }
                await Click("Play " + definition.Title);
                await Wait(() => Object.FindAnyObjectByType<MiniGameScreen>(), definition.Title + " opened");
                if (definition.Device == DeviceKind.Fuse)
                {
                    await Click("How it works");
                    await Wait(() => GameObject.Find("Technical explanation"), "technical panel");
                    await Capture("00-technical");
                    await Click("How it works");
                    await Click("Restart mini-game");
                    await Wait(() => Find("Context action"), "restart shows fresh spare");
                }
                bool film = Environment.GetEnvironmentVariable("LIGHTHOUSE_MINIGAME_FILM") == "1";
                bool playing = true;
                if (film) Film(definition.Id, () => playing);
                int priorCommits = commits;
                await Solve(definition.Device);
                if (film) await Awaitable.WaitForSecondsAsync(.7f);
                playing = false;
                string id = definition.Id;
                await Capture(id + "-result");
                if (online && definition.Device == DeviceKind.Fuel &&
                    Environment.GetEnvironmentVariable("LIGHTHOUSE_MINIGAME_OUTAGE") == "1")
                {
                    var telemetry = Object.FindAnyObjectByType<TelemetryReporter>();
                    Check(telemetry.QueuedEvents > 0, "offline result is queued");
                    File.WriteAllText(Path.Combine(evidence,"restart-request"), "");
                    await Wait(() => Object.FindAnyObjectByType<NetworkClient>().IsConnected && telemetry.QueuedEvents == 0,
                        "reconnected WebSocket drains queued results", 28);
                }
                await Click("Primary action");
                await Wait(() => Find("Play " + definition.Title), definition.Title + " returned to showcase");
                Check(commits == priorCommits + 1, definition.Title + " committed once");
            }
            await Click("Showcase Back");
            await Wait(() => Find("MINI-GAME SHOWCASE") && !DeviceShowcase.Active, "returns to Main Menu");
            Check(state == JsonUtility.ToJson(save.Data) && disk.SequenceEqual(SaveFiles()), "save and local slot hashes unchanged");
            Check(SceneManager.GetActiveScene().name == "MainMenu" && beats == 0 && checkpoints == 0 && commits == 7,
                "seven isolated reward transactions with zero campaign beats or checkpoints");
            if (online)
            {
                var telemetry = Object.FindAnyObjectByType<TelemetryReporter>();
                await Wait(() => telemetry.MiniGameAcknowledged >= 20, "server queue receipts arrive", 10);
            }
        }

        static string[] SaveFiles() => Directory.GetFiles(Application.persistentDataPath,"*save*.json*")
            .OrderBy(path => path).Select(path => path + ":" + Convert.ToBase64String(File.ReadAllBytes(path))).ToArray();

        async Awaitable CancelAttempt(MiniGameDefinition device)
        {
            await Click("Play " + device.Title);
            await Wait(() => Find("Close challenge"), "exit available");
            var screen = Object.FindAnyObjectByType<MiniGameScreen>();
            if (device.Device == DeviceKind.Padlock)
            {
                await Click("Authorize labyrinth");
                Check(!Object.FindAnyObjectByType<FuelStorageLock>().Unlocked, "wrong combination blocked");
            }
            else
            {
                if (device.Device == DeviceKind.Fuse)
                {
                    await Click("Primary action");
                    Check(screen.Session.Phase == DevicePhase.Ready, "missing spare blocked");
                    await Click("Context action");
                }
                await Click("Primary action");
                await Wait(() => screen.Session.Phase == DevicePhase.Playing, "attempt begins");
                if (device.Device == DeviceKind.Fuse)
                {
                    await Circuit();
                    var panel = (FusePanel)screen.Session.Owner;
                    await Wait(() => panel.Cartridge == 2, "seat cartridge");
                    Check(!panel.HasSpare && !panel.Ready, "one spare seated before switching");
                }
                else
                {
                    if (device.Device != DeviceKind.Radio) await Click("Primary action");
                    if (device.Device is DeviceKind.Radio or DeviceKind.Dynamo)
                    {
                        await Wait(() => screen.Session.Phase == DevicePhase.Failure, "recoverable failure", 15);
                        await Click("Primary action");
                        await Wait(() => screen.Session.Phase == DevicePhase.Ready, "retry");
                    }
                    else
                    {
                        string hint = device.Device == DeviceKind.Fuel ? "Pressure lost" :
                            device.Device == DeviceKind.Generator ? "Drive stops" : "splice breaks";
                        await Wait(() => Label("Live feedback").Contains(hint), hint);
                    }
                }
            }
            await Click("Close challenge");
            await Wait(() => !MiniGameScreen.IsOpen && Find("Play " + device.Title), "return to library");
            Debug.Log("MINIGAME PASS " + device.Title + " cancelled");
        }

        internal async Awaitable Solve(DeviceKind kind, bool continueAfter = false)
        {
            await Wait(() => GameObject.Find("Standalone mini-game"), kind + " receives input");
            if (kind == DeviceKind.Padlock)
            {
                if (Find("Authorize labyrinth"))
                {
                    await Click("Authorize labyrinth");
                    Check(!Object.FindAnyObjectByType<FuelStorageLock>().Unlocked, "incorrect code cannot unlock");
                    var combination = new[] {1,7,4,6};
                    for (int i=0;i<4;i++)
                        for (int turn=0;turn<combination[i];turn++) await Click("Reserve wheel " + (i+1));
                    await Click("Authorize labyrinth");
                }
                else await Click("Primary action");
            }
            else
            {
                if (kind == DeviceKind.Fuse && Find("Context action")) await Click("Context action");
                for (int click = 0; click < 3; click++)
                {
                    var screen = Object.FindAnyObjectByType<MiniGameScreen>();
                    if (!screen || screen.Session.Phase != DevicePhase.Ready) break;
                    await Click("Primary action");
                    await Awaitable.NextFrameAsync();
                }
            }

            await Wait(() => Object.FindAnyObjectByType<MiniGameScreen>() is { Session: { Phase: DevicePhase.Playing } },
                kind + " starts: " + Label("Live feedback"), 3);
            switch (kind)
            {
                case DeviceKind.Fuse: await Circuit(); break;
                case DeviceKind.Fuel: await Fuel(); break;
                case DeviceKind.Generator: await Gear(); break;
                case DeviceKind.Dynamo: await Power(); break;
                case DeviceKind.Radio: await Signal(); break;
                case DeviceKind.Padlock: await Labyrinth(); break;
                case DeviceKind.Tape: await Tape(); break;
            }
            await Wait(() => !string.IsNullOrEmpty(Label("Result heading")), kind + " result", 18);
            Check(Object.FindAnyObjectByType<MiniGameScreen>().Session.Phase == DevicePhase.Success, kind + " real reward: " + Label("Device reward"));
            if (continueAfter) await Click("Primary action");
        }

        async Awaitable Circuit()
        {
            var game = (CircuitRunner)Board().Game;
            await Capture("circuit-runner");
            var grid = Field<string[]>(game,"Layout");
            var tracks = Field<Vector2Int[][]>(game,"Shorts");
            var shorts = new HashSet<Vector2Int>(tracks.SelectMany(track => track));
            var targets = Field<Vector2Int[]>(game,"Nodes").Append(Field<Vector2Int>(game,"Output"));
            foreach (var goal in targets)
            {
                while (Field<Vector2Int>(game,"position") != goal && game.Outcome == ChallengeOutcome.Playing)
                {
                    var current = Field<Vector2Int>(game,"position");
                    var next = FindStep(grid,current,goal,shorts);
                    float now = Field<float>(game,"time");
                    int hazard = (int)(now/.64f);
                    bool occupied = tracks.Any(track => track[hazard % track.Length] == next);
                    if (occupied || shorts.Contains(next) && now%.64f > .43f)
                    { await Awaitable.NextFrameAsync(); continue; }
                    Vector2Int delta = next-current;
                    await Tap(delta.x == 1 ? Key.D : delta.x == -1 ? Key.A : delta.y == 1 ? Key.S : Key.W);
                }
                Check(Field<Vector2Int>(game,"position") == goal, $"pulse reaches terminal {goal}");
            }
        }

        static Vector2Int FindStep(string[] map, Vector2Int start, Vector2Int goal, HashSet<Vector2Int> shorts)
        {
            var queue = new Queue<Vector2Int>();
            var previous = new Dictionary<Vector2Int,Vector2Int> { [start] = start };
            var deltas = new[] { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
            queue.Enqueue(start);
            while (queue.TryDequeue(out var current) && current != goal)
                foreach (var delta in deltas)
                {
                    var cell = current + delta;
                    if (cell.y<0 || cell.y>=map.Length || cell.x<0 || cell.x>=map[0].Length ||
                        map[cell.y][cell.x] is '#' or 'X' || (cell != goal && shorts.Contains(cell)) || !previous.TryAdd(cell,current)) continue;
                    queue.Enqueue(cell);
                }
            while (previous[goal] != start) goal = previous[goal];
            return goal;
        }

        async Awaitable Fuel()
        {
            await Click("Primary action");
            await Wait(() => Label("Live feedback").Contains("Pressure lost"), "fuel leaks with open supply");
            await Capture("fuel-flow-leak");
            await Point(new(825,287));
            foreach (var cell in new[] { 5, 12, 13, 14 }) await Point(FuelCell(cell));
            await Point(new(825,200));
            await Point(FuelCell(6));
            await Tap(Key.R); // West and north.
            await Point(FuelCell(11));
            await Tap(Key.R); await Tap(Key.R); await Tap(Key.R); // South and east.
            await Click("Primary action");
            await Awaitable.WaitForSecondsAsync(.75f);
            await Capture("fuel-flow");
        }

        static Vector2 FuelCell(int index) => new(130 + index%5*122,66+index/5*87);

        async Awaitable Gear()
        {
            await Click("Primary action");
            await Wait(() => Label("Live feedback").Contains("Drive stops"), "empty gear train stalls");
            await Point(new(780,284)); await Point(new(262,200));
            await Point(new(871,184)); await Point(new(340,200));
            await Point(new(772,115)); await Point(new(434,200));
            await Click("Primary action");
            await Capture("gear-factory");
        }

        async Awaitable Power()
        {
            var game = (PowerRush)Board().Game;
            var crank = Object.FindAnyObjectByType<CrankStation>();
            var keys = new[] { Key.D, Key.W, Key.A, Key.S };
            var pattern = Field<int[]>(game,"Pattern");
            int lane = 0;
            await Awaitable.WaitForSecondsAsync(.65f);
            await Capture("power-rush");
            while (crank && Object.FindAnyObjectByType<MiniGameScreen>().Session.Phase == DevicePhase.Playing && lane < 22)
            {
                float target = 1.5f + lane*crank.Cadence;
                await Wait(() => Field<float>(game,"time") >= target-.025f ||
                    Object.FindAnyObjectByType<MiniGameScreen>().Session.Phase != DevicePhase.Playing, "next rhythm note");
                if (Object.FindAnyObjectByType<MiniGameScreen>().Session.Phase != DevicePhase.Playing) break;
                await Tap(keys[pattern[lane++ % pattern.Length]]);
            }
            Check(game.Score > 1, "timed directional input registered");
        }

        async Awaitable Signal()
        {
            var game = (SignalEscape)Board().Game;
            await Tap(Key.W);
            float[] distances = { 610, 975, 1450, 1880, 2260 };
            Key[][] moves = { new[] {Key.S}, new[] {Key.S}, new[] {Key.W,Key.W}, new[] {Key.S}, new[] {Key.S} };
            for (int i=0;i<distances.Length;i++)
            {
                float target = distances[i];
                await Wait(() => Field<float>(game,"distance") >= target, "visible signal encounter " + i, 8);
                foreach (var key in moves[i]) await Tap(key);
                if (i == 1) await Capture("signal-escape");
            }
        }

        async Awaitable Labyrinth()
        {
            var game = (MechanicalLabyrinth)Board().Game;
            var angles = new[] { 0f, -90f, -180f, -90f, 0f, -90f, -180f };
            for (int i=0;i<angles.Length;i++)
            {
                float target = angles[i];
                float rotate = Mathf.DeltaAngle(Field<float>(game,"angle"),target);
                if (Mathf.Abs(rotate) > 2) await Turn(rotate);
                int chamber = i+1;
                await Wait(() => Field<int>(game,"chamber") == chamber, "labyrinth chamber " + chamber);
                if (i==2) await Capture("mechanical-labyrinth");
            }
        }

        async Awaitable Turn(float rotation)
        {
            Vector2 center = new(480,200);
            Vector2 point = center + ArcadeBoard.Polar(0,130);
            await Pointer(point,false);
            await Pointer(point,true);
            for (int i=1;i<=5;i++) await Pointer(center + ArcadeBoard.Polar(rotation*i/5,130),true);
            await Pointer(center + ArcadeBoard.Polar(rotation,130),false);
        }

        async Awaitable Tape()
        {
            int[] source = { 1,3,0,2 };
            await Point(new(384,112));
            await Click("Context action");
            await Capture("lost-memories");
            for (int i=0;i<source.Length;i++)
            {
                var from = new Vector2(192+192*source[i],112);
                var to = new Vector2(192+192*i,253);
                await Pointer(from,false);
                await Pointer(from,true);
                await Pointer(Vector2.Lerp(from,to,.4f),true);
                await Pointer(to,true);
                await Pointer(to,false);
            }
            await Click("Primary action");
            await Wait(() => Object.FindAnyObjectByType<RecordedTransmitter>().IsPlaying, "original recording playing");
            await Wait(() => Label("Live feedback").Contains("Press Stop"), "playback reaches Stop authorization", 45);
            await Click("Primary action");
        }

        static T Field<T>(object source,string name) => (T)source.GetType()
            .GetField(name,BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance).GetValue(source);
        static ArcadeBoard Board() => GameObject.Find("Gameplay board").GetComponent<ArcadeBoard>();
        static string Label(string name) => GameObject.Find(name)?.GetComponent<Text>()?.text ?? "";
        static Button Find(string name) => GameObject.Find(name)?.GetComponent<Button>();

        async Awaitable Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
        }

        async Awaitable Point(Vector2 point)
        {
            await Pointer(point,false);
            await Pointer(point,true);
            await Pointer(point,false);
        }

        async Awaitable Pointer(Vector2 point, bool held)
        {
            var rect = Board().rectTransform;
            var world = rect.TransformPoint(rect.rect.min + rect.rect.size * (point / ArcadeBoard.Size));
            await MouseAt(RectTransformUtility.WorldToScreenPoint(null,world),held);
        }

        async Awaitable Click(string name)
        {
            await Wait(() => Find(name), name + " button");
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)Find(name).transform;
            var screen = RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            await MouseAt(screen,false);
            await MouseAt(screen,true);
            await MouseAt(screen,false);
        }

        async Awaitable MouseAt(Vector2 position,bool held)
        {
            var state = new MouseState { position = position };
            InputSystem.QueueStateEvent(mouse,held ? state.WithButton(MouseButton.Left) : state);
            double end = Time.realtimeSinceStartupAsDouble + .04;
            do { await Awaitable.NextFrameAsync(); }
            while (Time.realtimeSinceStartupAsDouble < end);
        }

        static async Awaitable Wait(Func<bool> condition,string description,float limit = 7)
        {
            double until = Time.realtimeSinceStartupAsDouble + limit;
            while (!condition() && Time.realtimeSinceStartupAsDouble < until) await Awaitable.NextFrameAsync();
            Check(condition(),description);
        }

        static void Check(bool passed,string description)
        {
            if (!passed) throw new InvalidOperationException("MINIGAME FAILED " + description);
            Debug.Log("MINIGAME PASS " + description);
        }

        static async void Film(string game, Func<bool> running)
        {
            string folder = Path.Combine(evidence,"film",game);
            Directory.CreateDirectory(folder);
            int frame = 0;
            while (running())
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"{frame++:D5}.png"));
                await Awaitable.WaitForSecondsAsync(.125f);
            }
        }

        static async Awaitable Capture(string name)
        {
            if (string.IsNullOrEmpty(evidence)) return;
            ScreenCapture.CaptureScreenshot(Path.Combine(evidence,name+".png"));
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
        }
    }
}
