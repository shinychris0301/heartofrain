"""Run the Level 3 native Unity cascade diagnostic with all outputs on E:."""

from __future__ import annotations

import json
import os
from pathlib import Path
import subprocess


ROOT = Path(__file__).resolve().parents[3]
PROJECT = ROOT / "Unity"
OUTPUT = ROOT / "Verification/Evidence/Review252"
TEMP = ROOT / ".verification-cache/MatchExact252/Temp"
EDITOR = Path(r"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe")


def main() -> int:
    if any(path.drive.upper() != "E:" for path in (ROOT, PROJECT, OUTPUT, TEMP)):
        raise RuntimeError("Project, logs and temporary files must stay on E:")
    if not EDITOR.is_file():
        raise RuntimeError("Installed Unity 2022 editor is unavailable")
    OUTPUT.mkdir(parents=True, exist_ok=True)
    TEMP.mkdir(parents=True, exist_ok=True)
    report = OUTPUT / "CascadeNativeLocations.json"
    if report.exists():
        raise RuntimeError("Existing report would be overwritten")
    env = os.environ.copy()
    env.update({
        "HOTR_CASCADE252_OUTPUT": str(report),
        "TEMP": str(TEMP),
        "TMP": str(TEMP),
        "TMPDIR": str(TEMP),
    })
    completed = subprocess.run([
        str(EDITOR), "-batchmode", "-nographics", "-quit", "-projectPath", str(PROJECT),
        "-executeMethod", "HeartOfTheRain.Verification.ReferenceCascade252Verification.Run",
        "-logFile", str(OUTPUT / "CascadeUnity.log"),
    ], env=env, check=False)
    if completed.returncode or not report.is_file():
        raise RuntimeError(f"Native Unity diagnostic failed ({completed.returncode})")
    result = json.loads(report.read_text(encoding="utf-8-sig"))
    if result.get("status") != "PASS_REFERENCE_CASCADE252":
        raise RuntimeError(result.get("error", "Native Unity diagnostic failed"))
    print(f"PASS {result['samples']} seeds; range {result['minCrates']}–{result['maxCrates']}; "
          f"reference outcomes 28={result['at28']}, 35={result['at35']}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
