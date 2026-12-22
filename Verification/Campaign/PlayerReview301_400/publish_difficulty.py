"""Summarize fresh visible-board attempts, touchscreen results and recorded reference clears."""
import argparse
import csv
import hashlib
import io
import json
import re
from collections import Counter
from pathlib import Path
from statistics import median
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORK = ROOT / ".verification-cache/PlayerReview301_400"
REFERENCE = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign301_400/StudyIndex.csv"
LEVELS = range(301, 401)
LABELS = {
    "crownlion": "Guardians", "diamondcase": "Rose Jewel Cases", "mummy": "Linen Sprouts",
    "riverfish": "River Fish", "lockergem": "Locker Jewels", "rainlight": "Rainlights",
    "ghost": "Spirits", "bloom": "Snap Blooms", "volt": "Volts", "millcart": "Carts",
    "frosttrellis": "Frost Trellis", "ironseal": "Knights", "laser": "Laser Seals",
    "sword": "Swords", "stormbell": "Storm Bells", "syrupbottle": "Syrup Bottles",
    "watchlantern": "Watch Lanterns", "launcher": "Launchers", "camera": "Cameras",
    "spiketrap": "Briar Plates", "sculpture": "Sculptures", "petal": "Petals",
    "pumpkin": "Pumpkins", "crate": "Crates", "emerald": "Emeralds", "violet": "Violets",
    "egg": "Eggs", "coin": "Coins", "pendingReel": "unreleased Blossom Reels",
}


def load(path):
    return json.loads(path.read_bytes())


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def band(wins, attempts):
    if not wins:
        return "No Unity sample clear"
    if wins / attempts < .1:
        return "Very tight"
    if wins / attempts < 1 / 3:
        return "Tight"
    if wins / attempts < 2 / 3:
        return "Variable"
    return "Consistent clear"


def goal_name(family, level):
    if family == "floor":
        return "Soil" if level.get("soilMode") else "Syrup coverage"
    return LABELS[family]


def add_native(archive, cohort, folder, count):
    """Keep actual attempt records and the ordinary-input replay of each first witnessed win."""
    completed = set()
    files = sorted(folder.glob("Level[0-9][0-9][0-9].json"))
    if not files:
        raise ValueError(f"No native outcomes in {folder}")
    text = (folder / "Unity.log").read_text(encoding="utf-8", errors="replace")
    if f"ATTEMPT_PLAYER_COMPLETE trials={len(files) * count} faults=0" not in text:
        raise ValueError(f"Native runner did not complete {folder} without faults")
    for path in files:
        n = int(re.fullmatch(r"Level(\d+)\.json", path.name)[1])
        report = load(path)
        if n not in LEVELS or report["level"] != n or len(report["attempts"]) != count:
            raise ValueError(f"Wrong level or attempt count in {path}")
        completed.add(n)
    for path in [folder / "ModelSources.json", folder / "LevelSources.json", *files, *sorted((folder / "Replays").glob("*"))]:
        name = f"{cohort}/{path.relative_to(folder).as_posix()}"
        archive.writestr(ZipInfo(name), path.read_bytes(), compress_type=ZIP_DEFLATED, compresslevel=8)
    return completed


def compare_cohorts(archive, before, after):
    changed, unchanged = [], 0
    for n in LEVELS:
        filename = f"Level{n}.json"
        original = load(before / filename)["attempts"]
        current = load(after / filename)["attempts"]
        if [a["attemptId"] for a in original] != [a["attemptId"] for a in current]:
            raise ValueError(f"Different attempts in the before/after comparison at level {n}")
        for old, new in zip(original, current):
            if old["status"] == new["status"] and old["terminalFingerprint"] == new["terminalFingerprint"]:
                unchanged += 1
                continue
            changed.append(dict(level=n, attemptId=old["attemptId"], seed=old["refillSeed"], style=old["style"],
                                decisionSeed=old["decisionSeed"], originalStatus=old["status"], finalStatus=new["status"],
                                originalError=old["error"].splitlines()[:1], finalTurns=new["turns"],
                                originalTerminal=old["terminalFingerprint"], finalTerminal=new["terminalFingerprint"]))
    for n in sorted({c["level"] for c in changed}):
        filename = f"Level{n}.json"
        archive.writestr(ZipInfo("BeforeFix/" + filename), (before / filename).read_bytes(), compress_type=ZIP_DEFLATED)
    comparison = dict(matchingOutcomesAndTerminalFingerprints=unchanged, changed=changed,
                      originalModelSourcesSHA256=sha(before / "ModelSources.json"),
                      finalModelSourcesSHA256=sha(after / "ModelSources.json"))
    archive.writestr(ZipInfo("BeforeFix/Comparison.json"), json.dumps(comparison, indent=2).encode(), compress_type=ZIP_DEFLATED)


def archive_runs(destination, native, initial_name, before):
    temp = destination.with_suffix(".tmp")
    try:
        with ZipFile(temp, "w") as archive:
            initial = add_native(archive, "Initial", native / initial_name, 30)
            if initial != set(LEVELS):
                raise ValueError("The initial cohort must contain all 100 levels.")
            if (native / "DifficultyFollowup").is_dir():
                add_native(archive, "Followup", native / "DifficultyFollowup", 120)
            if before:
                compare_cohorts(archive, before, native / initial_name)
        temp.replace(destination)
    finally:
        temp.unlink(missing_ok=True)


def read_device(path):
    if not path:
        return {}
    if path.is_dir():
        manifest = load(path / "Device.json")
        receipts = {n: load(path / f"L{n}.json") for n in LEVELS if (path / f"L{n}.json").is_file()}
    else:
        with ZipFile(path) as archive:
            manifest = json.loads(archive.read("Device.json"))
            names = set(archive.namelist())
            receipts = {n: json.loads(archive.read(f"L{n}.json")) for n in LEVELS if f"L{n}.json" in names}
    if (manifest["input"] != "Android touchscreen" or
            manifest["decision"] != "Visible goals and legal moves, without inventory or refill lookahead"):
        raise ValueError("The Android evidence must come from the independent forward touchscreen pass.")
    for n, row in receipts.items():
        if row["level"] != n or row["apkSHA256"] not in manifest["builds"].values():
            raise ValueError(f"Android receipt does not match the recorded forward pass for level {n}.")
        if row.get("settlement") and row.get("attemptId"):
            digest = hashlib.sha256(("hotr-attempt-seed-v1|" + row["attemptId"]).encode()).digest()
            if row["seed"] != (int.from_bytes(digest[:4], "big") or 1):
                raise ValueError(f"Android refill seed does not match its fresh reservation on level {n}.")
    return {n: row for n, row in receipts.items() if row.get("settlement")}


def previous_samples():
    with (HERE.parent / "Chapter7/PlayerReview/Difficulty.csv").open(encoding="utf-8-sig", newline="") as stream:
        counts = {int(r["level"]): (int(r["initialWins"]) + int(r["followupWins"]),
                                     int(r["initialAttempts"]) + int(r["followupAttempts"]))
                  for r in csv.DictReader(stream)}
    for r in load(HERE.parent / "Chapter8/ForwardPlayer.json")["trials"]:
        n = r["level"]
        won, size = counts.get(n, (0, 0))
        counts[n] = (won + (r["status"] == "Won"), size + 1)
    return counts


def device_row(n, device, level):
    if not device:
        return dict(touchResult="", touchMoves="", touchGoalRemainder="")
    status = device["status"]
    used = len(device["inputs"])
    if (device["level"] != n or device["moveBudget"] != level["movesProposal"] or
            used + device["movesLeft"] != device["moveBudget"] or
            device["settlement"]["attemptState"] != {"Won": "Won", "Out of moves": "Lost"}.get(status)):
        raise ValueError(f"Invalid settled touchscreen attempt on level {n}")
    remaining = ", ".join(f"{goal_name(g['family'], level)} {g['count']}"
                          for g in device["remaining"] if g["count"] > 0)
    return dict(touchResult=status, touchMoves=used, touchGoalRemainder=remaining)


def analyze(archive, names, n, level):
    path = f"Level{n}.json"
    ids, seeds, rows = set(), set(), []
    counts = {}
    for cohort, size in (("Initial", 30), ("Followup", 120)):
        key = f"{cohort}/{path}"
        if cohort == "Followup" and key not in names:
            counts[cohort] = (0, 0)
            continue
        data = json.loads(archive.read(key))
        attempts = data["attempts"]
        if data["level"] != n or data["budget"] != level["movesProposal"] or len(attempts) != size:
            raise ValueError(f"Native sample differs from the current level {n}")
        if Counter(t["style"] for t in attempts) != Counter({s: size // 3 for s in range(3)}):
            raise ValueError(f"Decision styles are unbalanced in {key}")
        for t in attempts:
            unfinished = any(g["count"] > 0 for g in t["remaining"]) or t["pendingPetalSource"]
            if (t["attemptId"] in ids or t["refillSeed"] in seeds or t["error"] or
                    t["status"] not in ("Won", "Out of moves") or
                    (t["status"] == "Won") == unfinished or t["movesLeft"] + t["turns"] != data["budget"] or
                    (t["status"] == "Out of moves" and t["movesLeft"] != 0)):
                raise ValueError(f"Invalid or duplicate attempt in {key}: {t['attemptId']}")
            ids.add(t["attemptId"])
            seeds.add(t["refillSeed"])
        counts[cohort] = (sum(t["status"] == "Won" for t in attempts), len(attempts))
        rows.extend(attempts)
    won = [t for t in rows if t["status"] == "Won"]
    lost = [t for t in rows if t["status"] == "Out of moves"]
    stuck = Counter()
    for attempt in lost:
        families = {g["family"] for g in attempt["remaining"] if g["count"] > 0}
        if attempt["pendingPetalSource"] and "petal" not in families:
            families.add("pendingReel")
        stuck.update(families)
    frequent = "; ".join(f"{goal_name(f, level)} ({v}/{len(lost)})"
                         for f, v in sorted(stuck.items(), key=lambda item: (-item[1], item[0]))[:2])
    return dict(initialWins=counts["Initial"][0], initialTrials=counts["Initial"][1],
                followupWins=counts["Followup"][0], followupTrials=counts["Followup"][1],
                wins=len(won), trials=len(rows), difficulty=band(len(won), len(rows)),
                medianMovesLeft=median(t["movesLeft"] for t in won) if won else "",
                frequentUnfinished=frequent)


def touchscreen_exceptions(rows):
    return [r for r in rows if r["touchComparison"]]


def describe_touchscreen_clear(row):
    return (f"The independent Android attempt cleared **level {row['level']}** in {row['touchMoves']} "
            f"of {row['moves']} moves. The three Unity strategies recorded 0/{row['trials']} clears there.")


def format_table(rows):
    note = [
        "# Difficulty by level, 301–400",
        "Each rating describes unboosted attempts in the Unity model by an automated player choosing from the visible board. "
        "Three decision styles share each fresh-seed sample equally. They recognize legal combinations "
        "and read visible objectives. A human clear rate would require human playtests.",
        "Each level received 30 initial attempts. The CSV separates the initial sample from any 120-attempt "
        "follow-up. The rating uses the combined sample. Consistent clear means at least two thirds won, "
        "Variable at least one third, Tight at least 10%, and Very tight fewer than 10% with at least one "
        "clear. No Unity sample clear means all three strategies exhausted their moves on every trial. "
        "The LDPlayer column reports a separate forward touchscreen attempt with its own reservation. "
        "Saved routes and targeted Android replays are excluded from both sets of win counts.",
        "The goals column counts losses in which each objective remained. A pending Reel can keep the level "
        "open while the Petals counter is zero. The reference column shows prior board losses and moves spent "
        "on the recorded win. Starting bonuses can differ across the two apps. The solved-route column in the CSV "
        "gives the standard seed’s winning move count. The solver could inspect future refills. The CSV also "
        "retains earlier sample totals for comparison. Chapter 7 previously used three decision styles and "
        "Chapter 8 used a simpler visible-board strategy over eight seeds per level.",
        "Two level 363 attempts exposed a Syrup Bottle crash in the original run. Replaying those seeds with "
        "the correction reached the move limit after 24 accepted moves each. The other 2,998 initial attempts "
        "reproduced their outcomes and terminal board fingerprints. The table uses the corrected "
        "cohort. [Level 363 reproduction and fix](ObstacleReview.md#level-363)",
        "[Per-level CSV](Difficulty.csv) · [Native attempt records](DifficultyTrials.zip) · "
        "[Reference playthrough index](../../Evidence/MatchVillains237/Derived/Campaign301_400/StudyIndex.html)",
    ]
    for chapter in (7, 8):
        part = [r for r in rows if r["chapter"] == chapter]
        wins = sum(r["initialWins"] for r in part)
        follow = sum(r["followupWins"] for r in part)
        follow_n = sum(r["followupTrials"] for r in part)
        done = [r for r in part if r["touchResult"]]
        text = f"The initial sample cleared {wins} of 1,500 attempts."
        if follow_n:
            text += f" The follow-up cleared {follow} of {follow_n:,} attempts."
        if done:
            text += f" LDPlayer recorded {sum(r['touchResult'] == 'Won' for r in done)} wins in {len(done)} terminal attempts."
        if len(done) < len(part):
            text += f" Touchscreen results are pending for {len(part) - len(done)} stages."
        note.extend([f"## Levels {part[0]['level']}–{part[-1]['level']}", text])
        tight = [r for r in part if not r["wins"] and r["moves"] - r["solvedRouteMoves"] <= 1]
        if tight:
            numbers = ", ".join(str(r["level"]) for r in tight)
            note.append(f"Levels {numbers} had zero wins across their Unity samples and at most one "
                        "move left on their saved standard-seed win. Their recurring unfinished goals are listed below.")
        reference_clear = [str(r["level"]) for r in part if not r["wins"] and r["referenceLosses"] == 0]
        if reference_clear:
            note.append(f"The recorded reference player cleared levels {', '.join(reference_clear)} without a "
                        "recorded board loss. The three Unity strategies exhausted their moves on "
                        "every native trial at those levels.")
        note.extend(describe_touchscreen_clear(r) for r in touchscreen_exceptions(part))
        table = ["| Level | Moves | Unity difficulty | Unity wins / trials | Median moves left on Unity wins | LDPlayer · moves used | Most frequent unfinished Unity goals | Reference · prior losses / moves on win |",
                 "| ---: | ---: | --- | ---: | ---: | --- | --- | --- |"]
        for row in part:
            n = row["level"]
            touch = f"{row['touchResult']} · {row['touchMoves']}" if row["touchResult"] else "—"
            if row["touchComparison"]:
                touch = f"**Won · {row['touchMoves']} of {row['moves']}**"
            table.append(f"| [{n}](../Chapter{chapter}/Gallery.html#level{n}) | {row['moves']} | {row['difficulty']} | "
                         f"{row['wins']}/{row['trials']} | {row['medianMovesLeft'] if row['wins'] else '—'} | "
                         f"{touch} | {row['frequentUnfinished'] or '—'} | "
                         f"{row['referenceLosses']} / {row['referenceMoves']} |")
        note.append("\n".join(table))
    return "\n\n".join(note) + "\n"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--collect-native", type=Path, help="Cache folder containing Difficulty and any DifficultyFollowup.")
    parser.add_argument("--initial-name", default="Difficulty", help="Name of the completed 30-attempt run in that folder.")
    parser.add_argument("--compare-before", type=Path, help="Pre-fix cohort with the same attempt IDs.")
    parser.add_argument("--device", type=Path, help="Current LDPlayer attempt folder or ZIP.")
    parser.add_argument("--output", type=Path, default=HERE)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    zip_path = args.output / "DifficultyTrials.zip"
    if args.collect_native:
        archive_runs(zip_path, args.collect_native, args.initial_name, args.compare_before)
    device_path = args.device
    if device_path is None:
        if (args.output / "AndroidAttempts.zip").is_file():
            device_path = args.output / "AndroidAttempts.zip"
        elif (WORK / "Device" / "Device.json").is_file():
            device_path = WORK / "Device"
    device = read_device(device_path)
    previous = previous_samples()
    with REFERENCE.open(encoding="utf-8-sig", newline="") as stream:
        reference = {int(r["level"]): r for r in csv.DictReader(stream)}
    routes = {}
    for ch, key in ((7, "runs"), (8, "rows")):
        for route in load(HERE.parent / f"Chapter{ch}/RouteResults.json")[key]:
            routes[route["level"], route["seed"]] = route
    data = []
    with ZipFile(zip_path) as archive:
        names = set(archive.namelist())
        manifests = [json.loads(archive.read(k)) for k in sorted(names) if k.endswith("/LevelSources.json")]
        for n in LEVELS:
            chapter = (n - 1) // 50 + 1
            file = ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{chapter:02}_L{n}.json"
            level = load(file)
            moves = level["movesProposal"]
            route = routes[n, level["tileSeed"]]
            row = reference[n]
            definition_hash = sha(file)
            if (int(row["observed_opening_moves"]) != moves or definition_hash != route["definitionSHA256"] or
                    any(m[file.name] != definition_hash for m in manifests) or
                    route["status"] != "Won" or route["movesUsed"] + route["movesLeft"] != moves):
                raise ValueError(f"Move allowance or solved route differs from the current board {n}.")
            result = dict(level=n, chapter=chapter, moves=moves, **analyze(archive, names, n, level),
                          **device_row(n, device.get(n), level), solvedRouteMoves=route["movesUsed"],
                          referenceHomeLabel=row["home_difficulty"], referenceWinAttempt=int(row["winning_attempt_index"]),
                          referenceLosses=int(row["recorded_board_losses"]),
                          referenceMoves=int(row["used_moves"]), earlierWins=previous[n][0],
                          earlierTrials=previous[n][1], definitionSHA256=route["definitionSHA256"])
            result["touchComparison"] = (f"Android won in {result['touchMoves']}/{moves} moves after 0/{result['trials']} Unity clears"
                                         if result["wins"] == 0 and result["touchResult"] == "Won" else "")
            data.append(result)
    csv_text = io.StringIO(newline="")
    writer = csv.DictWriter(csv_text, fieldnames=data[0].keys(), lineterminator="\n")
    writer.writeheader()
    writer.writerows(data)
    (args.output / "Difficulty.csv").write_bytes(csv_text.getvalue().encode())
    (args.output / "Difficulty.md").write_bytes(format_table(data).encode())
    readme = args.output / "README.md"
    if readme.exists() and device_path:
        start = "<!-- independent-android-clears:start -->"
        end = "<!-- independent-android-clears:end -->"
        content = readme.read_text(encoding="utf-8")
        if start in content and end in content:
            before, after = content.split(start, 1)
            _, after = after.split(end, 1)
            exceptions = [describe_touchscreen_clear(r) for r in touchscreen_exceptions(data)]
            current = "\n\n".join(exceptions)
            readme.write_bytes(f"{before}{start}\n{current}\n{end}{after}".encode())
    print(f"{len(data)} levels, {sum(r['trials'] for r in data):,} native attempts, {len(device)} touchscreen results.")
    print(dict(Counter(r["difficulty"] for r in data)))


if __name__ == "__main__":
    main()
