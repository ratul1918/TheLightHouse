"""Install chart checks in an isolated copy of the existing native campaign QA harness."""
from pathlib import Path
import sys
import shutil
import subprocess
import tempfile

root = Path(__file__).resolve().parents[3]
project = Path(sys.argv[1]).resolve()
if project == root or not (project / "ProjectSettings").is_dir():
    raise ValueError("An isolated Unity project is required")
scripts = project / "Assets/_Project/Scripts/Core"
source = (root / "docs/reference-previews/phase8b-final-performance/harness/NativeCampaignQa.cs").read_text()
# Keep the Phase 8C focus recovery and low-overhead campaign sampling.
with tempfile.TemporaryDirectory() as folder:
    driver = Path(folder) / "NativeCampaignQa.cs"
    driver.write_text(source)
    changes = root / "docs/reference-previews/phase8c-frame-stability/harness/native-driver.patch"
    subprocess.run(["patch", "-s", str(driver), "-i", str(changes)], check=True)
    source = driver.read_text()
# Gameplay waits consume simulation time. A stalled render frame can exceed a wall-clock deadline.
source = source.replace("float deadline = Time.realtimeSinceStartup + seconds;", "float deadline = Time.time + seconds;")
source = source.replace("while (!ready() && Time.realtimeSinceStartup < deadline)", "while (!ready() && Time.time < deadline)")
source = source.replace('Capture("continuous-dock");', 'Capture("continuous-dock");\n                await ChartAcceptance.DockChecks(keyboard);')
start = source.index('            await Interact(Control("Fuse box latch"))')
end = source.index('            var shed =', start)
source = source[:start] + '''            var inlet=Object.FindAnyObjectByType<LanternInteract>();
            await Interact(inlet,5f);
            Require(Object.FindAnyObjectByType<LampController>().CircuitReady,"Act 1 auxiliary circuit commits through the lamp");
''' + source[end:]
# Approach the keyway from the landing where the real door is visible past the jamb.
source = source.replace("await Interact(room, 1.35f);", "await WalkTo(new Vector3(-3.94f,6.14f,1.13f));\n                await Interact(room, 1.35f);")
(scripts / "NativeCampaignQa.cs").write_text(source)
shutil.copy2(Path(__file__).with_name("ChartAcceptance.cs"), scripts)
