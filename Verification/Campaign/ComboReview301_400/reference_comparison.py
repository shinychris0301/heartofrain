"""Join native Match Villains attempt receipts, recorded power swipes and goal readings."""
import csv
import hashlib
import json
import os
from collections import Counter
from pathlib import Path


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
SOURCE = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign301_400"
PAIR_ACTIONS = {"known_power_combo", "known_reference_orb_orb"}


def read_csv(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def relative(path):
    return Path(os.path.relpath(path, HERE)).as_posix()


def family(powers):
    names = [name if name not in ("RocketH", "RocketV") else "Rocket" for name in powers.split(" + ")]
    assert len(names) == 2 and set(names) <= {"Orb", "Rocket", "TNT", "Flyer", "LuckySnitch"}
    return " + ".join(sorted(names))


def family_counts(pairs):
    counts = Counter(family(move["powers"]) for move in pairs)
    return ", ".join(f"{key} ({counts[key]})" for key in sorted(counts, key=lambda x: (-counts[x], x)))


def compare(rows):
    index = json.loads((SOURCE / "StudyIndex.json").read_bytes())
    assert not index["warnings"] and [r["level"] for r in index["rows"]] == [r["level"] for r in rows]
    journal = read_csv(SOURCE / "Interactions.csv")
    gestures = {r["action_id"]: r for r in journal}
    measured = read_csv(SOURCE / "PowerRecipes/CombinationOutcomes301_400.csv")
    outcomes = {r["action_id"]: r for r in measured}
    assert len(gestures) == len(journal) and len(outcomes) == len(measured)
    seen = set()
    families = set()

    for row, original in zip(rows, index["rows"]):
        level = row["level"]
        win = original["winning_attempt_index"]
        losses = {int(i) for i in original["loss_sources"]}
        interrupted = {int(i) for i in original["interruption_sources"]}
        assert original["cleared"] and len(losses) == original["recorded_board_losses"]
        assert len(interrupted) == original["interrupted_loads"] and not losses.intersection(interrupted)
        assert losses | interrupted == set(range(1, win))
        assert all((ROOT / path).is_file() for group in ("loss_sources", "interruption_sources")
                   for path in original[group].values())
        assert (ROOT / original["home"]).is_file()
        receipt = json.loads((ROOT / original["win_source"]).read_bytes())
        assert receipt["result"] == "win" and receipt["level"] == level and receipt["attempt"] == win
        assert receipt["accepted_moves"] == original["used_moves"]
        assert receipt["moves_left"] == original["unused_moves"]
        assert receipt["accepted_moves"] + receipt["moves_left"] == original["receipt_budget"] == row["budget"]
        starters = receipt.get("owned_starters_selected_by_controller", receipt.get("owned_starters"))
        assert isinstance(starters, list)
        tools = receipt.get("inventory_used", {})

        moves = read_csv(ROOT / original["goal_trace"])
        assert {int(m["attempt"]) for m in moves} == losses | {win}
        pairs = [m for m in moves if m["action"] in PAIR_ACTIONS]
        winning_pairs = [m for m in pairs if int(m["attempt"]) == win]
        exact = 0
        for move in pairs:
            action_id = move["action_id"]
            assert action_id not in seen and move["reading"] in {"observed", "observed_human"}
            seen.add(action_id)
            action = gestures[action_id]
            assert int(action["level_in_label"]) == level and action["gesture"] == "swipe" and action["status"] == "adb_completed"
            kind = family(move["powers"])
            families.add(kind)
            if action_id in outcomes:
                delta = outcomes[action_id]
                assert delta["power_pair"] == kind and move["powers"] == delta["visible_types"]
                assert int(delta["level"]) == level and all(move[k] == delta[k] for k in ("attempt", "moves_before"))
                exact += 1
        row.update(refIndexedAttempts=win, refBoardLosses=len(losses), refInterruptedLoads=len(interrupted),
                   refInterruptedAttemptIDs=", ".join(map(str, sorted(interrupted))),
                   refWinningMoves=receipt["accepted_moves"], refWinningInputRows=sum(int(m["attempt"]) == win for m in moves),
                   refPairs=len(pairs), refPairsOnWin=len(winning_pairs), refPairsWithMeasuredOutcome=exact,
                   refPairFamilies=family_counts(pairs), refWinningPairFamilies=family_counts(winning_pairs),
                   refPartialGoalReadings=sum(m["reading"] == "partial" for m in moves),
                   refWinningStarters=", ".join(starters), refDocumentedWinningTools=", ".join(f"{k} ({v})" for k,v in tools.items() if v),
                   refActionTrace=relative(ROOT / original["goal_trace"]), refWinReceipt=relative(ROOT / original["win_source"]))
    assert outcomes.keys() <= seen

    # Check the pictured before/after HUD changes quoted in the three comparison examples.
    examples = [(319, 3, 10, "Flyer + Orb", {"Mummies": 11, "Armadillos": 2}),
                (319, 3, 8, "Orb + Rocket", {"Syrup": 34}),
                (391, 1, 8, "Rocket + TNT", {"Lions": 6, "Swords": 11}),
                (391, 1, 4, "Orb + Rocket", {"PufferFish": 5}),
                (398, 1, 8, "Rocket + TNT", {"Mummies": 7, "Syrup": 27})]
    for level, attempt, left, kind, decreases in examples:
        example, = [e for e in measured if (int(e["level"]), int(e["attempt"]), int(e["moves_before"]), e["power_pair"])
                    == (level, attempt, left, kind)]
        assert json.loads(example["reductions"]) == decreases
        for side in ("before", "after"):
            assert hashlib.sha256((ROOT / example[side]).read_bytes()).hexdigest() == example[side + "_sha256"]
    return len(families)


def write_report(rows, family_count):
    total = lambda key: sum(r[key] for r in rows)
    by_level = {r["level"]: r for r in rows}
    labels = lambda n: f"{by_level[n]['usualWins']}/30 usual and {by_level[n]['comboWins']}/30 combination-focused wins"
    lost, interrupted = total("refBoardLosses"), total("refInterruptedLoads")
    with_interruption = sum(bool(r["refInterruptedLoads"]) for r in rows)
    first_board = sum(r["refBoardLosses"] == 0 for r in rows)
    highest_losses = max(r["refBoardLosses"] for r in rows)
    hardest = ", ".join(str(r["level"]) for r in rows if r["refBoardLosses"] == highest_losses)
    measured, pairs = total("refPairsWithMeasuredOutcome"), total("refPairs")
    source = relative(SOURCE)
    lines = ["# Reference playthrough and fresh player difficulty, levels 301–400", "",
             f"The recorded Match Villains playthrough cleared all 100 levels. The index contains {total('refIndexedAttempts')} numbered visits with 100 clears, "
             f"{lost} confirmed board losses and {interrupted} interrupted loads across {with_interruption} levels. Each clear has a winning receipt and a native next-Home image. "
             f"The move traces identify **{pairs} power-pair swipes** across {family_count} families, including {total('refPairsOnWin')} on winning visits. "
             f"[Attempt and clear index]({source}/StudyIndex.json) · [Native input journal]({source}/Interactions.csv)", "",
             f"The reference cleared {first_board} stages on the first attempt that reached gameplay. Levels {hardest} each took {highest_losses} board losses before the clear, the most in this recording. "
             f"A pair was visible on {sum(r['refPairsOnWin'] > 0 for r in rows)} of the 100 winning visits.", "",
             f"For {measured} swipes the source also has readable goal counters before and after consecutive inputs with exactly one move charged. "
             f"The other {pairs-measured} pair inputs lack that comparison. Goal changes include any cascade. "
             f"Source names TNT, Flyer and LuckySnitch correspond to Bomb, Seeker and Golden Seeker in our game. Rocket covers either orientation. "
             f"[Measured pair outcomes]({source}/PowerRecipes/CombinationOutcomes301_400.csv)", "",
             "The reference records one sequence of visits with available inventory and a mix of captured inputs and transcribed goal counters. "
             "The fresh Unity study played 30 matched openings twice per stage without spending inventory. The winning routes in the separate replay set were selected for a successful combination clear. "
             "[Fresh Unity difficulty results](PairedDifficulty.md) · [Selected winning routes](WinningCombos.md) · [Full per-stage CSV](PairedDifficulty.csv)", "",
             "## Three contrasting levels", "",
             f"- **319.** The third reference visit cleared in 21 of 25 moves after two losses. Seven of the 17 recorded pairs occurred on the win. With 10 moves left, Flyer + Orb and its cascade took 11 Mummies and two Armadillos off the counters. With eight left, Rocket + Orb took 34 off Syrup. The fresh sample had {labels(319)}. Carts were unfinished in 19 of the 23 combination-focused losses. [Reference turns]({by_level[319]['refActionTrace']})",
             f"- **391.** The first reference visit cleared in 20 of 21 moves using five pairs. Rocket + TNT and its cascade reduced Lions by six and Swords by 11. Later, Orb + Rocket reduced PufferFish by five. Four pairs have comparable goal counters. The fresh sample had {labels(391)}. All 30 combination-focused attempts ended with Guardians, River Fish and Swords outstanding. [Reference turns]({by_level[391]['refActionTrace']})",
             f"- **398.** The first reference visit cleared in 18 of 20 moves using five pairs. With eight moves left, Rocket + TNT and its cascade reduced Mummies by seven and Syrup by 27. The fresh sample had {labels(398)}. [Reference turns]({by_level[398]['refActionTrace']})", "",
             "## All stages", "",
             "Visits include interrupted loads. Each level ends with one recorded clear. Pairs are shown across all visits, on the winning visit and with a measured outcome. "
             "The Unity column gives wins from 30 openings per strategy, usual first and combination-focused second. The level number opens the original move trace. The CSV also gives the winning receipt, per-family counts for the winning visit, and the number of input rows on that visit. "
             "Input observations and charged moves can differ. The last column identifies partial goal readings, interrupted loads, and any documented starter or in-level tool on the win.", "",
             "| Level | Ref. visits | Ref. board losses | Ref. winning moves / budget | Unity wins usual / combo | Ref. pairs all / win / measured | Recorded pair families across visits | Capture notes |",
             "|---:|---:|---:|---:|---:|---:|---|---|"]
    for r in rows:
        notes = []
        if r["refInterruptedLoads"]:
            notes.append(f"interrupted visit {r['refInterruptedAttemptIDs']}")
        if r["refPartialGoalReadings"]:
            notes.append(f"partial goal readings ({r['refPartialGoalReadings']})")
        if r["refWinningInputRows"] != r["refWinningMoves"]:
            notes.append(f"{r['refWinningInputRows']} input rows on win")
        if r["refWinningStarters"]:
            notes.append(f"started with {r['refWinningStarters']}")
        if r["refDocumentedWinningTools"]:
            notes.append(f"used {r['refDocumentedWinningTools']}")
        lines.append(f"| [{r['level']}]({r['refActionTrace']}) | {r['refIndexedAttempts']} | {r['refBoardLosses']} | "
                     f"{r['refWinningMoves']} / {r['budget']} | {r['usualWins']} / {r['comboWins']} | "
                     f"{r['refPairs']} / {r['refPairsOnWin']} / {r['refPairsWithMeasuredOutcome']} | "
                     f"{r['refPairFamilies']} | {' · '.join(notes) or '—'} |")
    (HERE / "ReferenceComparison.md").write_bytes(("\n".join(lines)+"\n").encode())
