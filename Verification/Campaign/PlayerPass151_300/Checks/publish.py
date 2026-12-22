"""Verify the two native runs and publish portable per-level receipts."""
import argparse
import csv
import hashlib
import json
import re
import shutil
import zipfile
from pathlib import Path


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]


def read(path):
    return json.loads(path.read_bytes())


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def require(condition, message):
    if not condition:
        raise ValueError(message)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("checks", type=Path)
    parser.add_argument("players", type=Path)
    args = parser.parse_args()
    logs = [(folder / "Unity.log").read_text(encoding="utf-8-sig") for folder in (args.checks, args.players)]
    markers = ("CHAPTER4_OBSTACLE_VERIFICATION_PASS", "CHAPTER5_GARDEN_OK", "RESERVOIR_ROUTE_OK",
               "CHAPTER6_OBSTACLES_OK", "CAMPAIGN_SETTLEMENT_PASS 150 profiles")
    for marker in markers:
        require(marker in logs[0], f"Missing obstacle or settlement result {marker}")
    require("ATTEMPT_PLAYER_COMPLETE trials=4500 faults=0" in logs[1], "Incomplete player study")
    sources = read(args.checks / "BoardSources.json")
    require(sources == read(args.players / "BoardSources.json"), "The two Unity runs used different board sources")
    for name, digest in sources.items():
        require(sha(ROOT / "Unity/Assets/HeartOfTheRain" / name) == digest, f"Source changed since play: {name}")
    audits = {row["level"]: row for chapter in (4, 5, 6)
              for row in read(HERE.parent.parent / f"Chapter{chapter}/ReferenceAudit.json")["levels"]}
    settlements = read(args.checks / "Settlement/AttemptSettlement.json")["levels"]
    require([r["level"] for r in settlements] == list(range(151, 301)), "Incomplete first visits")
    screens = {row["level"]: row for row in read(HERE.parent / "Gameplay/Results.json")["levels"]}
    require(set(screens) == set(range(151, 301)), "Incomplete rendered campaign")
    all_ids = set()
    rows = []
    receipts = []
    for visit in settlements:
        number = visit["level"]
        record = args.players / "Samples" / f"Level{number}.json"
        result = read(record)
        receipts.append(record)
        require(result["level"] == number and result["budget"] == audits[number]["moves"], f"Wrong allowance on {number}")
        attempts = result["attempts"]
        require(len(attempts) == 30 and len({a["refillSeed"] for a in attempts}) == 30, f"Invalid cohort on {number}")
        wins = 0
        turns = 0
        for a in attempts:
            require(a["attemptId"] not in all_ids and not a.get("error"), f"Invalid attempt on {number}")
            all_ids.add(a["attemptId"])
            won = a["status"] == "Won"
            require(won or a["status"] == "Out of moves", f"Unsettled attempt on {number}")
            finished = all(goal["count"] == 0 for goal in a["remaining"]) and not a["pendingPetalSource"]
            require(won == finished, f"Terminal goals on {number}")
            require(a["movesLeft"] + a["turns"] == result["budget"] and (won or a["movesLeft"] == 0),
                    f"Move accounting on {number}")
            wins += won
            turns += a["turns"]
        screen = screens[number]
        require(screen["budget"] == result["budget"] and screen["accepted"] == screen["settled"] and
                screen["status"] in ("Won", "Out of moves") and not screen.get("errors") and not screen.get("error"),
                f"Invalid rendered result on {number}")
        rows.append((number, result["budget"], wins, 30-wins, turns, visit["status"], visit["moves"],
                     screen["status"], screen["accepted"]))
        if wins:
            receipts.extend(args.players / "Samples/Replays" / name
                            for name in (f"Level{number}.json", f"Level{number}-attempt.txt"))
    with (HERE / "PerLevel.csv").open("w", newline="", encoding="utf-8") as file:
        writer = csv.writer(file)
        writer.writerow(("level", "reference_moves", "sample_wins", "sample_losses", "sample_moves",
                         "file_backed_first_visit", "first_visit_moves", "rendered_result", "rendered_moves"))
        writer.writerows(rows)
    with zipfile.ZipFile(HERE / "PlayerReceipts.zip", "w", zipfile.ZIP_DEFLATED) as archive:
        for file in receipts:
            archive.write(file, file.relative_to(args.players / "Samples"))
    shutil.copyfile(args.checks / "Settlement/AttemptSettlement.json", HERE / "FirstVisits.json")
    shutil.copyfile(args.checks / "GoalFlights.json", HERE / "GoalFlights.json")
    shutil.copyfile(args.checks / "BoardSources.json", HERE / "BoardSources.json")
    result = {
        "unity": "2022.3.62f3", "levels": len(rows), "referenceCells": sum(r["cells"] for r in audits.values()),
        "attempts": len(all_ids), "wins": sum(r[2] for r in rows), "moves": sum(r[4] for r in rows),
        "noSampleClear": [r[0] for r in rows if not r[2]],
        "firstVisitWins": sum(r[5] == "Won" for r in rows), "firstVisitMoves": sum(r[6] for r in rows),
        "renderedWins": sum(r[7] == "Won" for r in rows), "renderedMoves": sum(r[8] for r in rows),
        "noPlayerClearInThesePasses": [r[0] for r in rows if not r[2] and r[5] != "Won" and r[7] != "Won"],
        "compiledSourcesSHA256": sha(HERE / "BoardSources.json"),
        "receiptSHA256": {name: sha(HERE / name) for name in
                         ("PerLevel.csv", "PlayerReceipts.zip", "FirstVisits.json", "GoalFlights.json")},
        "nativeLogs": [{"file": str(folder / "Unity.log"), "sha256": sha(folder / "Unity.log")}
                       for folder in (args.checks, args.players)],
        "obstacleChecks": [line for line in logs[0].splitlines()
                           if re.match(r"^(?:CHAPTER[456]_(?!AUDIT_BLOOM)|RESERVOIR_ROUTE_OK|CAMPAIGN_SETTLEMENT_PASS)", line)],
    }
    (HERE / "Results.json").write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"{result['wins']}/{result['attempts']} sample wins, {result['firstVisitWins']} first-visit wins")


if __name__ == "__main__":
    main()
