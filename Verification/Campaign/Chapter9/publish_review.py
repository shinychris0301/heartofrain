"""Publish verified Unity results without bundling fixture profiles or editor logs."""
import csv
from hashlib import sha256
import json
from pathlib import Path
import re
import shutil
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORK = ROOT / ".verification-cache/Chapter9"
LEVELS = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
NUMBERS = range(401, 451)


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def read(path):
    return json.loads(path.read_bytes())


def require(ok, detail):
    if not ok:
        raise ValueError(detail)


def archive(path, files):
    with ZipFile(path, "w") as archive_file:
        for item in files:
            archive_file.writestr(ZipInfo(item.name), item.read_bytes(), compress_type=ZIP_DEFLATED)


def main():
    logs = {}
    hashes = {}
    for stage, marker in {
        "Verify": "CHAPTER9_VERIFIED", "Mechanics": "CHAPTER9_MECHANICS_OK",
        "Routes": "CHAPTER9_ROUTES 50/50", "Replay": "CHAPTER9_SCREEN_WIN 450 ",
        "Regression": "CHAPTER9_BASELINE_CLEAR", "Frontier": "CHAPTER9_FRONTIER_OK",
        "Cards": "CHAPTER9_CARD_OK 405", "Wide": "CHAPTER9_SCREEN_WIN 430 "
    }.items():
        path = WORK / stage / "Unity.log"
        log = path.read_text("utf-8", errors="replace")
        require("Initialize engine version: 2022.3.62f3" in log and marker in log, stage)
        require(not re.search(r"(?m)^(?:\S+Exception:|CHAPTER9_ROUTE_FAILURE|.*error CS\d+:)", log), stage)
        logs[stage] = log
        hashes[stage] = digest(path)
    generator_rows = re.findall(
        r"CHAPTER9_GENERATORS (\d+) frames=(\d+) modes=2 volts=(\d+) capsules=(\d+) "
        r"fish=(\d+) blooms=(\d+) swept=(\d+) placed=(\d+)", logs["Routes"])
    require(sorted(int(row[0]) for row in generator_rows) == list(NUMBERS),
            "Expected one two-mode generator review per primary route")
    counts = ("sampledFrames", "volts", "capsules", "fish", "bloomPowers", "sweeps", "placedPetals")
    generator_totals = {name: sum(int(row[i]) for row in generator_rows) for i, name in enumerate(counts, 1)}
    require(all(generator_totals.values()) and generator_totals["placedPetals"] <= generator_totals["sweeps"],
            "Missing generator coverage")
    require("debris trajectories" in logs["Mechanics"], "Missing Snow and Blueprint motion checks")

    wins = re.findall(r"CHAPTER9_SCREEN_WIN (\d+) (\d+)/(\d+)", logs["Replay"])
    require(len(wins) == 50, "Expected 50 screen wins")
    wide = re.findall(r"CHAPTER9_SCREEN_WIN (\d+) (\d+)/(\d+)", logs["Wide"])
    require(wide == [item for item in wins if item[0] in ("410", "430")], "Wide Blueprint replay")
    retained = set(re.findall(r"CHAPTER9_BASELINE_CLEAR (\d+) (\d+) ", logs["Regression"]))
    require(len(retained) == 300, "Expected 300 saved routes from levels 301 to 400")
    for item in read(HERE / "Reveals.json"):
        require(item["sha256"] == digest(ROOT / item["path"]), item["path"])
    routes = []
    reports = []
    retries = []
    for n in NUMBERS:
        source = LEVELS / f"C09_L{n}.json"
        level = read(source)
        path = WORK / "Routes" / f"Level{n}.json"
        route = read(path)
        report = read(path.with_name(f"Level{n}-report.json"))
        require((report["level"], report["seed"], report["status"], report["definitionSHA256"]) ==
                (n, level["tileSeed"], "Won", digest(source)), f"Stale route {n}")
        require(route["seed"] == report["seed"] and route["level"] == n and
                report["movesUsed"] == len(route["actions"]) == report["restoredCheckpoints"] and
                report["terminalFingerprint"] == route["actions"][-1]["after"] and
                report["movesLeft"] + report["movesUsed"] == route["budget"] == level["movesProposal"],
                f"Replay mismatch at {n}")
        require((str(n), str(report["movesUsed"]), str(route["budget"])) in wins and
                f"CHAPTER9_MODEL_OK {n} " in logs["Verify"], f"Missing level {n} native receipt")
        routes.append(path)
        reports.append(report)
        for seed in level["retryOpeningSeeds"]:
            retry_path = WORK / "Routes" / f"Level{n}-{seed}.json"
            replay = read(retry_path)
            row = read(retry_path.with_name(retry_path.stem + "-report.json"))
            require(row["seed"] == replay["seed"] == seed and row["level"] == replay["level"] == n and
                    row["status"] == replay["expectedStatus"] == "Won" and
                    row["definitionSHA256"] == digest(source) and
                    row["terminalFingerprint"] == replay["actions"][-1]["after"] and
                    row["movesUsed"] == row["restoredCheckpoints"] == len(replay["actions"]) and
                    row["movesUsed"] + row["movesLeft"] == replay["budget"] == level["movesProposal"] and
                    f"CHAPTER9_CLEAR {n} {seed} " in logs["Routes"], f"Retry inputs at level {n}, seed {seed}")
            routes.append(retry_path)
            retries.append(row)
    require(len(routes) == 150, "Expected two retries per opening")
    with (HERE / "RouteResults.csv").open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(["Level", "Move limit", "GameplayScreen moves", "Power-up pairs", "Moves left",
                         "Retry 1 model moves", "Retry 2 model moves", "Opening"])
        for i, row in enumerate(reports):
            number = row["level"]
            writer.writerow([number, row["movesUsed"] + row["movesLeft"], row["movesUsed"],
                             row["powerCombinations"], row["movesLeft"], retries[2*i]["movesUsed"],
                             retries[2*i+1]["movesUsed"], f"Gallery.html#level{number}"])
    archive(HERE / "WinningReplays.zip", routes)
    archive(HERE / "NativeOpeningSnapshots.zip", [WORK / f"Verify/Snapshots/Level{n}.json" for n in NUMBERS])
    for n in (401, 405):
        require(f"CHAPTER9_CARD_OK {n}" in logs["Cards"], f"Tutorial {n}")
        shutil.copyfile(WORK / f"Cards/Tutorial{n}.png", HERE / f"Tutorial{n}.png")
    frontier = WORK / "Frontier"
    destination = HERE / "Frontier"
    destination.mkdir(exist_ok=True)
    report_file = frontier / "ChapterNineFrontier.json"
    receipts = read(report_file)
    require(receipts["status"] == "PASS", report_file)
    shutil.copyfile(report_file, destination / report_file.name)
    for case in receipts["cases"]:
        for filename in case["frames"]:
            shutil.copyfile(frontier / filename, destination / filename)
    summary = dict(unity="2022.3.62f3", host="Unity Editor", nativeOpeningSeeds=150,
                   gameplayScreenWins=len(wins), earlierReplays=len(retained),
                   screenMoves=sum(r["movesUsed"] for r in reports),
                   screenCombinations=sum(r["powerCombinations"] for r in reports),
                   modelWins=len(routes), moves=sum(r["movesUsed"] for r in reports + retries),
                   combinations=sum(r["powerCombinations"] for r in reports + retries),
                   generatorReview=dict(primaryRoutes=len(generator_rows), motionSettings=2, **generator_totals),
                   logSHA256=hashes, routesSHA256=digest(HERE / "WinningReplays.zip"),
                   snapshotsSHA256=digest(HERE / "NativeOpeningSnapshots.zip"))
    print(summary)
    (HERE / "PlayVerification.json").write_text(json.dumps(dict(**summary, levels=reports, retries=retries), indent=2) + "\n")


if __name__ == "__main__":
    main()
