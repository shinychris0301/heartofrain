"""Verify and publish the two forward-only policies on identical fresh openings."""
import csv
import hashlib
import io
import json
import runpy
from collections import Counter
from pathlib import Path
from statistics import median
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo
from reference_comparison import compare, write_report

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORK = ROOT / ".verification-cache/ComboReview301_400/Paired"
goal_name = runpy.run_path(str(HERE.parent/"PlayerReview301_400/publish_difficulty.py"))["goal_name"]
TYPES = {
    2: "Rocket + Bomb", 3: "Bomb + Bomb", 6: "Rocket + Rocket", 8: "Orb + Rocket", 9: "Orb + Bomb",
    10: "Orb + Orb", 12: "Seeker + Rocket", 13: "Seeker + Bomb", 14: "Seeker + Seeker",
    15: "Orb + Seeker", 17: "Golden Seeker + Rocket", 18: "Golden Seeker + Bomb",
    19: "Golden Seeker + Seeker", 20: "Orb + Golden Seeker", 22: "Golden Seeker + Golden Seeker",
}


def load(path):
    return json.loads(path.read_bytes())


def add(archive, name, data):
    info = ZipInfo(name, (2026, 12, 11, 0, 0, 0))
    archive.writestr(info, data, compress_type=ZIP_DEFLATED, compresslevel=7)


def band(wins):
    if not wins:
        return "No sampled clear"
    if wins < 3:
        return "Very tight"
    if wins < 10:
        return "Tight"
    if wins < 20:
        return "Variable"
    return "Consistent"


def names(counter):
    return ", ".join(f"{key} ({value})" for key, value in counter.most_common(3))


def main():
    sizes = Counter()
    seen_ids = set()
    rows = []
    kinds = {"usual": Counter(), "combo": Counter()}
    direct_hits, chain_hits, emissions = Counter(), Counter(), Counter()
    floor_levels = set()
    log = (WORK / "Unity.log").read_text(encoding="utf-8-sig", errors="replace")
    marker = "PAIRED_COMBO_COMPLETE levels=100 attempts=6000 faults=0"
    assert marker in log
    hashes = load(WORK / "LevelSources.json")
    folder = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
    destination = HERE / "PairedTrials.zip"
    with ZipFile(destination.with_suffix(".tmp"), "w") as archive:
        for n in range(301, 401):
            name = f"Level{n}.json"
            source = folder / f"C{(n-1)//50+1:02d}_L{n}.json"
            assert hashes[source.name] == hashlib.sha256(source.read_bytes()).hexdigest()
            level = load(WORK / name)
            definition = load(source)
            assert level["level"] == n and level["budget"] == definition["movesProposal"]
            if definition.get("floorTransportVersion",0) >= 3:
                floor_levels.add(n)
            usual, combos = level["usual"], level["combo"]
            assert len(usual) == len(combos) == 30
            for sample, (left, right) in enumerate(zip(usual, combos)):
                for key in ("sample", "style", "seed", "attemptId", "decisionSeed"):
                    assert left[key] == right[key]
                assert left["sample"] == sample and left["style"] == sample % 3 and left["attemptId"] not in seen_ids
                assert left["seed"] == (int.from_bytes(hashlib.sha256(("hotr-attempt-seed-v1|" + left["attemptId"]).encode()).digest()[:4], "big") or 1)
                seen_ids.add(left["attemptId"])
                for arm, trial in (("usual", left), ("combo", right)):
                    assert trial["status"] in {"Won", "Out of moves"} and not trial.get("error")
                    moves = trial["inputs"]
                    assert len(moves) + trial["movesLeft"] == level["budget"]
                    goals_done = not trial["pendingReel"] and all(g["count"] == 0 for g in trial["remaining"])
                    assert (trial["status"] == "Won") == goals_done
                    assert goals_done or trial["movesLeft"] == 0
                    if n == 305:
                        assert moves[:2] == ["s4,9,5,9", "s5,10,5,9"]
                    turns = [m["turn"] for m in trial["merges"]]
                    assert len(set(turns)) == len(turns)
                    for merge in trial["merges"]:
                        assert moves[merge["turn"]-1][0] == "s" and merge["kind"] in TYPES
                        kinds[arm][merge["kind"]] += 1
                        if arm == "combo":
                            direct_hits.update(merge["directHits"])
                            chain_hits.update(merge["turnHits"])
                            emissions.update(merge["emissions"])
                    sizes[arm + "Actions"] += len(moves)
            is_win = lambda t: t["status"] == "Won"
            wins = [t for t in combos if is_win(t)]
            witness = [t for t in wins if t["merges"]]
            failures = [t for t in combos if not is_win(t)]
            unfinished = Counter(goal_name(g["family"], definition) for trial in failures for g in trial["remaining"] if g["count"] > 0)
            unfinished.update(goal_name("pendingReel", definition) for t in failures if t["pendingReel"])
            level_kinds = Counter(TYPES[m["kind"]] for t in combos for m in t["merges"])
            paired_both = sum(is_win(a) and is_win(b) for a, b in zip(usual, combos))
            row = dict(level=n, budget=level["budget"], pairs=30, usualWins=sum(map(is_win,usual)), comboWins=len(wins),
                       comboWinsWithMerge=len(witness), bothWon=paired_both, onlyUsual=sum(map(is_win,usual))-paired_both,
                       onlyCombo=len(wins)-paired_both, comboDifficulty=band(len(wins)),
                       usualMerges=sum(len(t["merges"]) for t in usual), comboMerges=sum(level_kinds.values()),
                       comboAttemptsWithMerge=sum(bool(t["merges"]) for t in combos),
                       medianMovesLeftOnComboWins=median(t["movesLeft"] for t in wins) if wins else "",
                       mostFrequentComboTypes=names(level_kinds), frequentUnfinishedObjectives=names(unfinished),
                       definitionSHA256=hashes[source.name])
            rows.append(row)
            if witness:
                replay = load(WORK / "Replays" / name)
                ident = (WORK / "Replays" / f"Level{n}-attempt.txt").read_text(encoding="utf-8-sig").strip()
                verified, = [t for t in witness if t["attemptId"] == ident]
                assert (replay["seed"] & 0xFFFFFFFF) == verified["seed"] and replay["expectedStatus"] == "Won"
                assert len(replay["actions"]) == len(verified["inputs"])
                assert replay["actions"][-1]["after"] == verified["terminalFingerprint"]
                for action, text in zip(replay["actions"], verified["inputs"]):
                    actual = (f"s{action['ax']},{action['ay']},{action['bx']},{action['by']}" if action["kind"]=="swap"
                              else f"t{action['ax']},{action['ay']}")
                    assert text == actual
                add(archive, "WinningInputs/"+name, (WORK / "Replays" / name).read_bytes())
                add(archive, f"WinningInputs/Level{n}-attempt.txt", ident.encode())
            add(archive, name, (WORK / name).read_bytes())
        assert len(seen_ids) == 3000
        summary = dict(unity="2022.3.62f3", levels=100, independentPairs=3000, terminalAttempts=6000,
                       counts={key: sum(r[key] for r in rows) for key in ("usualWins","comboWins","comboWinsWithMerge",
                            "bothWon","onlyUsual","onlyCombo","usualMerges","comboMerges","comboAttemptsWithMerge")},
                       actions=dict(sizes), perKind={arm: {TYPES[k]: count for k,count in sorted(value.items())} for arm,value in kinds.items()},
                       comboTurnDirectDamageFamilies=dict(sorted(direct_hits.items())),
                       comboTurnAllDamageFamilies=dict(sorted(chain_hits.items())),
                       comboTurnEmissionFamilies=dict(sorted(emissions.items())))
        add(archive, "Summary.json", json.dumps(summary, indent=2).encode())
        for name in ("LevelSources.json","ModelSources.json","StudyInputs.json"):
            add(archive, name, (WORK/name).read_bytes())
        add(archive, "UnityMarkers.txt", ("\n".join(line for line in log.splitlines() if line.startswith("PAIRED_COMBO"))+"\n").encode())
        # A separate host-side replay inspects every before/after snapshot and floor counter.
        supplemental = WORK.parent/"FloorAudit"
        checks = [load(supplemental/"ResultsFinal"/f"Level{n}.json") for n in sorted(floor_levels)]
        for item in checks:
            assert item["trials"] == 60 and not item["failures"] and item["sourceSHA256"] == hashlib.sha256((WORK/f"Level{item['number']}.json").read_bytes()).hexdigest()
        floor_summary = {k:sum(item[k] for item in checks) for k in ("inputs","trials","steps","events","merges")}
        add(archive, "SupplementalFloorPlayback/Verified.json",json.dumps(dict(host=".NET with compiled Unity runtime assembly",levels=checks,totals=floor_summary),indent=2).encode())
    destination.with_suffix(".tmp").replace(destination)
    reference_families = compare(rows)
    write_report(rows, reference_families)
    spreadsheet = io.StringIO(newline="")
    writer = csv.DictWriter(spreadsheet, fieldnames=rows[0], lineterminator="\n")
    writer.writeheader()
    writer.writerows(rows)
    (HERE/"PairedDifficulty.csv").write_bytes(spreadsheet.getvalue().encode())
    counts = summary["counts"]
    most_gain = max(rows, key=lambda row: row["comboWins"]-row["usualWins"])
    most_loss = min(rows, key=lambda row: row["comboWins"]-row["usualWins"])
    stages_won = sum(r["comboWins"] > 0 for r in rows)
    lines = ["# Combination-focused difficulty by level", "",
             f"Unity 2022.3.62f3 played each of 100 campaign boards on 30 independently seeded openings. Each opening was played twice. The usual objective-aware player won **{counts['usualWins']:,}/3,000** attempts. The combination-focused player won **{counts['comboWins']:,}/3,000**, including **{counts['comboWinsWithMerge']:,}** wins with at least one confirmed two-power merge. It executed **{counts['comboMerges']:,}** merges across **{counts['comboAttemptsWithMerge']:,}** attempts. The usual player executed {counts['usualMerges']:,}. [Per-stage CSV](PairedDifficulty.csv) · [All input streams, activation receipts and winning replays](PairedTrials.zip)", "",
             f"On {counts['bothWon']} openings both players won. On {counts['onlyUsual']} only the usual player won, and on {counts['onlyCombo']} only the combination-focused player won. The two players used the same refill seed, style and initial tie-breaking seed on each opening. Their choices can change subsequent refills and cascades. Neither player spent inventory or examined future refills. Both followed the two instructed swipes on level 305. The result measures these strategies on the game model. Human difficulty would require a human sample.", "",
             f"The combination-focused player cleared **{stages_won} of 100 distinct stages** in its 30 attempts per board. Its largest gain was level {most_gain['level']}, with {most_gain['comboWins']} wins compared with {most_gain['usualWins']} for the usual player. On level {most_loss['level']} the usual player won {most_loss['usualWins']} times and the combination-focused player won {most_loss['comboWins']}. Its most frequent unfinished goals were {most_loss['frequentUnfinishedObjectives']}. A separate set of verified winning sequences shows an in-budget combination clear on every stage. [All 100 winning combinations](WinningCombos.md)", "",
             "The combination-focused player takes an available adjacent power pair, gives extra weight to matches that could create a power next to an existing one, and looks for matches that remove visible support under a power and bring two together. Both players score visible goals and use the same three styles. Every counted merge required an accepted adjacent power swap, one charged move, its expected emitted power plan, and a checkpoint round trip. The evidence records obstacles receiving damage events in the merge step separately from families encountered during the full cascade. [Study and checks](ComboPlayerStudy.cs) · [Decision rules](../Chapter6/PlayerReview/VisibleGoalStrategy.cs) · [Reproduce the two cohorts](run_paired.ps1)", "",
             "The reference recording gives the number of visits, confirmed losses, interrupted loads, observed power pairs and documented inventory per level. Levels 319, 391 and 398 illustrate how targeting a pair and its following cascade affected the visible goals. [Reference playthrough compared with the fresh sample](ReferenceComparison.md)", "",
             "Ratings use the 30 combination-focused attempts on each board. Consistent means 20 or more wins, Variable means 10–19, Tight means 3–9, and Very tight means 1–2. The last column lists the objectives most frequently outstanding on losses, with the number of such losses in parentheses.", "",
             "| Level | Moves | Difficulty | Usual wins / 30 | Combo-focused wins / 30 | Wins with a merge | Merges across 30 attempts | Frequent unfinished goals |",
             "|---:|---:|---|---:|---:|---:|---:|---|"]
    for r in rows:
        lines.append(f"| {r['level']} | {r['budget']} | {r['comboDifficulty']} | {r['usualWins']} | {r['comboWins']} | {r['comboWinsWithMerge']} | {r['comboMerges']} | {r['frequentUnfinishedObjectives'] or '—'} |")
    lines += ["", "## Combinations used", "",
              "Each entry counts one accepted two-power swap that emitted the matching activation plan. The two Rocket orientations share one label.", "",
              "| Power-up pair | Usual strategy | Combination-focused strategy |",
              "|---|---:|---:|"]
    for kind, label in TYPES.items():
        lines.append(f"| {label} | {kinds['usual'][kind]} | {kinds['combo'][kind]} |")
    lines += ["", f"On the {len(floor_levels)} timed-Syrup boards, a separate .NET replay of the compiled Unity runtime checked both forward cohorts. It verified {floor_summary['events']:,} floor events across {floor_summary['steps']:,} board steps in {floor_summary['trials']:,} attempts. Every coverage event added one active cell, both surrounding floor snapshots matched the emitted events, and the remaining-floor counter matched the uncovered cell count. Every replay reproduced its native terminal fingerprint. [Replay receipts](PairedTrials.zip) · [Floor checks](FloorPlayback/Program.cs)"]
    (HERE/"PairedDifficulty.md").write_bytes(("\n".join(lines)+"\n").encode())
    print(json.dumps(summary, ensure_ascii=True))


if __name__ == "__main__":
    main()
