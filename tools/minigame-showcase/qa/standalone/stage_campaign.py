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
            if (button.GetComponentInChildren<Text>().text == "Start") await Click(button);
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
# Measure modal samples on the real campaign route, using the same frame probe.
source = source.replace('gc_bytes"', 'gc_bytes,mini_game_open"')
source = source.replace('currentAllocated-previousAllocated}"', 'currentAllocated-previousAllocated},{MiniGameScreen.IsOpen}"')
driver.write_text(source)
