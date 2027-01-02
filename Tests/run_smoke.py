"""Run the Unity camp regression in a disposable project copy."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]


def main():
    version = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
    default = Path(os.environ.get("ProgramFiles", "C:/Program Files")) / "Unity/Hub/Editor" / version / "Editor/Unity.exe"
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity", type=Path, default=os.environ.get("UNITY_EDITOR", default))
    editor = parser.parse_args().unity.resolve()
    if not editor.is_file():
        parser.error(f"Unity {version} missing at {editor}. Set --unity to the editor executable.")
    logs = ROOT / "Logs"
    logs.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="CampSmoke-") as tmp:
        project = Path(tmp)
        log = logs / (project.name + ".log")
        print(f"Log: {log}", flush=True)
        for folder in ("Assets", "Packages", "ProjectSettings"):
            shutil.copytree(ROOT / folder, project / folder)
        shutil.copy2(ROOT / "Tests/CampSmoke.cs", project / "Assets/Editor/CampSmoke.cs")
        shutil.copy2(ROOT / "Tests/HarvestCases.cs", project / "Assets/Editor/HarvestCases.cs")
        shutil.copy2(ROOT / "Prototypes/harvest.csv", project / "harvest.csv")
        shutil.copy2(ROOT / "Tests/SaveCases.cs", project / "Assets/Editor/SaveCases.cs")
        shutil.copy2(ROOT / "Tests/HousingCases.cs", project / "Assets/Editor/HousingCases.cs")
        graphics = ["-force-d3d11"] if os.name == "nt" else []
        try:
            result = subprocess.run([str(editor), "-batchmode", *graphics, "-projectPath", str(project),
                                     "-executeMethod", "CampSmoke.Run", "-logFile", str(log)],
                                    timeout=1200, check=False)
        except subprocess.TimeoutExpired:
            raise SystemExit("FAIL: Unity timeout after 20 minutes")
        lines = log.read_text(encoding="utf-8", errors="replace").splitlines() if log.exists() else []
        checks = [line.strip() for line in lines if line.startswith("PASS ")]
        if (result.returncode or len(checks) != 45 or
                checks[0] != "PASS harvest 31 rows and concurrent jobs" or checks[-1] != "PASS grass cleared"):
            raise SystemExit(f"FAIL: exit={result.returncode}, check log for harvest and camp checks")
        print("PASS: camp regression")


if __name__ == "__main__":
    main()
