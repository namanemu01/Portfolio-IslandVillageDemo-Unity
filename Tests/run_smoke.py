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
        graphics = ["-force-d3d11"] if os.name == "nt" else []
        try:
            result = subprocess.run([str(editor), "-batchmode", *graphics, "-projectPath", str(project),
                                     "-executeMethod", "CampSmoke.Run", "-logFile", str(log)],
                                    timeout=1200, check=False)
        except subprocess.TimeoutExpired:
            raise SystemExit("FAIL: Unity timeout after 20 minutes")
        if result.returncode or not log.exists() or "PASS fifth cut" not in log.read_text(encoding="utf-8", errors="replace"):
            raise SystemExit(f"FAIL: exit={result.returncode}, check log for PASS fifth cut")
        print("PASS: camp regression")


if __name__ == "__main__":
    main()
