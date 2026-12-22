"""Verify and publish the three chapter runs from the release candidate."""
import argparse
import csv
import importlib.util
import json
import re
import zipfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path


HERE = Path(__file__).resolve().parent
WORK = Path("E:/HOTR_BuildTemp/PlayerPass151_300")
RUNS = {4: WORK / "Release421Screen4", 5: WORK / "Release421Screen5", 6: WORK / "Release421Live"}
BASE = HERE.parents[1] / "PlayerPass151_300/Gameplay/publish.py"
spec = importlib.util.spec_from_file_location("live_screen_evidence", BASE)
screens = importlib.util.module_from_spec(spec)
spec.loader.exec_module(screens)
screens.HERE = HERE


def load(path):
    return json.loads(path.read_bytes())


def save(path, data):
    path.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")


def run_rows(complete):
    rows = []
    provenance = {}
    for chapter, directory in RUNS.items():
        log_path = directory / "Unity.log"
        log = log_path.read_text(encoding="utf-8", errors="replace")
        observed = {int(n) for n in re.findall(r"^LIVE_PLAYER_LEVEL (\d+) .* errors=0\s*$", log, re.M)}
        first = 50 * (chapter - 1) + 1
        expected = set(range(first, first + 50))
        if complete:
            assert expected <= observed, (chapter, sorted(expected - observed))
        for n in sorted(observed & expected):
            path = directory / f"Level{n}.json"
            row = load(path)
            screens.validate(row)
            rows.append((directory, path, row))
        provenance[directory.name] = {"firstLevel": first, "lastLevel": first + 49,
                                      "completedInRange": len(observed & expected),
                                      "unityLogSHA256": screens.digest(log_path),
                                      "sourceInputs": load(directory / "SourceInputs.json")}
    return rows, provenance


def render_row(item):
    directory, _, row = item
    return screens.build_level_frames(directory, row["level"], bool(row["normalSpeedPhase"]))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--prepare", action="store_true", help="Convert only the available, completed attempts")
    parser.add_argument("--check", action="store_true", help="Verify the published records and files")
    args = parser.parse_args()
    if args.check:
        screens.main()
        return
    rows, provenance = run_rows(complete=not args.prepare)
    (HERE / "Screens").mkdir(exist_ok=True)
    with ThreadPoolExecutor(4) as executor:
        frames = list(executor.map(render_row, rows))
    if args.prepare:
        print(f"Prepared {len(rows)} gameplay attempts.")
        return
    assert len(rows) == 150
    report_rows = []
    archive = HERE / "Attempts.zip"
    with zipfile.ZipFile(archive, "w", compression=zipfile.ZIP_DEFLATED) as gestures:
        for (directory, path, row), pictures in zip(rows, frames):
            gestures.write(path, path.name)
            report_rows.append({k: v for k, v in row.items() if k != "inputs"} |
                               {"run": directory.name, "frames": pictures})
    witnesses = []
    directory = RUNS[6]
    log = (directory / "Unity.log").read_text(encoding="utf-8", errors="replace")
    for n, stages in [(269, ["Opening", "Terminal", "Result"]), (282, ["Before", "Merge", "After", "Result"])]:
        assert f"LIVE_PLAYER_WITNESS{n}_OK" in log
        row = load(directory / f"Witness{n}.json")
        row["run"] = directory.name
        row["frames"] = {stage: screens.frame_receipt(directory / f"Witness{n}-{stage}.png",
                               HERE / f"Screens/Witness{n}-{stage}.webp") for stage in stages}
        witnesses.append(row)
    parity = WORK / "Release421Parity"
    proof = load(parity / "ModelParity.json")
    assert proof["terminalFingerprints"] == [r["terminalFingerprint"] for r in report_rows]
    assert proof["levels"] == len(rows) and proof["actions"] == sum(r["accepted"] for r in report_rows)
    assert f'LIVE_PLAYER_MODEL_PARITY_OK {proof["levels"]} boards {proof["actions"]} moves' in (
        parity / "Unity.log").read_text(encoding="utf-8", errors="replace")
    report = {"engine": "Unity 2022.3.62f3", "policy": "Forward-only visible moves and first-visit gesture guides",
              "runs": provenance, "attemptArchiveSHA256": screens.digest(archive), "additionalWitnesses": witnesses,
              "levels": report_rows, "finalModelParity": {**proof, "unityLogSHA256": screens.digest(parity / "Unity.log"),
                                                         "sourceInputs": load(parity / "SourceInputs.json")}}
    save(HERE / "Results.json", report)
    (HERE / "Gallery.html").write_text(screens.gallery(report_rows, witnesses), encoding="utf-8", newline="\n")
    with (HERE / "PerLevel.csv").open("w", encoding="utf-8", newline="") as out:
        keys = ["level", "budget", "status", "accepted", "movesLeft", "hudChecks", "rendererChecks", "terminalFingerprint"]
        writer = csv.DictWriter(out, keys, extrasaction="ignore")
        writer.writeheader()
        writer.writerows(report_rows)
    print(f"Published {len(rows)} rendered attempts, {proof['actions']} gestures and {len(witnesses)} extra witnesses.")


if __name__ == "__main__":
    main()
