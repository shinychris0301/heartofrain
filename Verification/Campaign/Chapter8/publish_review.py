"""Validate and publish Chapter 8 evidence from the native Unity review stages."""

import argparse
from hashlib import sha256
import json
from pathlib import Path
import re
import shutil
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CACHE = ROOT / ".verification-cache/Chapter8"
LEVELS = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
ROUTES = CACHE / "Routes"
REPLAY = CACHE / "Replay"
VERIFY = CACHE / "Verify"
INPUTS = REPLAY / "LayoutReviewInputs.json"
VERSION = "2022.3.62f3"
NUMBERS = range(351, 401)


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def load_json(path):
    return json.loads(path.read_bytes())


def write_json(path, value):
    path.write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8", newline="\n")


def native_log(path):
    log = path.read_text(encoding="utf-8", errors="replace")
    require(f"Initialize engine version: {VERSION}" in log, f"Unexpected Unity version in {path}")
    return log


def route_log_results(paths):
    wins, misses = set(), {}
    for path in paths:
        log = native_log(path)
        wins.update(tuple(map(int, row)) for row in re.findall(r"^CHAPTER8_CLEAR (\d+) (\d+) (\d+)/(\d+)$", log, re.M))
        for level, limit, seeds in re.findall(
            r"^CHAPTER8_ROUTE_FAILURE (\d+) System\.InvalidOperationException: No clear found in (\d+) ms for seeds ([\d, ]+)$",
            log, re.M,
        ):
            for seed in seeds.split(","):
                key = int(level), int(seed)
                modified = path.stat().st_mtime_ns
                if key not in misses or modified >= misses[key][0]:
                    misses[key] = (modified, int(limit))
    return wins, misses


def check_winning_route(name, replay, report, definition, definition_hash, logged, seed):
    number, budget = definition["globalLevel"], definition["movesProposal"]
    actions = replay["actions"]
    used = len(actions)
    require(
        (replay["level"], replay["seed"], replay["budget"], replay["expectedStatus"]) == (number, seed, budget, "Won")
        and (report["level"], report["seed"], report["movesUsed"], report["movesLeft"], report["status"])
        == (number, seed, used, budget - used, "Won")
        and 0 < used <= budget and report["definitionSHA256"] == definition_hash
        and report["restoredCheckpoints"] == used and report["activeCells"] == len(definition["activeCells"])
        and report["goals"] == len(definition["goals"]) and (number, seed, used, budget) in logged,
        f"Missing or inconsistent current Unity route evidence for {name}",
    )
    require(
        actions[0]["before"] == report["openingFingerprint"]
        and actions[-1]["after"] == report["terminalFingerprint"]
        and all(left["after"] == right["before"] for left, right in zip(actions, actions[1:])),
        f"Broken route fingerprint chain for {name}",
    )


def read_routes(logs):
    wins, misses = route_log_results(logs)
    definitions, files, standard = {}, {}, {}
    results, missing = [], []
    for number in NUMBERS:
        path = LEVELS / f"C08_L{number}.json"
        definition, definition_hash = load_json(path), digest(path)
        definitions[path.name] = definition_hash
        seeds = [definition["tileSeed"], *definition["retryOpeningSeeds"]]
        require(len(set(seeds)) == len(seeds) == 3, f"Unexpected seeds for level {number}")
        budget = definition["movesProposal"]
        for index, seed in enumerate(seeds):
            name = f"Level{number}-{seed}" if index else f"Level{number}"
            route, report = ROUTES / f"{name}.json", ROUTES / f"{name}-report.json"
            row = load_json(report) if report.is_file() else {}
            if row.get("definitionSHA256") == definition_hash:
                check_winning_route(name, load_json(route), row, definition, definition_hash, wins, seed)
                results.append(row)
                files[route], files[report] = digest(route), digest(report)
                if not index:
                    standard[number] = dict(level=number, movesUsed=row["movesUsed"], budget=budget, status="Won",
                                            definitionSHA256=definition_hash)
                continue

            failure = misses.get((number, seed))
            require(failure, f"No current Unity result or recorded search miss for {name}")
            finished, limit = failure
            search = ROUTES / f"{name}-search.json"
            require(path.stat().st_mtime_ns <= search.stat().st_mtime_ns <= finished,
                    f"Search diagnostic for {name} does not match the recorded run")
            diagnostic = load_json(search)
            require(
                (diagnostic["level"], diagnostic["seed"], diagnostic["budget"], diagnostic["status"])
                == (number, seed, budget, "NO_VERIFIED_CLEAR_WITHIN_SEARCH") and diagnostic["openingPassed"],
                f"Invalid search miss diagnostic for {name}",
            )
            files[search] = digest(search)
            missing.append(dict(level=number, seed=seed, budget=budget, searchMilliseconds=limit,
                                status=diagnostic["status"], definitionSHA256=definition_hash))
    return definitions, files, standard, results, missing


def check_model_openings():
    log = native_log(VERIFY / "Unity.log")
    markers = dict((int(number), (int(cells), checksum)) for number, cells, checksum in re.findall(
        r"^CHAPTER8_MODEL_OK (\d+) cells=(\d+) seeds=3 sha256=([a-f0-9]{64})$", log, re.M,
    ))
    require(set(markers) == set(NUMBERS) and re.search(r"^CHAPTER8_VERIFIED ", log, re.M),
            "The Unity model log must contain the complete Chapter 8 review")
    anchors = 0
    for number in NUMBERS:
        definition_path = LEVELS / f"C08_L{number}.json"
        snapshot_path = VERIFY / "Snapshots" / f"Level{number}.json"
        require(snapshot_path.stat().st_mtime_ns >= definition_path.stat().st_mtime_ns,
                f"Unity model snapshot predates level {number}")
        definition = load_json(definition_path)
        snapshot = load_json(snapshot_path)
        active = {(piece["x"], piece["y"]) for piece in definition["activeCells"]}
        resolved = {(item["x"], item["y"]) for field in
                    ("pieces", "coveredFloorCells", "petalCells", "spikeTrapCells", "diamondKeyCells")
                    for item in snapshot[field]}
        require((len(active), digest(definition_path)) == markers[number] and active == resolved,
                f"Native opening mask or definition differs on level {number}")
        authored = sorted((piece["family"], piece["x"], piece["y"]) for piece in definition["obstacles"])
        opening = sorted((piece["family"], piece["x"], piece["y"]) for piece in snapshot["pieces"]
                         if piece["family"] not in ("gem", "power") and piece["ownerId"] in (0, piece["id"]))
        require(authored == opening, f"Native obstacle anchors differ on level {number}")
        anchors += len(authored)
    print(f"Verified 50 current Unity opening masks and {anchors} authored obstacle anchors.")


def publish_player():
    folder = CACHE / "Player"
    source = folder / "ForwardPlayer.json"
    rows = load_json(source)["trials"]
    wins = sum(r["status"] == "Won" for r in rows)
    require(len(rows) == 400 and f"CHAPTER8_FORWARD 400 attempts, {wins} wins, 0 faults." in native_log(folder / "Unity.log"),
            "Expected a complete native Chapter 8 forward-player run")
    for number in NUMBERS:
        path = LEVELS / f"C08_L{number}.json"
        budget, checksum = load_json(path)["movesProposal"], digest(path)
        attempts = [r for r in rows if r["level"] == number]
        require(len(attempts) == len({r["seed"] for r in attempts}) == 8 and
                all(r["definitionSHA256"] == checksum and r["budget"] == budget and 0 < r["movesUsed"] <= budget
                    and r["status"] in ("Won", "Out of moves") and not r["error"] for r in attempts),
                f"Invalid or stale forward-player trials on {number}")
    shutil.copyfile(source, HERE / "ForwardPlayer.json")
    print(f"Published {wins} wins from 400 fresh-seed forward-only attempts.")


def publish(receipt, files, live_rows, results, missing):
    require(receipt == load_json(INPUTS), "Review inputs changed after preparation")
    log_path = REPLAY / "Unity.log"
    require(log_path.stat().st_mtime_ns >= INPUTS.stat().st_mtime_ns, "Unity replay log predates the prepared inputs")
    wins = [tuple(map(int, row)) for row in re.findall(
        r"^CHAPTER8_SCREEN_WIN (\d+) (\d+)/(\d+)$", native_log(log_path), re.M,
    )]
    require(wins == [(row["level"], row["movesUsed"], row["budget"]) for row in live_rows],
            "The Unity replay log must match the selected GameplayScreen route wins")

    staging = CACHE / "LayoutReviewPublish"
    staging.mkdir(exist_ok=True)
    write_json(staging / "RouteResults.json", dict(unity=VERSION, levels=len(NUMBERS), expectedRoutes=len(NUMBERS) * 3,
               routes=len(results), moves=sum(row["movesUsed"] for row in results), rows=results, missing=missing))
    with ZipFile(staging / "WinningReplays.zip", "w", ZIP_DEFLATED) as archive:
        for path in files:
            if "-report" not in path.stem and "-search" not in path.stem:
                archive.writestr(ZipInfo(path.name), path.read_bytes(), compress_type=ZIP_DEFLATED, compresslevel=9)
    write_json(staging / "PlayVerification.json", dict(unity=VERSION, renderer="GameplayScreen",
               scope="Unboosted standard-route clears on the reference-aligned Chapter 8 boards.", wins=len(wins),
               actions=sum(row["movesUsed"] for row in live_rows), logSHA256=digest(log_path), levels=live_rows))

    previous = CACHE / "BeforeLayoutReviewEvidence"
    previous.mkdir(exist_ok=True)
    for name in ("RouteResults.json", "WinningReplays.zip", "PlayVerification.json"):
        destination = HERE / name
        if destination.exists() and not (previous / name).exists():
            shutil.copy2(destination, previous / name)
        (staging / name).replace(destination)
    print(f"Published {len(results)} model wins, {len(missing)} search misses, and {len(wins)} GameplayScreen wins.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("stage", choices=("check-model", "prepare", "publish", "publish-player"))
    parser.add_argument("--route-log", type=Path, action="append", help="Supply each log needed to cover the full campaign run.")
    parser.add_argument("--live-levels", help="Comma-separated standard routes selected for GameplayScreen replay.")
    arguments = parser.parse_args()
    if arguments.stage == "check-model":
        check_model_openings()
        return
    if arguments.stage == "publish-player":
        publish_player()
        return

    logs = [path.resolve() for path in arguments.route_log or [ROUTES / "Unity.log"]]
    definitions, files, standard, results, missing = read_routes(logs)
    selected = list(map(int, arguments.live_levels.split(","))) if arguments.live_levels else list(standard)
    require(selected and len(set(selected)) == len(selected) and all(number in standard for number in selected),
            "Select distinct Chapter 8 levels with verified standard routes")
    receipt = dict(levels=definitions, liveLevels=selected, routes={path.name: checksum for path, checksum in files.items()},
                   logs={str(path): digest(path) for path in logs})
    if arguments.stage == "prepare":
        REPLAY.mkdir(exist_ok=True)
        write_json(INPUTS, receipt)
        print(f"Recorded {len(results)} model wins and {len(missing)} search misses for replay review.")
    else:
        publish(receipt, files, [standard[number] for number in selected], results, missing)


if __name__ == "__main__":
    main()
