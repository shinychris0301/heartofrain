"""Publish configured-seed forward attempts and independent replay witnesses."""
import argparse
import csv
import hashlib
import io
import json
import re
import statistics
import zipfile
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
DEFS = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
DEFAULT_WORK = Path("F:/HOTR_BuildTemp/Chapter6PlayerReview")
POLICIES = {"prior": "ConfiguredSeeds", "goalAware": "ConfiguredSeedsGoalAware"}
FROZEN = "3c6c39d82effb3e85787f3cd34c6b9b83ac0a9ec0646db13e293576b605fd9b3"


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(path):
    return json.loads(path.read_bytes())


def archive(entries):
    output = io.BytesIO()
    with zipfile.ZipFile(output, "w", compression=zipfile.ZIP_DEFLATED) as z:
        for name, content in sorted(entries.items()):
            info = zipfile.ZipInfo(name, (2026, 12, 6, 0, 0, 0))
            info.compress_type = zipfile.ZIP_DEFLATED
            z.writestr(info, content)
    return output.getvalue()


def gesture(action):
    if action["kind"] == "tap":
        return "t{ax},{ay}".format(**action)
    assert action["kind"] == "swap"
    return "s{ax},{ay},{bx},{by}".format(**action)


def check_witness(path, trial, number, budget):
    replay = read(path)
    assert replay["level"] == number and replay["seed"] == trial["boardSeed"]
    assert replay["expectedStatus"] == "Won" and replay["budget"] == budget
    actions = replay["actions"]
    assert [gesture(a) for a in actions] == trial["inputs"]
    assert all(a["after"] == b["before"] for a, b in zip(actions, actions[1:]))
    assert actions[-1]["after"] == trial["terminalFingerprint"]


def cohort(work, policy, reports):
    log = work / "Unity.log"
    text = log.read_text(encoding="utf-8-sig", errors="replace")
    assert "2022.3.62f3" in text
    assert re.search(r"^VISIBLE_CHAPTER levels=50 trials=1800 faults=0$", text, re.M)
    lines = re.findall(r"^VISIBLE_BOARD (\d+) wins=(\d+)/36 faults=0$", text, re.M)
    counts = {int(n): int(w) for n, w in lines}
    assert len(lines) == len(counts) == 50
    levels, wins, accepted = {}, {}, 0
    for n in range(251, 301):
        source = work / f"Level{n}.json"
        reports[f"{policy}/{source.name}"] = source.read_bytes()
        data = read(source)
        level = read(DEFS / f"C06_L{n}.json")
        budget = data["budget"]
        seeds = [level["tileSeed"], *level["retryOpeningSeeds"]]
        assert data["level"] == n and level["movesProposal"] == budget and len(seeds) == 3
        expected = {(seed, style, n*10000+i*100+style*10+k)
                    for i, seed in enumerate(seeds) for style in range(3) for k in range(4)}
        trials = data["trials"]
        assert len(trials) == 36 and {(t["boardSeed"], t["style"], t["decisionSeed"]) for t in trials} == expected
        cleared, blockers, sequences = [], Counter(), set()
        for t in trials:
            assert t["minimumChoices"] > 0 and not t.get("error")
            assert t["turns"] == len(t["inputs"]) == budget-t["movesLeft"]
            assert all(re.fullmatch(r"(?:s\d+,\d+,\d+,\d+|t\d+,\d+)", a) for a in t["inputs"])
            sequences.add((t["boardSeed"], tuple(t["inputs"])))
            accepted += t["turns"]
            remaining = [g["family"] for g in t["remaining"] if g["count"]]
            if t["status"] == "Won":
                assert not remaining
                cleared.append(t)
            else:
                assert t["status"] == "Out of moves" and t["movesLeft"] == 0 and remaining
                blockers.update(remaining)
        assert len(cleared) == counts[n]
        if cleared:
            path = work / "Replays" / source.name
            check_witness(path, cleared[0], n, budget)
            wins[n] = (cleared[0], path)
        loss_goals = "; ".join(f"{key} {count}/{36-len(cleared)}" for key, count in blockers.most_common(3))
        levels[n] = dict(wins=len(cleared), losses=36-len(cleared), budget=budget,
                         seedWins=[sum(t["boardSeed"] == s for t in cleared) for s in seeds],
                         distinctInputSequences=len(sequences), lossGoals=loss_goals,
                         turns=sum(t["turns"] for t in trials),
                         medianWinningTurns=statistics.median(t["turns"] for t in cleared) if cleared else None)
    totals = dict(attempts=1800, wins=sum(counts.values()), losses=1800-sum(counts.values()),
                  levelsWithWins=len(wins), acceptedMoves=accepted, faults=0,
                  log=log.as_posix(), logSHA256=digest(log))
    return levels, wins, totals


def publish(work, check):
    assert digest(HERE / "VisibleGoalStrategy.cs") == FROZEN
    reports = {}
    cohorts = {key: cohort(work / folder, key, reports) for key, folder in POLICIES.items()}
    outcomes = io.StringIO(newline="")
    out = csv.writer(outcomes, lineterminator="\n")
    out.writerow(["level", "budget", "policy", "wins", "attempts", "winPercent", "standardWinsOf12",
                  "firstRetryWinsOf12", "secondRetryWinsOf12", "distinctInputsAtTheirSeeds",
                  "moves", "medianWinningMoves", "mostFrequentOutstandingGoalsOnLosses"])
    inputs, witness_index = {}, {}
    table = []
    for n in range(251, 301):
        for key, (levels, _, _) in cohorts.items():
            r = levels[n]
            out.writerow([n, r["budget"], key, r["wins"], 36, round(100*r["wins"]/36, 1),
                          *r["seedWins"], r["distinctInputSequences"], r["turns"], r["medianWinningTurns"], r["lossGoals"]])
        options = [(key, group[1][n]) for key, group in cohorts.items() if n in group[1]]
        if options:
            key, (t, path) = min(options, key=lambda it: (it[1][0]["boardSeed"] != n*1000+37, it[0] != "goalAware"))
            inputs[path.name] = path.read_bytes()
            witness_index[n] = dict(policy=key, seed=t["boardSeed"], style=t["style"],
                                    decisionSeed=t["decisionSeed"], moves=t["turns"])
        prior = cohorts["prior"][0][n]["wins"]
        active = cohorts["goalAware"][0][n]
        table.append(f"| {n} | {active['budget']} | {prior}/36 | {active['wins']}/36 | "
                     f"{' / '.join(map(str,active['seedWins']))} |")
    summaries = {key: v[2] for key, v in cohorts.items()}
    stats = dict(unity="2022.3.62f3", levels=50, trialsPerPolicyAndLevel=36,
                 configuredBoardSeedsPerLevel=3, scoringStyles=3, tieBreakReplicates=4,
                 informedStrategySHA256=FROZEN, cohorts=summaries, witnesses=witness_index)
    aware = cohorts["goalAware"][0]
    zero = [n for n, r in aware.items() if r["wins"] == 0]
    rare = [n for n, r in aware.items() if 1 <= r["wins"] <= 3]
    p, g = summaries["prior"], summaries["goalAware"]
    as_list = lambda nums: ", ".join(map(str, nums)) or "none"
    narrative = [
        "# Visible-board play on the three configured seeds",
        f"The goal-aware player won **{g['wins']} of 1,800 attempts ({100*g['wins']/1800:.1f}%)** and cleared "
        f"{g['levelsWithWins']} of 50 levels at least once. The earlier scoring policy won {p['wins']} of 1,800 "
        f"({100*p['wins']/1800:.1f}%) and cleared {p['levelsWithWins']} levels. Every attempt ended with all goals complete "
        "or with the original moves exhausted. [Per-level outcomes](ConfiguredOutcomes.csv) · [Native traces](ConfiguredSummary.json)",
        f"**No clears in 36 goal-aware attempts** — {as_list(zero)}. **One to three clears in 36** — {as_list(rare)}. "
        "The CSV lists the objectives most often left on each board. A separate deterministic replay cleared all 150 "
        "level/seed combinations. These samples measure friction for these two automated players. Human success rates require "
        "observation of people playing. [Verified model clears](../NativeVerification.json)",
        "Each policy played 12 attempts on each of the standard, first retry and second retry seeds. Three scoring styles "
        "each received four independent tie-break seeds. Both players considered legal taps and both directions of a swap. "
        "They committed to the current move before the production Unity model resolved hits, cascades or refills. "
        "Only ordinary board inputs were available. All trials, including losses, retain their inputs and remaining goals. "
        "[Trial records](ConfiguredTrials.zip) · [Replay witnesses](ConfiguredWins.zip)",
        "The prior policy rewards power use, four-tile patterns and contacts with nearby obstacles. The goal-aware policy "
        "distinguishes lines of five, T/L shapes, lines of four and squares. It can save a power for a nearby combination "
        "and favors exposed targets, remaining obstacle layers, matching cabinet lights, and moves that actually spread "
        "paint or clear soil. It scores visible Rocket lanes, Bomb squares and Orb colors. It estimates the benefit of a "
        "Seeker or multi-power conversion without predicting individual flight destinations, replacements or later cascades. "
        "Both receive the legal gesture list and recognize matches systematically. [Goal-aware scoring](VisibleGoalStrategy.cs) · "
        "[Prior scoring](../../Chapter4/PlayerReview/ChapterFourPlayerProbe.cs)",
        f"The trials produced {p['acceptedMoves']+g['acceptedMoves']:,} accepted moves and no model or input faults. The replay archive "
        f"contains the first observed winning trajectory for each of {len(witness_index)} boards with a success in either cohort. "
        "Selection prefers a standard seed, then the goal-aware policy. Each witness replay checked its terminal fingerprint "
        "and restored every turn from a serialized checkpoint. [Witness selections](ConfiguredSummary.json)",
        "## Results by level",
        "The last column reports goal-aware wins on the standard, first retry and second retry seeds respectively. Each has 12 attempts.",
        "| Level | Moves | Prior | Goal-aware | Wins by configured seed |\n| ---: | ---: | ---: | ---: | --- |\n"+"\n".join(table),
        "Use `publish_configured.py --check` with the project Python environment to verify the retained results. "
        "To repeat the experiment, run `run.ps1` for the prior policy and `run.ps1 -GoalAware` for the informed policy, "
        "then run `publish_configured.py` to record the new Unity log hashes. The runner stages the production "
        "sources into an isolated F: project. [Runner](run.ps1) · [Publisher](publish_configured.py)",
    ]
    result = {"ConfiguredSummary.json": (json.dumps(stats, indent=2)+"\n").encode(),
              "ConfiguredOutcomes.csv": outcomes.getvalue().encode(),
              "ConfiguredTrials.zip": archive(reports), "ConfiguredWins.zip": archive(inputs),
              "ConfiguredSeeds.md": ("\n\n".join(narrative)+"\n").encode()}
    for name, blob in result.items():
        file = HERE / name
        if check:
            assert file.read_bytes() == blob, name
        else:
            file.write_bytes(blob)
    print(f"Prior {p['wins']}/1800, goal-aware {g['wins']}/1800, {len(inputs)} distinct boards with witnessed wins.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--work", type=Path, default=DEFAULT_WORK)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    publish(args.work, args.check)
