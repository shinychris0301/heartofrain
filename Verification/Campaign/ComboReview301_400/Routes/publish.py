"""Publish verified power-pair winning routes without including generated compiler artifacts."""
import csv
import hashlib
import json
import sys
from collections import Counter
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo


ROOT = Path(__file__).resolve().parents[4]
REPORT = Path(__file__).resolve().parent.parent
NAMES = {
    2: "Rocket + Bomb", 3: "Bomb + Bomb", 6: "Rocket + Rocket",
    8: "Rainbow Orb + Rocket", 9: "Rainbow Orb + Bomb", 10: "Rainbow Orb + Rainbow Orb",
    12: "Rain Seeker + Rocket", 13: "Rain Seeker + Bomb", 14: "Rain Seeker + Rain Seeker",
    15: "Rainbow Orb + Rain Seeker", 17: "Golden Seeker + Rocket", 18: "Golden Seeker + Bomb",
    19: "Golden Seeker + Rain Seeker", 20: "Golden Seeker + Rainbow Orb", 22: "Golden Seeker + Golden Seeker",
}


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def archive_entry(archive, name, data):
    archive.writestr(ZipInfo(name), data, compress_type=ZIP_DEFLATED, compresslevel=8)


def publish(folder):
    source = json.loads((folder / "RunSummary.json").read_bytes())
    assert [row["level"] for row in source] == list(range(301, 401))
    available = {stage["level"]: stage["runs"] for stage in source}
    trials = [record for stage in source for record in stage["runs"]]
    archive_path = REPORT / "WinningComboRoutes.zip"
    pair_counts = Counter()
    route_rows = []
    with ZipFile(archive_path.with_suffix(".tmp"), "w") as archive:
        for n in range(301, 401):
            route_path = folder / f"L{n}.json"
            w = json.loads(route_path.read_bytes())
            actions = w["actions"]
            pairs = w["combos"]
            assert w["level"] == n and w["startingPowers"] == [] and 0 < len(actions) <= w["budget"]
            assert w["comboCount"] == len(pairs) > 0 and not (n == 305 and not w["firstVisitGuideSatisfied"])
            assert all(a["after"] == b["before"] for a, b in zip(actions, actions[1:]))
            assert all(actions[p["turn"] - 1]["kind"] == "swap" and all(
                actions[p["turn"] - 1][k] == p[k] for k in ("ax","ay","bx","by")) for p in pairs)
            assert all(p.get("createdSeekers") == 5 for p in pairs if p["kind"] == 22)
            assert any(r["source"] == w["source"] and r["comboCount"] == w["comboCount"]
                       and r["seed"] == w["seed"] and r["actions"] == len(actions) for r in available[n])
            definition = ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{(n-1)//50+1:02d}_L{n}.json"
            assert digest(definition) == w["definitionSHA256"]
            assert [p["turn"] for p in pairs] == sorted(set(p["turn"] for p in pairs))
            counts = Counter(pair["kind"] for pair in pairs)
            pair_counts.update(counts)
            hits = sorted({family for pair in pairs for family in pair["directDamage"]})
            archive_entry(archive, route_path.name, route_path.read_bytes())
            route_rows.append(dict(level=n, refillSeed=w["seed"], moveBudget=w["budget"], movesUsed=len(actions),
                movesLeft=w["budget"]-len(actions), pairedSwaps=len(pairs),
                combinationMoves=" | ".join(f"{p['turn']} {NAMES[p['kind']]}" for p in pairs),
                directlyDamagedFamilies=" | ".join(hits), source=w["source"], definitionSHA256=w["definitionSHA256"]))
        assert set(pair_counts) == set(NAMES)
        archive_entry(archive, "AllReplayedRuns.json", (folder / "RunSummary.json").read_bytes())
        manifests = [ROOT / f"Verification/Campaign/Chapter{k}/WinningReplays.zip" for k in (7,8)]
        manifests += [ROOT / "Verification/Campaign/PlayerReview301_400/DifficultyTrials.zip"]
        build = folder.parent / "Compiled/bin/ReplayCombinations/release"
        manifest = {"modelAssemblySHA256": digest(build / "Assembly-CSharp.dll"),
                    "verifierAssemblySHA256": digest(build / "ReplayCombinations.dll"),
                    "inputs": {f.relative_to(ROOT).as_posix(): digest(f) for f in manifests}}
        archive_entry(archive, "SourceHashes.json", json.dumps(manifest, indent=2).encode())
    archive_path.with_suffix(".tmp").replace(archive_path)
    with (REPORT / "WinningComboRoutes.csv").open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=route_rows[0].keys(), lineterminator="\n")
        writer.writeheader()
        writer.writerows(route_rows)
    turns = sum(row["movesUsed"] for row in route_rows)
    summary = {
        "status": "Won", "stages": len(route_rows), "selectedInputs": turns, "selectedPairSwaps": sum(pair_counts.values()),
        "pairSwapsByKind": {NAMES[k]:pair_counts[k] for k in sorted(pair_counts)},
        "replayedWinningRoutes": len(trials), "replayedInputsWithCheckpointRestore": sum(r["actions"] for r in trials),
        "replayedRoutesContainingPairSwaps": sum(r["comboCount"] > 0 for r in trials),
        "replayedPairSwaps": sum(r["comboCount"] for r in trials), "archiveSHA256": digest(archive_path),
    }
    (REPORT / "WinningComboSummary.json").write_text(json.dumps(summary, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(summary, indent=2))


if __name__ == "__main__":
    publish(Path(sys.argv[1]).resolve())
