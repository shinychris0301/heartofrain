"""Summarize measured obstacle signals from completed Android touch receipts."""
import argparse
import csv
import json
import re
from collections import Counter, defaultdict
from pathlib import Path
from zipfile import ZipFile

from publish_obstacles import FAMILIES, HERE, pair_name, read_csv


GROUP = {key: family for family, (_, related, _, _) in FAMILIES.items()
         for key in [family, *related.split()]}
NAMED_STEP = {"cartTravel": "millcart", "cartExit": "millcart", "cameraBinding": "camera",
              "bloomCapture": "bloom", "trellisMend": "frosttrellis"}
METRICS = ("turns", "damageSteps", "emissionSteps", "floorChanges", "petalChanges", "namedSteps", "goalDropTurns")
LIMITS = {
    "referencevault": "Coin collections can occur after a door opens. Coin goal movement alone cannot locate a door opening.",
    "diamondcase": "Key and case damage in the same step count as one group damage step.",
    "springreservoir": "Tank, capsule and fish signals belong to the same group. Payload names identify the emitted stage.",
    "blossomreel": "Petal counts include placement, sweeping and clearing. The device does not distinguish these changes.",
    "soil": "The audited level definition identifies the floor mode. The device omits floor coordinates and buried key assignments.",
    "syrup": "The audited level definition identifies the floor mode. The device omits floor coordinates and spread direction.",
    "millcart": "Named steps distinguish travel and exit. Other signals in the same turn can originate from chained powers.",
    "camera": "Camera and binding share a group. The receipt omits the restrained power's identity.",
}


def records(source):
    if source.is_dir():
        return [json.loads(p.read_bytes()) for p in sorted(source.glob("L[0-9][0-9][0-9]/Result.json"))]
    with ZipFile(source) as archive:
        names = sorted(n for n in archive.namelist() if re.fullmatch(r"L\d{3}/Result\.json", n))
        return [json.loads(archive.read(n)) for n in names]


def summarize(runs, partial):
    stages = [run["level"] for run in runs]
    if (not stages or stages != sorted(set(stages)) or any(n<301 or n>400 for n in stages)
            or (not partial and stages != list(range(301,401)))):
        raise ValueError(f"Expected ordered, completed levels within 301–400. Found {stages}.")
    layers = {int(n): row["family"] for row in read_csv(HERE/"ObstacleFamilies.csv")
              if row["family"] in {"soil","syrup"} for n in row["openingLevels"].split()}
    counts = defaultdict(Counter)
    levels, signals, observed_pairs = defaultdict(set), defaultdict(set), defaultdict(set)
    turns = Counter()
    for run in runs:
        stage = run["level"]
        previous = {g["family"]:g["count"] for g in run["openingGoals"]}
        for index, touch in enumerate(run["inputs"],1):
            witness = touch["witness"]
            if witness["level"] != stage or witness["turn"] != index or touch["turn"] != index:
                raise ValueError(f"Out-of-order turn in level {stage}.")
            combo = "comboKind" in touch
            mode = "combo" if combo else "other"
            turns[mode] += 1
            pair = ""
            if combo:
                plan = next(s["plan"] for s in witness["steps"] if s["plan"]>=0)
                if plan != touch["comboKind"]:
                    raise ValueError(f"Combination disagrees with device plan on level {stage}, turn {index}.")
                pair = pair_name("+".join(map(str,touch["pair"])),"app")
            seen = set()

            def measure(group, metric, labels, amount=1):
                counts[group,mode][metric] += amount
                signals[group].update(labels)
                seen.add(group)

            for step in witness["steps"]:
                for field, metric in (("damaged","damageSteps"),("emitted","emissionSteps")):
                    by_group = defaultdict(set)
                    for key in step[field] or []:
                        by_group[GROUP[key]].add(f"{field} {key}")
                    for group, labels in by_group.items():
                        measure(group, metric, labels)
                if step["kind"] in NAMED_STEP:
                    measure(NAMED_STEP[step["kind"]],"namedSteps",["step "+step["kind"]])
                if step["floorChanges"]:
                    measure(layers[stage],"floorChanges",["floor changes"],step["floorChanges"])
                if step["petalChanges"]:
                    measure("blossomreel","petalChanges",["petal changes"],step["petalChanges"])
            current = {g["family"]:g["count"] for g in witness["goals"]}
            if previous.keys() != current.keys() or any(v<0 for v in current.values()):
                raise ValueError(f"Invalid settled goal counters on level {stage}, turn {index}.")
            drops = defaultdict(set)
            for goal, left in current.items():
                if previous[goal] > left:
                    group = layers[stage] if goal=="floor" else GROUP[goal]
                    drops[group].add(f"goal {goal}")
            for group, labels in drops.items():
                measure(group, "goalDropTurns", labels)
            previous = current
            for group in seen:
                counts[group,mode]["turns"] += 1
                levels[group,mode].add(stage)
                if combo:
                    observed_pairs[group].add(pair)
        if not run["inputs"] or run["inputs"][-1]["witness"]["status"]!="Won" or any(previous.values()):
            raise ValueError(f"Level {stage} lacks a clean victory receipt.")
    rows = []
    for group, (name, _, _, _) in FAMILIES.items():
        row = dict(family=group, obstacle=name)
        for mode in ("combo","other"):
            row[mode+"Levels"] = " ".join(map(str,sorted(levels[group,mode])))
            row.update({mode+key[0].upper()+key[1:]: counts[group,mode][key] for key in METRICS})
        row["observedPairTypes"] = " | ".join(sorted(observed_pairs[group]))
        row["observedSignals"] = " | ".join(sorted(signals[group]))
        row["specificLimit"] = LIMITS.get(group,"")
        rows.append(row)
    return rows, turns


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source",type=Path,default=HERE/"AndroidComboEvidence.zip",
                        help="Published Android ZIP or device receipt directory")
    parser.add_argument("--output",type=Path,help="Directory for CSV and Markdown")
    parser.add_argument("--partial",action="store_true",help="Summarize only finalized receipts currently present")
    args = parser.parse_args()
    if args.partial and args.output is None:
        parser.error("Choose an --output directory for the partial results.")
    runs = records(args.source)
    rows, turns = summarize(runs,args.partial)
    out = args.output or HERE
    out.mkdir(parents=True,exist_ok=True)
    with (out/"AndroidObstacleFamilies.csv").open("w",encoding="utf-8",newline="") as stream:
        writer=csv.DictWriter(stream,fieldnames=rows[0],lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)
    groups = {mode:sum(bool(row[mode+"Turns"]) for row in rows) for mode in ("combo","other")}
    prefix = "Partial run. " if len(runs)<100 else ""
    note = f"""# Android obstacle observations

{prefix}Across {len(runs)} completed stages, the device recorded {turns['combo']:,} adjacent power-pair swaps and {turns['other']:,} other touchscreen turns. {groups['combo']} of the 30 obstacle and floor groups had at least one recorded signal on a combination turn. {groups['other']} groups had one on another turn. Each row lists the stages, pair types and signals observed for that group. [Device observations by obstacle](AndroidObstacleFamilies.csv)

Each touch includes all resolution steps through cascades and refill. A damage or emission step counts once per group, even when it names both a parent obstacle and its child. The device records distinct family and payload names per step. The number of individual hits or projectiles, impact positions and HP transitions cannot be recovered from those names. Pair types identify the input that began the turn.

Floor and Petal columns sum the reported numbers of layer changes. The audited board definition distinguishes Soil from Syrup. A goal-drop turn has a lower counter at the end of the touch than at its start. Named steps identify cart travel or exit, bloom capture, camera binding and trellis mending. A single turn can have several kinds of evidence. A blank signal means this receipt set did not expose that event.
"""
    (out/"AndroidObstacles.md").write_text(note,encoding="utf-8")
    print(f"{len(runs)} stages, {turns['combo']} combination turns, {turns['other']} other turns, "
          f"{groups['combo']} groups on combination turns")


if __name__=="__main__":
    main()
