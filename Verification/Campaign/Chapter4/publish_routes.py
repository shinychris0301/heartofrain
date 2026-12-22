"""Publish the replay inputs that passed the native chapter route runner."""
import argparse
import hashlib
import json
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
LEVELS = HERE.parents[2] / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"


def write(path, data):
    raw = (json.dumps(data, ensure_ascii=False, indent=2) + "\n").encode()
    if not path.exists() or path.read_bytes() != raw:
        path.write_bytes(raw)


def validated_routes(directory, log, chapter=4, standard=False):
    destination = HERE.parent / f"Chapter{chapter}"
    first = (chapter - 1) * 50 + 1
    expected_count = 50 if standard else 150
    text = log.read_text(encoding="utf-8", errors="replace")
    observed = {(int(n),int(s)): (int(used),int(budget)) for n,s,used,budget in
                re.findall(rf"^CHAPTER{chapter}_CLEAR (\d+) (\d+) (\d+)/(\d+)",text,re.M)}
    if f"CHAPTER{chapter}_ROUTES 50/50" not in text or len(observed)!=expected_count or "2022.3.62f3" not in text:
        raise ValueError(f"A complete native run for all {expected_count} selected seeds is required")
    chapters, runs, files = [], [], {}
    for number in range(first, first + 50):
        definition = (LEVELS / f"C{chapter:02d}_L{number}.json").read_bytes()
        level = json.loads(definition)
        digest = hashlib.sha256(definition).hexdigest()
        stage = dict(level=number, name=level["name"], moveBudget=level["movesProposal"], runs=[])
        seeds = [level["tileSeed"]] if standard else [level["tileSeed"],*level["retryOpeningSeeds"]]
        for seed in seeds:
            stem = f"Level{number}" if seed==level["tileSeed"] else f"Level{number}-{seed}"
            report = json.loads((directory / f"{stem}-report.json").read_bytes())
            replay = json.loads((directory / f"{stem}.json").read_bytes())
            actions = replay["actions"]
            if not (report["definitionSHA256"]==digest and report["status"]==replay["expectedStatus"]=="Won" and
                    report["level"]==replay["level"]==number and report["seed"]==replay["seed"]==seed and
                    len(actions)==report["movesUsed"]==report["restoredCheckpoints"] and
                    observed[number,seed]==(len(actions),level["movesProposal"]) and
                    actions[0]["before"]==report["openingFingerprint"] and actions[-1]["after"]==report["terminalFingerprint"] and
                    all(a["after"]==b["before"] for a,b in zip(actions,actions[1:]))):
                raise ValueError(f"{stem} differs from its verified route or current board")
            report["replay"] = f"Replays/{stem}.json"
            files[destination/report["replay"]] = replay
            stage["runs"].append(report)
            runs.append(report)
        chapters.append(stage)
    result = dict(status="PASS",unity="2022.3.62f3",totalLevels=len(chapters),clears=len(runs),
                  checkpointRestorations=sum(r["restoredCheckpoints"] for r in runs),
                  movesUsedRange=[min(r["movesUsed"] for r in runs),max(r["movesUsed"] for r in runs)],
                  movesLeftRange=[min(r["movesLeft"] for r in runs),max(r["movesLeft"] for r in runs)],
                  refills=sum(r["refills"] for r in runs),gapCrossings=sum(r["gapCrossings"] for r in runs),
                  nativeLogSHA256=hashlib.sha256(log.read_bytes()).hexdigest(),levels=chapters)
    if standard:
        result["seedCoverage"] = "One authored opening seed per level"
    return result, files


def publish(directory, log, chapter=4, standard=False, regression=None):
    destination = HERE.parent / f"Chapter{chapter}"
    result, files = validated_routes(directory, log, chapter, standard)
    if regression:
        directory4, log4 = regression
        previous, routes = validated_routes(directory4, log4)
        if any(directory4.glob("*-search.json")) or any(json.loads(path.read_bytes()) != replay
                for path, replay in routes.items()):
            raise ValueError("Chapter 4 regression must use its archived moves and fingerprints")
        result["chapterFourRegression"] = dict(
            status="PASS", unity=previous["unity"], levels=previous["totalLevels"], clears=previous["clears"],
            restoredCheckpoints=previous["checkpointRestorations"], nativeLogSHA256=previous["nativeLogSHA256"],
            archivedInputs="../Chapter4/Replays", mode="Archived coordinates and before/after fingerprints, all three configured seeds")
    (destination/"Replays").mkdir(exist_ok=True)
    for path, replay in files.items():
        write(path,replay)
    write(destination/"RouteResults.json",result)


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("route_directory",type=Path)
    parser.add_argument("native_log",type=Path)
    parser.add_argument("--chapter",type=int,choices=(4,5),default=4)
    parser.add_argument("--standard",action="store_true",help="Publish the standard seed for each level")
    parser.add_argument("--chapter-four-regression",nargs=2,type=Path,metavar=("ROUTE_DIRECTORY","UNITY_LOG"))
    args=parser.parse_args()
    publish(args.route_directory,args.native_log,args.chapter,args.standard,args.chapter_four_regression)
