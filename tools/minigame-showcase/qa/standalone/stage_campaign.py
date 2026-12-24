"""Stage the normal-input campaign driver with shared mini-game input routines."""
from pathlib import Path
import shutil
import subprocess
import sys

here = Path(__file__).resolve().parent
root = here.parents[3]
project = Path(sys.argv[1]).resolve()
if project == root or not (project / "ProjectSettings/ProjectSettings.asset").exists():
    raise ValueError("Use a disposable Unity project")

subprocess.run([sys.executable, str(root / "tools/living-environment/qa/stage.py"), str(project)], check=True)
core = project / "Assets/_Project/Scripts/Core"
driver = core / "NativeCampaignQa.cs"
source = driver.read_text()
shutil.copy2(here / "StandaloneMiniGameInputQa.cs", core)

def replace(old, new):
    global source
    if source.count(old) != 1:
        raise ValueError(f"Unexpected input driver near {old[:65]!r}")
    source = source.replace(old, new, 1)

def section(begin, end, replacement):
    global source
    first = source.index(begin)
    last = source.index(end, first)
    source = source[:first] + replacement + source[last:]

replace(
    '            await Interact(shed);\n            await Until(() => shed.IsOpen && Mathf.Abs(shed.SwingAngle) > 55f, "boat shed entrance opens");',
    '            await WalkTo(new Vector3(4.32f, .23f, -11.61f));\n'
    '            if (!shed.IsOpen) await Interact(shed);\n'
    '            await Until(() => shed.IsOpen && Mathf.Abs(shed.SwingAngle) > 55f, "boat shed entrance opens");',
)
section(
    '                    await Interact(Control("Read storage tag"));',
    '\n                }',
    '                    await Interact(Control("Read storage tag"));',
)
section(
    '                await Interact(radio);',
    '                Capture("real-act4-radio");',
    '''                if (!radio.SignalLocated) await Interact(radio);
                Require(radio.SignalLocated, "Signal Escape locates the authored cellar signal");
''',
)
replace(
    '            await Tap(Key.E, hold);\n            Debug.Log($"PHASE7 USED',
    '''            var session = DeviceSession.From(target as IInteractable);
            if (session != null && session.Kind != DeviceKind.Key)
            {
                await Tap(Key.E, .12f);
                await Until(() => MiniGameScreen.IsOpen, $"world Interact opens {session.Kind}", 4f);
                var input = new StandaloneMiniGameInputQa(keyboard,mouse);
                if (session.Kind == DeviceKind.Dynamo)
                {
                    await StartPowerRush();
                    Keys(Key.E);
                    await Awaitable.WaitForSecondsAsync(hold);
                    Keys();
                    await ClosePowerRush();
                }
                else await input.Solve(session.Kind, continueAfter: true);
            }
            else if (session?.Kind == DeviceKind.Key)
            {
                await Tap(Key.E, .12f);
                await Until(() => DevicePopup.IsOpen, "world Interact opens the physical key", 4);
                await Tap(Key.E, hold);
                await Until(() => !DevicePopup.IsOpen, "physical key turn restores input", 4);
            }
            else await Tap(Key.E, hold);
            Debug.Log($"PHASE7 USED''',
)
replace(
    '        static async Awaitable DriveCrank(',
    '''        static async Awaitable StartPowerRush()
        {
            await Until(() => GameObject.Find("Primary action"), "Power Rush instructions appear", 3);
            var button = GameObject.Find("Primary action").GetComponent<Button>();
            var screen = Object.FindAnyObjectByType<MiniGameScreen>();
            await Until(() => screen && screen.Session.Phase is DevicePhase.Ready or DevicePhase.Playing,
                "Power Rush accepts input", 4);
            for (int attempt = 0; attempt < 3 && screen && screen.Session.Phase == DevicePhase.Ready; attempt++)
            {
                await Click(button);
                await Awaitable.WaitForSecondsAsync(.25f);
            }
            await Until(() => screen && screen.Session.Phase == DevicePhase.Playing,
                "Power Rush started before holding Interact", 3);
        }

        static async Awaitable ClosePowerRush()
        {
            Keys();
            if (!MiniGameScreen.IsOpen) return;
            await Tap(Key.Escape);
            await Until(() => !MiniGameScreen.IsOpen, "Escape restores first-person control", 3);
        }

        static async Awaitable DriveCrank(''',
)
replace(
    '''                        tookCover = true;
                        var cover''',
    '''                        tookCover = true;
                        await ClosePowerRush();
                        var cover''',
)
replace(
    '''                    if (finale)
                    {
                        if (!TryFocus(dynamo''',
    '''                    if (!MiniGameScreen.IsOpen)
                    {
                        if (!TryFocus(dynamo''',
)
replace(
    '''                    Keys(Key.E);
                    working = true;''',
    '''                    if (!MiniGameScreen.IsOpen)
                    {
                        await Tap(Key.E, .11f);
                        await StartPowerRush();
                    }
                    Keys(Key.E);
                    working = true;''',
)
replace(
    '''            Keys();
            Require(!Caught() && (SceneManager.GetActiveScene().name != act || complete()),''',
    '''            await ClosePowerRush();
            Require(!Caught() && (SceneManager.GetActiveScene().name != act || complete()),''',
)
replace(
    '            GameEvents.ObjectiveChanged += Goal;',
    '''            GameEvents.ObjectiveChanged += Goal;
            GameEvents.MiniGameLifecycle += result =>
                Debug.Log($"MINIGAME CAMPAIGN {result.gameId} {result.outcome} score={result.score} time={result.durationSeconds:F2}");''',
)
replace(
    """            await Until(() => generator && generator.Prompt == "Try generator restart", "the authored storm stops the generator", 40);""",
    """            await Until(() => generator && generator.Prompt == "Try generator restart", "the authored storm stops the generator", 40);
            if (Environment.GetEnvironmentVariable("LIGHTHOUSE_STANDALONE_GENERATOR") == "1" && !generator.RestartAttempted)
            {
                await Interact(generator);
                Require(generator.RestartAttempted && generator.IsDead && Committed("A3-B05"),
                    "Gear Factory submits only the canonical flooded restart");
            }""",
)
replace(
    '                string replay = Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8B_REPLAY");',
    """                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_STANDALONE_CONTINUE") == "1")
                {
                    await Click(Object.FindObjectsByType<Button>().First(b => b.name == "CONTINUE"));
                    await Until(() => SceneManager.GetActiveScene().name != "MainMenu" && Player && Player.MovementEnabled,
                        "normal Continue loads an earned checkpoint", 35);
                    string resumed = SceneManager.GetActiveScene().name;
                    if (resumed == "Act1") await ActOne();
                    if (resumed is "Act1" or "Act2") await ActTwo();
                    if (resumed is "Act1" or "Act2" or "Act3") await ActThreeWithRetry();
                    if (resumed != "Act5") await ActFourWithRetry();
                    await ActFive();
                    return;
                }
                string replay = Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8B_REPLAY");""",
)
replace(
    '        static async Awaitable Click(Button button)',
    '''        static async Awaitable MenuClick(string name)
        {
            await Until(() => GameObject.Find(name)?.GetComponent<Button>() is { } target && target.IsInteractable(), name, 25);
            await Awaitable.WaitForSecondsAsync(.55f);
            await Click(GameObject.Find(name).GetComponent<Button>());
            await Awaitable.WaitForSecondsAsync(.45f);
        }

        static async Awaitable Click(Button button)''',
)
replace(
    '                var save = Object.FindAnyObjectByType<SaveSystem>();',
    '''                if (!KeeperProfile.Ready) await MenuClick("PLAY OFFLINE");
                var save = Object.FindAnyObjectByType<SaveSystem>();''',
)
section(
    '                var button = Object.FindObjectsByType<Button>().First(b => (b.name == "NEW GAME"',
    '                await Until(() => SceneManager.GetActiveScene().name == "Act1"',
    '''                await MenuClick("NEW GAME");
                await MenuClick("Primary action");
                await MenuClick("Choose Story");
                await MenuClick("Primary action");
                if (GameObject.Find("Skip intro")) await MenuClick("Skip intro");
''',
)
replace(
    '            await Interact(Object.FindAnyObjectByType<LanternInteract>(), 3.4f);',
    '''            var lamp = Object.FindAnyObjectByType<LampController>();
            float expected = Mathf.Min(lamp.FuelCapacity, lamp.CurrentFuel + inlet.FuelRemaining);
            // The return wall blocks the baked diagonal. Walk through the open cottage and gate.
            await WalkTo(new Vector3(-7.14f, .23f, -10.24f));
            await WalkTo(new Vector3(-8.13f, .23f, -7.77f));
            await WalkTo(new Vector3(-6.42f, .23f, -4.43f));
            await Interact(inlet);
            await Until(() => !MiniGameScreen.IsOpen && !Player.InteractionBlocked, "Fuel Flow releases input");
            Require(Mathf.Abs(lamp.CurrentFuel - expected) < .01f && lamp.CurrentState == LampState.Unlit &&
                !Player.GetComponent<Inventory>().Contains("FuelCan") && !inlet.Pouring && !inlet.RequiresHold &&
                inlet.Prompt == "Light lamp" && !Beats.Contains("A1-B06"), "transfer leaves a distinct ignition action");
            await Interact(inlet);''',
)

replace(
    '        static readonly HashSet<string> Beats = new();',
    '        static readonly List<string> Beats = new();',
)
replace(
    '            Capture("continuous-act2-entry");',
    '''            var actTwoEntry = Object.FindAnyObjectByType<SaveSystem>().Data.mission;
            Require(Beats.Count(id => id == "A1-B06") == 1 && actTwoEntry.flags.Count(id => id == "A1-B06") == 1 &&
                actTwoEntry.ignited && Mathf.Abs(actTwoEntry.fuel - expected) < .01f, "single First Light and measured entry fuel");
            Capture("continuous-act2-entry");''',
)
# Retry can roll back a ledger read that was observed but never checkpointed.
# Keep the append-only beat trace for diagnostics, not Act 4 gate decisions.
replace(
    '            Beats.Contains(id) || Object.FindAnyObjectByType<SaveSystem>().Data.flags.Contains(id);',
    """            id.StartsWith("A4-") && SceneManager.GetActiveScene().name == "Act4"
                ? Object.FindAnyObjectByType<StoryDirector>() is { } story && story.HasCompleted(id)
                : Beats.Contains(id) || Object.FindAnyObjectByType<SaveSystem>().Data.flags.Contains(id);""",
)
replace(
    '                Require(reader.IsOpen, "the physical ledger opens");',
    '                await Until(() => reader.IsOpen, "the physical ledger opens", 6);',
)
# Measure modal samples on the real campaign route, using the same frame probe.
source = source.replace('gc_bytes"', 'gc_bytes,mini_game_open"')
source = source.replace('currentAllocated-previousAllocated}"', 'currentAllocated-previousAllocated},{MiniGameScreen.IsOpen}"')
driver.write_text(source)
