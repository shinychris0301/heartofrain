"""Recheck levels 1–150 in an isolated, previously staged native model project on E:."""

import argparse
import json
import os
from pathlib import Path
import shutil
import subprocess
import zipfile


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
CAMPAIGN = ROOT / "Verification/Campaign"
EDITOR = Path("C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe")


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def stage_candidates(work, archive_path):
    dest = work / "Inputs"
    dest.mkdir(parents=True, exist_ok=True)
    if archive_path:
        with zipfile.ZipFile(archive_path) as bundle:
            for number in range(1,151):
                name=f"Level{number:03d}.json"
                route=json.loads(bundle.read(name))
                (dest/name).write_text(json.dumps({"routes":[route]}), encoding="utf-8")
        return
    groups = {number: [] for number in range(1, 151)}
    diagnostics = ROOT / "Verification/Evidence/SeekerTargetPriority/Final/Campaign/NativePlayerDiagnostics.json"
    for level in read(diagnostics)["levels"]:
        for key, trial in [("clear", level["clear"]), ("previousRoute", level["previousRoute"]),
                           *(("visibleTrials", trial) for trial in level["trials"])]:
            if trial["status"] == "Won" and trial["path"]:
                groups[level["level"]].append(dict(source=f"{diagnostics.relative_to(ROOT).as_posix()}#{key}",
                                                  seed=trial["seed"], actions=trial["path"]))
    def add(path, route):
        if route["level"] in groups and route.get("expectedStatus", "Won") == "Won" and route.get("actions"):
            groups[route["level"]].append(dict(source=path.relative_to(ROOT).as_posix(), seed=route["seed"], actions=route["actions"]))
    archive = CAMPAIGN / "Chapter2Draft/CheckedReplays.json"
    for route in read(archive)["runs"]:
        add(archive, route)
    for number in range(101, 151):
        archive = CAMPAIGN / f"Chapter3/Replays/Level{number}.json"
        add(archive, read(archive))
    alternatives = list((CAMPAIGN / "Chapter2Draft").glob("Level*DeviceReview/Native/CurrentReplays.json"))
    alternatives.extend((CAMPAIGN / "Chapter2Reference").glob("Level*Review/Native/CurrentReplays.json"))
    for archive in sorted(alternatives):
        for route in read(archive).get("runs", []):
            add(archive, route)
    archive = CAMPAIGN / "Chapter2Reference/LateModelReview/Replays.json"
    for route in read(archive)["runs"]:
        add(archive, route)
    for archive in sorted((CAMPAIGN / "Chapter3/PlayerReview/Build378Routes").glob("Level*.json")):
        add(archive, read(archive))
    for number, routes in groups.items():
        if not routes:
            raise ValueError(f"No winning input for {number}")
        (dest / f"Level{number:03d}.json").write_text(json.dumps({"routes": routes}), encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--model", default="E:/HOTR_BuildTemp/Chapter6ReelRoutes/Model", type=Path)
    parser.add_argument("--work", default="E:/HOTR_BuildTemp/CampaignPlayerPass300/Routes001_150", type=Path)
    parser.add_argument("--repair-ms", default=0, type=int)
    parser.add_argument("--check-archive", type=Path, help="Replay the 150 published winning inputs instead of their historical candidates")
    args = parser.parse_args()
    if any(p.resolve().drive.upper() != "E:" for p in (args.model, args.work)) or args.model.resolve() == (ROOT/"Unity").resolve():
        raise ValueError("An isolated E: project and output are required")
    if not (args.model/"ProjectSettings/ProjectVersion.txt").is_file() or (args.model/"Temp/UnityLockfile").exists():
        raise ValueError("Use a closed staged model project")
    stage_candidates(args.work, args.check_archive)
    game = Path("Assets/HeartOfTheRain")
    synced = subprocess.run(["robocopy", str(ROOT/"Unity/Assets"), str(args.model/"Assets"),
                             "*.cs", "*.cs.meta", "*.asmdef", "*.asmdef.meta", "*.asmref", "*.dll",
                             "/S", "/NFL", "/NDL", "/NJH", "/NJS", "/NP"], check=False)
    if synced.returncode >= 8:
        raise OSError("Unable to stage current model")
    for definition in (ROOT/"Unity"/game/"M47/Data/Levels").glob("C0[123]_L*.json*"):
        shutil.copy2(definition, args.model/game/"M47/Data/Levels")
    shutil.copy2(HERE/"FirstHalfRouteCheck.cs", args.model/game/"Verification/Editor")
    temp = args.work/"Temp"
    temp.mkdir(exist_ok=True)
    env = dict(os.environ, HOTR_FIRST_HALF_ROUTES=str(args.work), HOTR_FIRST_HALF_REPAIR_MS=str(args.repair_ms),
               TEMP=str(temp), TMP=str(temp), TMPDIR=str(temp), UPM_CACHE_ROOT="E:/HOTR_BuildTemp/Chapter5Campaign/UPM")
    startup = subprocess.STARTUPINFO()
    startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
    result = subprocess.run([str(EDITOR), "-batchmode", "-nographics", "-projectPath", str(args.model),
                             "-logFile", str(args.work/f"Unity-{args.repair_ms}.log"), "-executeMethod",
                             "HeartOfTheRain.Verification.FirstHalfRouteCheck.Run"], env=env, startupinfo=startup)
    return result.returncode


if __name__ == "__main__":
    raise SystemExit(main())
