"""Adapt the disposable normal-input driver to operate the device panels."""

from pathlib import Path
import subprocess
import sys

root = Path(__file__).resolve().parents[3]
project = Path(sys.argv[1]).resolve()
subprocess.run(
    [sys.executable, str(root / "tools/living-environment/qa/stage.py"), str(project)],
    check=True,
)
driver = project / "Assets/_Project/Scripts/Core/NativeCampaignQa.cs"
source = driver.read_text()


def replace(original, replacement):
    global source
    if source.count(original) != 1:
        raise ValueError(f"Unexpected input driver near {original[:60]!r}")
    source = source.replace(original, replacement, 1)


replace(
    """                    await Interact(Control("Read storage tag"));
                    await Interact(Control("Test shackle"));
                    foreach (var (digit, index) in new[] { 1, 7, 4, 6 }.Select((value, index) => (value, index)))
                        for (int turn = 0; turn < digit; turn++) await Interact(Control($"Dial {index + 1}"));
                    await Interact(Control("Test shackle"));""",
    """                    await Interact(Control("Read storage tag"), keepPanel: true);
                    await DeviceButton("Read service tag");
                    var wheels = GameObject.Find("Device controls").transform;
                    foreach (var (digit, index) in new[] { 1, 7, 4, 6 }.Select((value, index) => (value, index)))
                    {
                        var wheel = wheels.GetChild(index).GetComponent<Button>();
                        var number = wheel.GetComponentInChildren<Text>();
                        for (int attempt = 0; number.text != digit.ToString() && attempt < 12; attempt++)
                        {
                            await Click(wheel);
                            await Awaitable.WaitForSecondsAsync(.13f);
                        }
                        Require(number.text == digit.ToString(), $"reserve wheel {index+1} reaches the clue digit");
                    }
                    await DeviceButton("Test shackle");
                    await Until(() => !DevicePopup.IsOpen, "reserve panel restores movement");""",
)
replace(
    '                Capture("real-act4-radio");',
    """                Capture("real-act4-radio");
                await Until(() => !DevicePopup.IsOpen, "radio panel restores movement");""",
)
replace(
    "        static async Awaitable Interact(MonoBehaviour target, float hold = .14f)",
    "        static async Awaitable Interact(MonoBehaviour target, float hold = .14f, bool keepPanel = false)",
)
replace(
    """            await Tap(Key.E, hold);
            Debug.Log($"PHASE7 USED {target.name} at {Player.transform.position:F2}");""",
    """            var panel = DeviceSession.From(target as IInteractable);
            await Tap(Key.E, panel == null ? hold : .12f);
            if (panel != null)
            {
                await Until(() => DevicePopup.IsOpen, $"normal Interact opens {panel.Kind}");
                if (!keepPanel) await OperatePanel(panel, hold);
            }
            Debug.Log($"PHASE7 USED {target.name} at {Player.transform.position:F2}");""",
)
replace(
    "        static bool TryFocus(MonoBehaviour target, out Vector3 look)",
    """        static async Awaitable DeviceButton(string button)
        {
            var control = GameObject.Find("Device controls")?.transform.Find(button)?.GetComponent<Button>();
            Require(control, $"device action exists: {button}");
            await Click(control);
            await Awaitable.WaitForSecondsAsync(.10f);
        }

        static async Awaitable CloseCrankPanel()
        {
            if (!DevicePopup.IsOpen) return;
            await Tap(Key.Escape);
            await Until(() => !DevicePopup.IsOpen, "normal Cancel releases the crank panel");
        }

        static async Awaitable OperatePanel(DeviceSession panel, float hold)
        {
            switch (panel.Kind)
            {
                case DeviceKind.Fuse:
                    Capture("campaign-fuse-panel");
                    string film = Environment.GetEnvironmentVariable("LIGHTHOUSE_SHOWCASE_CAMPAIGN_VIDEO");
                    if (!string.IsNullOrEmpty(film)) RecordFuseFrames(film);
                    foreach (string control in new[] {"Slot C", "Collect the spare", "Slot C", "Switch A", "Switch B", "Switch C"})
                        await DeviceButton(control);
                    break;
                case DeviceKind.Tape:
                    Capture("campaign-tape-panel");
                    await DeviceButton("Stop");
                    break;
                case DeviceKind.Generator:
                    await DeviceButton("Operate starter");
                    break;
                case DeviceKind.Fuel:
                case DeviceKind.Key:
                    Capture(panel.Kind == DeviceKind.Fuel ? "campaign-fuel-panel" : "campaign-key-panel");
                    await Tap(Key.E, hold);
                    break;
                case DeviceKind.Dynamo:
                    Capture("campaign-crank-panel");
                    await Tap(Key.E, hold);
                    await CloseCrankPanel();
                    return;
                default:
                    return;
            }
            await Until(() => !DevicePopup.IsOpen, $"normal completion closes {panel.Kind}", 8);
        }

        static bool TryFocus(MonoBehaviour target, out Vector3 look)""",
)
replace(
    """            await Aim(point);
            float start = Time.realtimeSinceStartup;
            float report = start;""",
    """            await Aim(point);
            await Interact(dynamo,.12f, keepPanel: true);
            Capture("campaign-active-dynamo");
            float start = Time.time;
            float report = Time.realtimeSinceStartup;""",
)
replace("Time.realtimeSinceStartup - start < allowed)", "Time.time - start < allowed)")
replace(
    """                        await Interact(cover);
                        await Until(() => cover.Occupied, "Daniel hides on the lantern level");""",
    """                        await CloseCrankPanel();
                        await Interact(cover);
                        await Until(() => cover.Occupied, "Daniel hides on the lantern level");""",
)
replace(
    """                        await Aim(point);
                    }
                }
                if (working &&""",
    """                        await Aim(point);
                        await Interact(dynamo,.12f, keepPanel: true);
                    }
                }
                if (working &&""",
)
replace(
    """                    if (finale)
                    {
                        if (!TryFocus""",
    """                    if (finale && !DevicePopup.IsOpen)
                    {
                        if (!TryFocus""",
)
replace(
    "            Require(!Caught() && (SceneManager.GetActiveScene().name != act || complete()),",
    """            await CloseCrankPanel();
            Require(!Caught() && (SceneManager.GetActiveScene().name != act || complete()),""",
)

replace(
    "                await ActOne();\n                await ActTwo();",
    """                await ActOne();
                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_SHOWCASE_STOP_AFTER_FUSE") == "1") return;
                await ActTwo();""",
)
replace(
    '            Require(Object.FindAnyObjectByType<LampController>().CircuitReady,"Act 1 auxiliary circuit commits through the lamp");',
    """            Require(Object.FindAnyObjectByType<LampController>().CircuitReady,"Act 1 auxiliary circuit commits through the lamp");
            if (Environment.GetEnvironmentVariable("LIGHTHOUSE_SHOWCASE_STOP_AFTER_FUSE") == "1") return;""",
)
replace(
    "        static void Capture(string name)",
    """        static async void RecordFuseFrames(string folder)
        {
            System.IO.Directory.CreateDirectory(folder);
            double start = Time.realtimeSinceStartupAsDouble;
            int index = 0;
            while (DevicePopup.IsOpen)
            {
                string name = FormattableString.Invariant($"{index++:D4}-{Time.realtimeSinceStartupAsDouble-start:F3}.png");
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,name));
                await Awaitable.WaitForSecondsAsync(.10f);
            }
        }

        static void Capture(string name)""",
)
replace('triangles,gc_bytes"', 'triangles,gc_bytes,device"')
replace(
    '{currentAllocated-previousAllocated}"',
    '{currentAllocated-previousAllocated},{DevicePopup.IsOpen}"',
)
driver.write_text(source)
