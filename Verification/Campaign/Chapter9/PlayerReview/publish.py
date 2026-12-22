"""Audit paired player trials, keep the anonymized gestures and publish a stage guide."""
from __future__ import annotations

import csv
import hashlib
import json
from collections import Counter
from pathlib import Path
from statistics import median
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
WORK = ROOT / ".verification-cache/Chapter9"
REFERENCE = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign401_500"
BOARD = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
LEVELS = range(401, 451)
N = 90

LABELS = {
    "crownlion": "Guardians", "diamondcase": "Jewel Cases", "mummy": "Linen Sprouts",
    "riverfish": "River Fish", "lockergem": "Locker Jewels", "rainlight": "Rainlights",
    "ghost": "Spirits", "bloom": "Snap Blooms", "volt": "Volts", "millcart": "Turtles",
    "frosttrellis": "Frost Trellis", "ironseal": "Knights", "laser": "Laser Seals",
    "sword": "Swords", "stormbell": "Storm Bells", "syrupbottle": "Syrup Bottles",
    "watchlantern": "Watch Lanterns", "launcher": "Launchers", "camera": "Cameras",
    "spiketrap": "Briar Plates", "sculpture": "Sculptures", "petal": "Petals",
    "pumpkin": "Pumpkins", "crate": "Crates", "emerald": "Emeralds", "violet": "Violets",
    "egg": "Eggs", "coin": "Coins", "pendingReel": "Unreleased Reel", "snow": "Snow",
}


def read(path):
    return json.loads(path.read_bytes())


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def require(ok, message):
    if not ok:
        raise ValueError(message)


def table(name, rows):
    with (HERE / name).open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)


def difficulty(wins):
    if wins == 0:
        return "No sample clear"
    if wins < 2 * N * .05:
        return "Severe"
    if wins < 2 * N * .15:
        return "Very hard"
    if wins < 2 * N * .30:
        return "Hard"
    if wins < 2 * N * .65:
        return "Mixed"
    return "Forgiving"


def pretty(family, level):
    if family == "floor":
        return "Soil" if level.get("soilMode") else "Syrup"
    return LABELS[family]


def audit_trials(source, number, receipt, runtime):
    block = read(source)
    raw = BOARD / f"C09_L{number}.json"
    level = read(raw)
    require(block["level"] == number and block["limit"] == level["movesProposal"], f"Wrong stage {number}")
    require(block["definition"] == digest(raw) == receipt["definitionSHA256"], f"Changed board {number}")
    require(block["runtime"] == runtime and block["player"] == digest(HERE / "Player.cs"), f"Stale player {number}")
    trials = block["trials"]
    require(len(trials) == 2 * N, f"Sample count {number}")
    for i, t in enumerate(trials):
        sample = i // 2
        expected = hashlib.sha256(f"HOTR/visible/401-450/v1/{number}/{sample}".encode()).hexdigest()[:32]
        seed = int(hashlib.sha256(f"hotr-attempt-seed-v1|{expected}".encode()).hexdigest()[:8], 16) or 1
        require(t["attemptId"] == expected and t["seed"] == seed and t["sample"] == sample and
                t["combo"] == bool(i % 2) and t["style"] == sample % 3, f"Trial identity {number} {i}")
        require(not t["error"] and t["status"] in ("Won", "Out of moves") and
                (t["status"] == "Won") == (not t["objectives"]) and
                len(t["inputs"]) + t["movesLeft"] == block["limit"] and
                (not t["objectives"] or t["movesLeft"] == 0), f"Invalid endpoint {number} {i}")
        require(all(t["inputs"][int(j) - 1].startswith("s") for j in t["pairs"]), f"Invalid pair {number} {i}")
    require(len({t["seed"] for t in trials}) == N, f"Seed collision at {number}")
    return level, trials


def signed(goals, level):
    return ", ".join(f"{pretty(k, level)} {v:+d}" for k, v in goals.items())


def compare_timing_baseline(sources):
    baseline = read(HERE / "BeforeKeyTiming.json")
    require(len(sources) == len(baseline["entries"]), "Incomplete timing replay")
    for path in sources:
        entry = read(path)
        del entry["runtime"]
        payload = json.dumps(entry, sort_keys=True, separators=(",", ":")).encode()
        require(hashlib.sha256(payload).hexdigest() == baseline["entries"][path.name],
                f"Results changed since the key timing baseline in {path.name}. Review before publication.")
    return dict(beforeAssemblySHA256=baseline["assemblySHA256"],
                baselineSHA256=digest(HERE / "BeforeKeyTiming.json"),
                identicalTrialGroups=len(LEVELS), identicalAttempts=2 * N * len(LEVELS),
                identicalCombinationTurns=len(read(sources[-1])["turns"]))


def publish():
    notes = {}
    for line in (HERE / "StageNotes.txt").read_text("utf-8").splitlines():
        n, turn, note = line.split("|")
        notes[int(n)] = (int(turn), note)
    refs = {r["level"]: r for r in read(REFERENCE / "Pacing.json")}
    receipts = read(HERE.parent / "PlayVerification.json")
    routes = {r["level"]: r for r in receipts["levels"]}
    require(digest(HERE.parent / "WinningReplays.zip") == receipts["routesSHA256"], "Stale primary replay archive")
    witness = WORK / "DifficultyWitness/Turns.json"
    runtime = read(witness)["runtime"]
    combos = read(witness)["turns"]
    require(runtime == digest(WORK / "Difficulty/Assembly-CSharp.dll"), "Different managed assembly")
    sources = []
    summaries, turns, stages = [], [], []
    paired, events, by_band, kinds = Counter(), Counter(), Counter(), Counter()
    zero = []
    for n in LEVELS:
        source = WORK / f"Difficulty/Trials-0-{N}/Level{n}.json"
        sources.append(source)
        route = routes[n]
        level, trials = audit_trials(source, n, route, runtime)
        observed = refs[n]
        ref_win = read(next((REFERENCE / "PowerCombinations").glob(f"Level{n}_A*_Win.json")))
        require(observed["cleared"] and observed["observed_opening_moves"] == level["movesProposal"]
                and ref_win["level"] == n, f"Reference mismatch {n}")
        wins = [t for t in trials if t["status"] == "Won"]
        losses = [t for t in trials if t["status"] != "Won"]
        baseline, priority = trials[::2], trials[1::2]
        normal_wins = sum(t["status"] == "Won" for t in baseline)
        combo_wins = sum(t["status"] == "Won" for t in priority)
        for a, b in zip(baseline, priority):
            paired[("Both" if b["status"] == "Won" else "Goals only") if a["status"] == "Won"
                   else ("Pairs only" if b["status"] == "Won" else "Neither")] += 1
        for t in trials:
            events.update(t["events"])
            for pair in t["pairs"].values():
                # Treat horizontal and vertical Rockets as one item type.
                kinds["+".join("4" if p == "5" else p for p in pair.split("+"))] += 1
        band = difficulty(len(wins))
        by_band[band] += 1
        if not wins:
            zero.append(n)
        stalled = Counter(key for t in losses for key in t["objectives"])
        common = stalled.most_common(2)
        ends = ", ".join(f"{pretty(k, level)} {count}" for k, count in common) or "None"
        count_pins = sum(t["pins"] > 0 for t in trials)
        sample_turn, note = notes[n]
        level_turns = [x for x in combos if x["level"] == n]
        require(len(level_turns) == route["powerCombinations"] and route["status"] == "Won", f"Wrong route {n}")
        example = next(x for x in level_turns if x["turn"] == sample_turn)
        for x in level_turns:
            m = x["move"]
            turns.append(dict(level=n, move=x["turn"], pair=x["pair"], fromX=m["ax"], fromY=m["ay"],
                              toX=m["bx"], toY=m["by"], goalProgress=signed(x["goals"], level),
                              pinHits=x["effects"].get("pin", 0), sheetsOpened=x["effects"].get("unroll", 0),
                              snowmenBroken=x["effects"].get("snowman", 0), newSnowmen=x["effects"].get("grow", 0),
                              before=m["before"], after=m["after"]))
        summaries.append(dict(
            level=n, moves=level["movesProposal"], rating=band, goalFirstWins=normal_wins,
            comboFirstWins=combo_wins, seedsPerStrategy=N, attempts=len(trials), wins=len(wins), losses=len(losses),
            inputs=sum(len(t["inputs"]) for t in trials), goalFirstPairs=sum(len(t["pairs"]) for t in baseline),
            comboFirstPairs=sum(len(t["pairs"]) for t in priority), syrupCells=sum(t["syrupCells"] for t in trials),
            medianMovesLeftOnWins=median(t["movesLeft"] for t in wins) if wins else "",
            mostFrequentUnfinished=ends, allUnfinishedCounts=", ".join(f"{pretty(k, level)} {c}" for k,c in stalled.most_common()),
            lossesWithPins=count_pins, referenceLosses=observed["recorded_board_losses"],
            referenceWinMoves=observed["used_moves"], referenceWinPairs=len(ref_win["combinations"]),
            primaryWinMoves=route["movesUsed"], primaryMovesLeft=route["movesLeft"],
            primaryPairs=route["powerCombinations"], exampleMove=sample_turn,
            examplePair=example["pair"], exampleProgress=signed(example["goals"], level), playerTip=note))
        if (n - 401) % 10 == 0:
            stages.extend(["", f"## Levels {n}–{n+9}", "",
                           "| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |",
                           "|---|---:|---|---:|---|---:|---|"])
        stages.append(f"| [{n}](../Gallery.html#level{n}) | {level['movesProposal']} | {band} | "
                      f"{normal_wins} / {combo_wins} | {ends} | {observed['recorded_board_losses']} | "
                      f"Move {sample_turn}, {example['pair']}. {note} |")

    require(len(kinds) == 15 and len(turns) == receipts["screenCombinations"], "Combination coverage")
    comparison = compare_timing_baseline([*sources, witness])
    table("Difficulty.csv", summaries)
    table("ComboTurns.csv", turns)
    archive_path = HERE / "DifficultyTrials.zip"
    with ZipFile(archive_path, "w") as archive:
        for path in [*sources, witness]:
            archive.writestr(ZipInfo(path.name), path.read_bytes(), compress_type=ZIP_DEFLATED, compresslevel=8)

    def total(key):
        return sum(row[key] for row in summaries)

    totals = dict(host="Stand-alone .NET 10 using Assembly-CSharp.dll", levels=len(summaries),
                  samplesPerStrategy=N, attempts=total("attempts"), inputs=total("inputs"), faults=0,
                  wins=total("wins"), goalFirstWins=total("goalFirstWins"), comboFirstWins=total("comboFirstWins"),
                  goalFirstPairs=total("goalFirstPairs"), comboFirstPairs=total("comboFirstPairs"),
                  pairCountsByPowerID=kinds, pairedOutcomes=paired, syrupCells=total("syrupCells"),
                  winterEvents=events, bands=by_band, noSampleClear=zero,
                  rainKeyTimingReplay=comparison,
                  referenceLosses=total("referenceLosses"), referenceWinPairs=total("referenceWinPairs"),
                  primaryReplayTurns=total("primaryWinMoves"), primaryReplayPairs=len(turns),
                  archiveSHA256=digest(archive_path), assemblySHA256=runtime,
                  policySHA256=digest(HERE / "Player.cs"), witnessSHA256=digest(HERE / "Witness.cs"),
                  referenceSHA256=digest(REFERENCE / "Pacing.json"), primarySHA256=receipts["routesSHA256"])
    (HERE / "Summary.json").write_text(json.dumps(totals, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(totals, indent=2))
    opening = (HERE / "Overview.md.in").read_text("utf-8").format(
        attempts=total("attempts"), inputs=total("inputs"), pairs=sum(kinds.values()), goals=total("goalFirstWins"),
        combo=total("comboFirstWins"), goalPairs=total("goalFirstPairs"), comboPairs=total("comboFirstPairs"),
        perArm=total("attempts") // 2, onlyGoals=paired["Goals only"], onlyPairs=paired["Pairs only"],
        zero=", ".join(str(n) for n in zero), refLosses=total("referenceLosses"), refPairs=total("referenceWinPairs"),
        firstTry=sum(not s["referenceLosses"] for s in summaries), routeMoves=total("primaryWinMoves"),
        routePairs=len(turns), snow=events["snow"], pins=events["pin"], syrup=total("syrupCells"))
    (HERE / "Difficulty.md").write_text(opening.rstrip() + "\n" + "\n".join(stages) + "\n", encoding="utf-8")


if __name__ == "__main__":
    publish()
