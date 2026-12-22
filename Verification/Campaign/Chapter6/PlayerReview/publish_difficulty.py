"""Verify the native player trials against the live budgets and retained reference receipts."""
import argparse
from collections import Counter
import csv
import hashlib
import io
import json
import os
from pathlib import Path
import zipfile


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
LEVELS = range(251, 301)
STUDY = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign201_300/StudyIndex.csv"
COHORTS = (
    ("ConfiguredSeeds", "basic", 36, None),
    ("AttemptSeeds", "basic", 30, "v1"),
    ("ConfiguredSeedsGoalAware", "goal-aware", 36, None),
    ("GoalAwareFresh", "goal-aware", 30, "v2"),
)


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def load(path):
    return json.loads(path.read_bytes())


def words(numbers):
    return ", ".join(map(str, numbers)) or "none"


def attempt_keys(cohort, number, sample):
    data = bytearray(hashlib.sha256(f"HOTR/Chapter6/attempt-study/{cohort}/{number}/{sample}".encode()).digest())
    decision = int.from_bytes(data[16:20], "little") & 0x7fffffff
    data[6] = (data[6] & 15) | 64
    data[8] = (data[8] & 63) | 128
    attempt = data[:16].hex()
    seed = int(hashlib.sha256(f"hotr-attempt-seed-v1|{attempt}".encode()).hexdigest()[:8], 16) or 1
    return attempt, seed, decision


def publish(work, check=False):
    with STUDY.open(encoding="utf-8-sig", newline="") as stream:
        refs = {int(r["level"]): r for r in csv.DictReader(stream)}
    budgets = {}
    for n in LEVELS:
        ref = refs[n]
        definition = load(ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C06_L{n}.json")
        budget = definition["movesProposal"]
        win = load(ROOT / ref["win_source"])
        if not (budget == int(ref["observed_opening_moves"]) == int(ref["receipt_budget"]) == win["opening_moves"]):
            raise ValueError(f"Different reference move allowance for {n}")
        budgets[n] = budget

    text = io.StringIO(newline="")
    writer = csv.writer(text, lineterminator="\n")
    writer.writerow(("policy", "cohort", "level", "sample", "attemptId", "refillSeed", "style",
                     "decisionSeed", "outcome", "turns", "movesLeft", "outstanding", "terminalFingerprint"))
    wins = {n: {} for n in LEVELS}
    unfinished = {n: Counter() for n in LEVELS}
    logs = {}
    model_sources = {}
    seen_seeds = {n: set() for n in LEVELS}
    witnesses = {}

    def collect(folder, policy, count, cohort, numbers):
        source = work / folder
        log = source / "Unity.log"
        marker = f"trials={count * len(numbers)} faults=0"
        if marker not in log.read_text(encoding="utf-8", errors="replace"):
            raise ValueError(f"Incomplete native run in {folder}")
        logs[folder] = {"log": log.as_posix(), "sha256": digest(log), "trials": count * len(numbers)}
        models = load(source / "ModelSources.json")
        if not models or (model_sources and models != model_sources):
            raise ValueError(f"{folder} was compiled from a different board model")
        for path, expected in models.items():
            if digest(ROOT / "Unity/Assets/HeartOfTheRain" / path) != expected:
                raise ValueError(f"Stale model source {path} in {folder}")
        model_sources.update(models)
        for n in numbers:
            row = load(source / f"Level{n}.json")
            trials = row["attempts" if cohort else "trials"]
            if row["budget"] != budgets[n] or row["level"] != n or len(trials) != count:
                raise ValueError(f"Invalid cohort or budget for {folder}/{n}")
            won = 0
            for sample, t in enumerate(trials):
                goals = {g["family"]: g["count"] for g in t["remaining"] if g["count"]}
                if t["turns"] + t["movesLeft"] != budgets[n] or t["status"] not in ("Won", "Out of moves"):
                    raise ValueError(f"Unexpected terminal state for {folder}/{n}/{sample}")
                if (t["status"] == "Won") != (not goals):
                    raise ValueError(f"Terminal goals disagree for {folder}/{n}/{sample}")
                won += t["status"] == "Won"
                if not cohort:
                    continue
                attempt, seed, decision = attempt_keys(cohort, n, sample)
                if (t["attemptId"], t["refillSeed"], t["decisionSeed"], t["sample"], t["style"]) != (
                        attempt, seed, decision, sample, sample % 3) or seed in seen_seeds[n]:
                    raise ValueError(f"Attempt identity mismatch for {folder}/{n}/{sample}")
                seen_seeds[n].add(seed)
                if t["status"] == "Won" and won == 1:
                    saved = source / "Replays" / f"Level{n}.json"
                    replay = load(saved)
                    if ((source / "Replays" / f"Level{n}-attempt.txt").read_text().strip() != attempt
                        or replay["level"] != n or replay["seed"] & 0xffffffff != seed
                        or replay["expectedStatus"] != "Won" or replay["budget"] != budgets[n]
                        or len(replay["actions"]) != t["turns"] or replay["actions"][-1]["after"] != t["terminalFingerprint"]):
                        raise ValueError(f"Witness disagrees with the fresh trial for {folder}/{n}")
                    witnesses[n] = (saved, attempt, folder)
                if policy == "goal-aware" and cohort == "v2":
                    unfinished[n].update(goals.keys())
                writer.writerow((policy, cohort, n, sample, attempt, seed, t["style"], decision,
                                 t["status"], t["turns"], t["movesLeft"], json.dumps(goals, sort_keys=True),
                                 t["terminalFingerprint"]))
            wins[n][folder] = won

    for folder, policy, count, cohort in COHORTS:
        collect(folder, policy, count, cohort, LEVELS)
    difficult = [n for n in LEVELS if not sum(wins[n].values())]
    if difficult:
        collect("HardBoards", "goal-aware", 120, "followup", difficult)
    no_win = [n for n in LEVELS if not sum(wins[n].values())]
    rare = [n for n in LEVELS if n not in difficult and wins[n]["AttemptSeeds"] + wins[n]["GoalAwareFresh"] <= 3]
    first_wins = sum(sum(wins[n][k] for k, *_ in COHORTS) for n in LEVELS)
    follow_wins = sum(wins[n].get("HardBoards", 0) for n in difficult)
    report = [
        "# Player difficulty on levels 251–300", "",
        "Each level kept its recorded Match Villains move allowance. Both automated players chose from the settled board, using ordinary swaps, power taps and board-created combinations. They had no inventory, extra moves, saved solution or access to future refills. The basic strategy weighs matches, powers and nearby obstacles. The goal-aware strategy also values particular match shapes, useful power combinations and the objectives still on screen.", "",
        f"The players cleared **{50 - len(difficult)} of 50 levels** at least once in the initial 6,600 attempts ({first_wins:,} wins). Each level had 36 attempts per strategy on the three configured seeds and 30 per strategy using fresh local attempt IDs. Different attempts on a configured seed can share the same refill sequence. These are automated play results. Human first-attempt success and standard-skill completion rates have not been measured.", "",
    ]
    if difficult:
        rescued = [n for n in difficult if wins[n]["HardBoards"]]
        report.extend([f"**No clear in the initial 132 attempts per level** on {words(difficult)}. Each of these boards received 120 additional, independently seeded goal-aware attempts. The follow-up produced {follow_wins} wins in {len(difficult) * 120} attempts. Levels {words(rescued)} cleared during the follow-up. **Levels {words(no_win)} had zero wins in 252 attempts each.** All told, {50-len(no_win)} of 50 boards have a forward-only winning route. The retained search routes clear all 50 within budget. Those routes can inspect future refills.", ""])
    report.extend([f"**Infrequent fresh-seed clears** on {words(rare)}. Each had a forward clear in the initial study and at most three wins across its 60 fresh attempts. Per-level counts below distinguish an occasional win from consistent completion.", "",
        "The reference column gives the winning attempt number and moves used from the original recording. The level 264 recording used a Cannon and bought five extra moves, clearing in 27 moves against an initial allowance of 24. Golden Heart was tested with those original 24. The reference controller’s attempt history provides context for individual boards.", "",
        "| Level | Moves | Basic, configured /36 | Basic, fresh /30 | Goal-aware, configured /36 | Goal-aware, fresh /30 | Extra fresh /120 | Reference attempt · moves used | Most frequent unfinished goals¹ |",
        "| ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- | --- |"])
    for n in LEVELS:
        ref = refs[n]
        link = Path(os.path.relpath(ROOT / ref["win_source"], HERE)).as_posix()
        common = ", ".join(f"{name} ({count})" for name, count in unfinished[n].most_common(2)) or "—"
        record = f"[{ref['winning_attempt_index']} · {ref['used_moves']}/{budgets[n]}]({link})"
        values = [wins[n][k] for k, *_ in COHORTS]
        report.append(f"| [{n}](../Gallery.html#level{n}) | {budgets[n]} | " + " | ".join(map(str,values)) +
                      f" | {wins[n].get('HardBoards', '—')} | {record} | {common} |")
    report.extend(["", "¹ Counts are failed goal-aware attempts on fresh seeds in which the named goal remained. A loss can leave several goals unfinished.", "",
        "Every fresh attempt lists its refill seed, decision seed, moves, terminal fingerprint and remaining goals. The configured-seed summaries retain the input and replay evidence for those trials. The local attempt cohort uses the same seed function as a launch from Home.", "",
        "[Fresh attempt outcomes](AttemptOutcomes.csv) · [Replayable fresh-seed wins](FreshWins.zip) · [Native run hashes and counts](AttemptSummary.json) · [Configured-seed trials](ConfiguredSeeds.md) · [GameplayScreen examples](Screen/README.md) · [Earlier search replays](../NativeVerification.json)", "",
        "Run the following commands in PowerShell from the repository root to reproduce the difficulty study. The targeted follow-up uses the eight boards with zero wins in the initial four cohorts.", "",
        "```powershell", "$review = './Verification/Campaign/Chapter6/PlayerReview/run.ps1'",
        "$work = '"+work.as_posix()+"'",
        "& $review -Work $work", "& $review -Work $work -AttemptSeeds", "& $review -Work $work -GoalAware",
        "& $review -Work $work -AttemptSeeds -GoalAware -RunName GoalAwareFresh",
        "& $review -Work $work -AttemptSeeds -GoalAware -Followup -Levels '" + ",".join(map(str,difficult)) + "' -RunName HardBoards",
        "./.venv/Scripts/python Verification/Campaign/Chapter6/PlayerReview/publish_difficulty.py $work --check", "```", ""])
    packed = io.BytesIO()
    with zipfile.ZipFile(packed, "w") as archive:
        for n, (saved, attempt, folder) in sorted(witnesses.items()):
            for name, payload in ((f"Level{n}.json", saved.read_bytes()), (f"Level{n}-attempt.txt", attempt.encode())):
                entry = zipfile.ZipInfo(name, (2026, 12, 6, 0, 0, 0))
                archive.writestr(entry, payload, compress_type=zipfile.ZIP_DEFLATED)
    if set(witnesses) != set(LEVELS) - set(no_win):
        raise ValueError("A forward win needs a retained fresh-seed witness in this study")
    summary = {"primaryAttempts": 6600, "primaryWins": first_wins, "initialNoClear": difficult,
               "followupAttempts": len(difficult)*120, "followupWins": follow_wins, "noForwardClear": no_win,
               "rareFreshClears": rare, "levels": wins, "traces": logs, "boardModelSourceHashes": model_sources,
               "freshReplayCohorts": {n: w[2] for n, w in sorted(witnesses.items())},
               "freshReplaysSHA256": hashlib.sha256(packed.getvalue()).hexdigest()}
    outputs = {"AttemptOutcomes.csv": text.getvalue().encode(), "README.md": "\n".join(report).encode(),
               "FreshWins.zip": packed.getvalue(), "AttemptSummary.json": (json.dumps(summary, indent=2) + "\n").encode()}
    for name, data in outputs.items():
        path = HERE / name
        if check:
            if path.read_bytes() != data:
                raise ValueError(f"Stale {name}")
        else:
            path.write_bytes(data)
    print(f"Verified 50 original budgets, {first_wins}/6600 initial wins, {follow_wins} follow-up wins; still without a clear: {no_win}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("work", type=Path)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    publish(args.work, args.check)
