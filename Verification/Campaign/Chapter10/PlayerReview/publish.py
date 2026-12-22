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
WORK = ROOT / ".verification-cache/PlayerReview451_500"
REFERENCE = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign401_500"
BOARD = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
LEVELS = range(451, 501)
N = 90

LABELS = {
    "crownlion": "Guardians", "diamondcase": "Jewel Cases", "mummy": "Linen Sprouts",
    "riverfish": "River Fish", "lockergem": "Locker Jewels", "rainlight": "Rainlights",
    "ghost": "Spirits", "bloom": "Snap Blooms", "volt": "Volts", "millcart": "Turtles",
    "frosttrellis": "Frost Trellis", "ironseal": "Knights", "laser": "Guardian Seals",
    "sword": "Swords", "stormbell": "Storm Bells", "syrupbottle": "Syrup Bottles",
    "watchlantern": "Watch Lanterns", "launcher": "Launchers", "camera": "Cameras",
    "spiketrap": "Briar Plates", "sculpture": "Sculptures", "petal": "Petals",
    "pumpkin": "Pumpkins", "crate": "Crates", "emerald": "Emeralds", "violet": "Violets",
    "goldenegg": "Golden Eggs", "rewardcoin": "Reward coins", "egg": "Patterned Eggs", "coin": "Coins", "pendingReel": "Unreleased Reel", "snow": "Snow",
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
    raw = BOARD / f"C10_L{number}.json"
    level = read(raw)
    require(block["level"] == number and block["limit"] == level["movesProposal"], f"Wrong stage {number}")
    require(block["definition"] == digest(raw) == receipt["definitionSHA256"], f"Changed board {number}")
    require(block["runtime"] == runtime and block["player"] == digest(HERE / "Player.cs"), f"Stale player {number}")
    trials = block["trials"]
    require(len(trials) == 2 * N, f"Sample count {number}")
    quota = next((g["count"] for g in level["goals"] if g["family"] == "goldenegg"), 0)
    for i, t in enumerate(trials):
        sample = i // 2
        expected = hashlib.sha256(f"HOTR/visible/451-500/v1/{number}/{sample}".encode()).hexdigest()[:32]
        seed = int(hashlib.sha256(f"hotr-attempt-seed-v1|{expected}".encode()).hexdigest()[:8], 16) or 1
        require(t["attemptId"] == expected and t["seed"] == seed and t["sample"] == sample and
                t["combo"] == bool(i % 2) and t["style"] == sample % 3, f"Trial identity {number} {i}")
        require(not t["error"] and t["status"] in ("Won", "Out of moves") and
                (t["status"] == "Won") == (not t["objectives"]) and
                len(t["inputs"]) + t["movesLeft"] == block["limit"] and
                (not t["objectives"] or t["movesLeft"] == 0), f"Invalid endpoint {number} {i}")
        require(t["eggFlights"] + t["objectives"].get("goldenegg", 0) == quota and
                0 <= t["henChanges"] <= len(t["inputs"]), f"Egg balance {number} {i}")
        require((number == 500 and t["reward"] > 0 and t["movesLeft"] == 0 and t["status"] == "Won")
                or (number != 500 and t["reward"] == 0), f"Coin balance {number} {i}")
        require(all(t["inputs"][int(j) - 1].startswith("s") for j in t["pairs"]), f"Invalid pair {number} {i}")
    require(len({t["seed"] for t in trials}) == N, f"Seed collision at {number}")
    return level, trials


def signed(goals, level):
    return ", ".join(f"{pretty(k, level)} {v:+d}" for k, v in goals.items())


def publish():
    notes = {}
    for line in (HERE / "StageNotes.txt").read_text("utf-8").splitlines():
        n, turn, note = line.split("|")
        notes[int(n)] = (int(turn), note)
    refs = {r["level"]: r for r in read(REFERENCE / "Pacing.json")}
    receipts = read(HERE.parent / "PlayVerification.json")
    routes = {r["level"]: r for r in receipts["levels"]}
    require(digest(HERE.parent / "WinningReplays.zip") == receipts["routesSHA256"], "Stale primary replay archive")
    witness = WORK / "StudyWitness/Turns.json"
    runtime = read(witness)["runtime"]
    combos = read(witness)["turns"]
    require(runtime == digest(WORK / "Study/Assembly-CSharp.dll"), "Different managed assembly")
    sources = []
    summaries, turns, stages = [], [], []
    paired, events, by_band, kinds = Counter(), Counter(), Counter(), Counter()
    zero = []
    require(set(notes) == set(LEVELS), "Missing stage notes")
    coin_stats = {}
    for n in LEVELS:
        source = WORK / f"Study/Trials-0-{N}/Level{n}.json"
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
        band = "Reward round" if n == 500 else difficulty(len(wins))
        if n == 500:
            for label, arm in (("goals", baseline), ("pairs", priority)):
                coins = [t["reward"] for t in arm]
                coin_stats[label] = dict(min=min(coins), median=median(coins), max=max(coins), total=sum(coins))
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
            firstGoalResult=baseline[0]["status"], firstPairResult=priority[0]["status"],
            eggFlights=sum(t["eggFlights"] for t in trials), henChanges=sum(t["henChanges"] for t in trials),
            medianGoalCoins=coin_stats["goals"]["median"] if n == 500 else "",
            medianPairCoins=coin_stats["pairs"]["median"] if n == 500 else "",
            medianMovesLeftOnWins=median(t["movesLeft"] for t in wins) if wins else "",
            mostFrequentUnfinished=ends, allUnfinishedCounts=", ".join(f"{pretty(k, level)} {c}" for k,c in stalled.most_common()),
            lossesWithPins=count_pins, referenceLosses=observed["recorded_board_losses"],
            referenceWinMoves=observed["used_moves"], referenceWinPairs=len(ref_win["combinations"]),
            primaryWinMoves=route["movesUsed"], primaryMovesLeft=route["movesLeft"],
            primaryPairs=route["powerCombinations"], exampleMove=sample_turn,
            examplePair=example["pair"], exampleProgress=signed(example["goals"], level), playerTip=note))
        if (n - 451) % 10 == 0:
            stages.extend(["", f"## Levels {n}–{n+9}", "",
                           "| Level | Moves | Rating | Goals / pairs | Left unfinished | Ref. losses | Winning example and player tip |",
                           "|---|---:|---|---:|---|---:|---|"])
        stages.append(f"| [{n}](../Gallery.html#level{n}) | {level['movesProposal']} | {band} | "
                      f"{normal_wins} / {combo_wins} | {ends} | {observed['recorded_board_losses']} | "
                      f"Move {sample_turn}, {example['pair']}. {note} |")

    require(len(kinds) == 15 and len(turns) == receipts["screenCombinations"], "Combination coverage")
    # Keep the manually written examples tied to the exact moves and the
    # challenge summaries they describe. Visual-only assembly changes are fine.
    facts = json.dumps([summaries, turns], sort_keys=True, ensure_ascii=False).encode()
    review_hash = hashlib.sha256(facts).hexdigest()
    require(review_hash == "9f745155ff3a7dc2e8add5867ebf40b504f4abb35d94597892cca6b0e694dd9b", f"Review guide and examples against new data {review_hash}")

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
                  goldenEggs=total("eggFlights"), henShifts=total("henChanges"),
                  challengeGoalsWins=sum(s["goalFirstWins"] for s in summaries[:-1]),
                  challengePairsWins=sum(s["comboFirstWins"] for s in summaries[:-1]),
                  challengeSeedsPerStrategy=N*(len(LEVELS)-1), rewardCoins=coin_stats,
                  initialSampleWins=[sum(s[key]=="Won" for s in summaries[:-1])
                                     for key in ("firstGoalResult","firstPairResult")],
                  referenceLosses=total("referenceLosses"), referenceWinPairs=total("referenceWinPairs"),
                  primaryReplayTurns=total("primaryWinMoves"), primaryReplayPairs=len(turns),
                  archiveSHA256=digest(archive_path), assemblySHA256=runtime,
                  reviewSHA256=review_hash, policySHA256=digest(HERE / "Player.cs"), witnessSHA256=digest(HERE / "Witness.cs"),
                  referenceSHA256=digest(REFERENCE / "Pacing.json"), primarySHA256=receipts["routesSHA256"])
    (HERE / "Summary.json").write_text(json.dumps(totals, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(totals, indent=2))
    opening = OVERVIEW.format(
        gChallenge=totals["challengeGoalsWins"], pChallenge=totals["challengePairsWins"],
        seeds=totals["challengeSeedsPerStrategy"], firstG=totals["initialSampleWins"][0],
        firstP=totals["initialSampleWins"][1], eggs=totals["goldenEggs"], changes=totals["henShifts"],
        goalMed=coin_stats["goals"]["median"], pairMed=coin_stats["pairs"]["median"],
        coinLow=min(s["min"] for s in coin_stats.values()), coinHigh=max(s["max"] for s in coin_stats.values()),
        attempts=total("attempts"), inputs=total("inputs"), pairs=sum(kinds.values()), goals=total("goalFirstWins"),
        combo=total("comboFirstWins"), goalPairs=total("goalFirstPairs"), comboPairs=total("comboFirstPairs"),
        perArm=total("attempts") // 2, onlyGoals=paired["Goals only"], onlyPairs=paired["Pairs only"],
        zero=", ".join(str(n) for n in zero), refLosses=total("referenceLosses"), refPairs=total("referenceWinPairs"),
        firstTry=sum(not s["referenceLosses"] for s in summaries), routeMoves=total("primaryWinMoves"),
        routePairs=len(turns), snow=events["snow"], pins=events["pin"], syrup=total("syrupCells"))
    (HERE / "Difficulty.md").write_text(opening.rstrip() + "\n" + "\n".join(stages) + "\n", encoding="utf-8")


OVERVIEW = """# Player difficulty for levels 451–500

[Results by stage](Difficulty.csv) · [Power-up pairs and progress](ComboTurns.csv) · [Attempt records](DifficultyTrials.zip) · [Totals and checksums](Summary.json)

**The first difficulty jump comes at 452.** All 180 attempts cleared the Hen introduction on 451. On 452, only 13 cleared. Pumpkins remained in all 167 losses, even though 140 of those attempts had collected every Golden Egg. The useful lesson is to keep a line attack for the right side when the nests open.

**Review {zero} first.** Neither strategy cleared these boards in the 180 sampled plays per board. Each has a separate verified solution. The ratings estimate where a player may need to change tactics. The results cannot establish human win rates.

| Stage | What makes the board demanding |
|---|---|
| [461–463](../Gallery.html#level461) | On 461 the median attempt still had all 62 Syrup cells to cover. Both 462 and 463 switch the task. On 462 all 180 losses left Swords and Soil. On 463 all 180 left Snow and 135 left the Turtle. The supplied player cleared 461 and 463 without a recorded loss. |
| [464](../Gallery.html#level464) | Five independent clears. All 175 losses left Volts. After five recorded losses, the reference player [spent 900 coins for a Continue](../../../Evidence/MatchVillains237/Derived/Campaign401_500/EarnedContinues/Grant02/Spend.json) with one Volt remaining and won in 27 moves, two beyond the original limit. The primary Golden Heart route finished in 20. |
| [468](../Gallery.html#level468) and [471](../Gallery.html#level471) | The supplied player lost five times on 468. In the 180 trials here 179 left Swords and 176 left Syrup unfinished. On 471 the median shortfall was 77 of 90 Volts. The primary route used all 19 moves. |
| [475](../Gallery.html#level475) and [485](../Gallery.html#level485) | The supplied player lost seven and ten times respectively. On 475 every loss here left Golden Eggs. On 485 all 174 losses left Locker Jewels, with a median shortfall of 52 of 60. These two levels are good candidates for further human playtesting. |
| [491](../Gallery.html#level491) | In 112 trials the player never found a power-up pair. The verified clear used six pairs. In 178 losses at least one Reel was still closed. A displayed Petal count of zero can hide the work yet to come. |
| [498](../Gallery.html#level498) | The pair-first player won three times. All 177 losses ended at the move limit with Snow remaining. The corrected lanes allowed ordinary play to finish in each trial. |
| [500](../Gallery.html#level500) | This is an 18-move reward round. All runs finished. The median haul was {goalMed:g} coins with goal-first play and {pairMed:g} with pair-first play. The full range was {coinLow}–{coinHigh}, before any first-clear award. |

## How to read the stage tables

**Goals / pairs** gives the wins out of 90 for each strategy on the same opening seeds. Both strategies combine power-ups. **Left unfinished** shows the two goals most frequently left outstanding and the number of losses containing each. One loss can leave several goals. **Ref. losses** comes from the supplied [recorded playthrough](../../../Evidence/MatchVillains237/Derived/Campaign401_500/Pacing.json). The example moves and combinations come from the separate primary winning routes.

The 180 attempts determine the rating. **No sample clear** means zero wins, **Severe** means 1–8, **Very hard** 9–26, **Hard** 27–53, **Mixed** 54–116, and **Forgiving** 117–180. These are review thresholds. Level 500 is rated by coin yield separately.

[451–460](#levels-451460) · [461–470](#levels-461470) · [471–480](#levels-471480) · [481–490](#levels-481490) · [491–500](#levels-491500)

## What was measured

* **First attempts and retries.** For the 49 challenge levels, the first generated seed produced {firstG} goal-first clears and {firstP} pair-first clears. The other 89 seeds per level started from fresh boards. Across all {seeds:,} challenge seeds, goal-first play won {gChallenge} times and pair-first play won {pChallenge} times. The latter won {onlyPairs} seeds the former lost, and lost {onlyGoals} the former won. A pair is most useful when it reaches the current objective.
* **Independent inputs.** The [automated player](Player.cs) loaded the Unity-compiled game assembly under .NET 10. It chose from legal moves using exposed pieces, current goals and a one-move estimate of likely contacts. It masked pinned sheets, scored only occupied nests and varied its preference for creating powers or hitting goals. Pair-first play favors available pairs and nearby power creation. Both used the same deterministic attempt seeds and variation. No rewinds, solution files, starting boosters, inventory tools, extra moves or future refills were available to either strategy. The short planning horizon can miss setups a practiced player might see.
* **Game checks.** All {attempts:,} attempts ended in a win or a move-limit loss. The player validated move costs and board state after all {inputs:,} inputs and restored the checkpoint after each of {pairs:,} combinations across all 15 pair types. These runs include {eggs:,} Golden Eggs, {changes:,} changes of nests, {snow:,} Snow collections, {pins:,} released pins and {syrup:,} new Syrup cells. No move limit or obstacle was adjusted as part of this test.
* **Solutions and reference.** A [separate replay](Witness.cs) reproduced the [50 original solutions](../WinningReplays.zip) in {routeMoves} moves with {routePairs} power pairs. Each combination record covers the whole turn including cascades. Positive progress indicates a reduced target or additional reward coins. A negative Petal change means new Petals outnumbered collections. The supplied recordings show {refLosses} board losses, {firstTry} levels without prior losses and {refPairs} power pairs on the winning attempts. The original playthrough differs in refill seeds, inventory and availability of Continues.
* These tests exercise the game model outside the Unity Editor. See the [rendered motion review](../Motion/Gallery.html) for visual evidence. The model tests do not measure touch response, tutorial presentation or device performance.

## Reproduce

From the repository root on E, use the compiled Unity 2022.3.62f3 game assembly and .NET 10. The player uses at most two workers and keeps temporary files under `.verification-cache/PlayerReview451_500`. The witness uses the same frozen assembly.

```powershell
$review = 'Verification/Campaign/Chapter10/PlayerReview'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/run.ps1" -Workers 2
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$review/run.ps1" -Workers 2 -Witness
./.venv/Scripts/python -B "$review/publish.py"
```
"""


if __name__ == "__main__":
    publish()
