"""Compare the two managed Seeker runs. Uses only Python's standard library."""
from collections import Counter, defaultdict
from hashlib import sha256
from pathlib import Path
from zipfile import ZipFile
import csv
import json

HERE = Path(__file__).resolve().parent
LEVELS = HERE.parents[3] / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
LABELS = ("Original", "Updated")


def require(ok, message):
    if not ok:
        raise ValueError(message)


def digest(data):
    return sha256(data).hexdigest()


def read_run(label):
    summary = json.loads((HERE / f"{label}.json").read_bytes())
    require(not summary["faults"] and summary["levels"] == 500, f"Incomplete {label} run")
    with ZipFile(HERE / f"{label}.zip") as data:
        raw = data.read("Boards.json")
        identity = digest(data.read("Checkpoints.json")), digest(raw)
        boards = json.loads(raw)
        records = json.loads(data.read("Inputs.json"))
    require(len(records) == summary["cases"], f"Wrong case count for {label}")
    require(sum(len(r["targets"]) for r in records) == summary["flights"], f"Wrong flight count for {label}")
    return summary, identity, boards, records


def write_csv(name, rows):
    with (HERE / name).open("w", newline="", encoding="utf-8") as file:
        writer = csv.DictWriter(file, fieldnames=rows[0].keys(), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def key(r):
    return r["level"], r["position"], r["kind"]


def flags(r):
    return bool(r["skipped"] or r["remaining"] or r["overBody"])


def metrics(probes):
    targets = [t for r in probes for t in r["targets"]]
    return {
        "flights": len(targets),
        "paper": sum(t["site"] == "paper" for t in targets),
        "ordinary": sum(t["site"] in ("power", "gem") for t in targets),
        "unserved": sum(bool(r["skipped"]) for r in probes),
        "other_footprint_cell": sum(bool(r["remaining"]) for r in probes),
        "indirect_over_body": sum(bool(r["overBody"]) for r in probes),
        "flagged_inputs": sum(map(flags, probes)),
        "repeat_only": sum(bool(r["repeat"]) and not flags(r) for r in probes),
        "wave_response": sum(t["useful"] and t["responded"] for t in targets),
        "no_response": sum(t["useful"] and not t["responded"] for t in targets),
        "stationary_turtles": sum(t["stationaryTurtle"] for t in targets),
        "no_wave_event": sum(bool(r["available"]) and not r["effects"] for r in probes),
    }


def compare(name, old, new):
    row = {"group": name, "inputs": len(old)}
    for label, inputs in (("before", old), ("after", new)):
        row.update({f"{label}_{k}": v for k, v in metrics(inputs).items()})
    return row


def main():
    before, initial, boards, old = read_run(LABELS[0])
    after, final, _, new = read_run(LABELS[1])
    require(before["source"] == after["source"], "Survey program changed between runs")
    require(initial == final, "Setup boards or independent probes changed between runs")
    require(list(map(key, old)) == list(map(key, new)), "Input list changed between runs")
    require(len(set(map(key, new))) == len(new), "Duplicate input")
    by_level, by_kind = defaultdict(list), defaultdict(list)
    for i, probe in enumerate(new):
        by_level[probe["level"]].append(i)
        by_kind[probe["kind"]].append(i)

    authored = Counter()
    definitions = {b["level"]: b["definition"] for b in boards}
    for level in range(1, 501):
        path = LEVELS / f"C{(level - 1) // 50 + 1:02}_L{level:03}.json"
        data = path.read_bytes()
        require(digest(data) == definitions[level], f"Changed definition at {level}")
        authored.update({obj["family"] for obj in json.loads(data.decode("utf-8-sig"))["obstacles"]})
        require({new[i]["kind"] for i in by_level[level]} == set(by_kind), f"Missing input at {level}")

    def row(name, indices):
        return compare(name, [old[i] for i in indices], [new[i] for i in indices])

    write_csv("Levels.csv", [row(n, idx) for n, idx in sorted(by_level.items())])
    write_csv("Commands.csv", [compare("all", old, new)] + [row(k, idx) for k, idx in by_kind.items()])
    sites = Counter(c["site"] for b in boards for c in b["cells"])
    positive = Counter(c["site"] for b in boards for c in b["cells"] if c["outcomes"])
    table = {k: {"site": k, "authored_levels": authored[k], "cells": sites[k],
                 "isolated_responses": positive[k]} for k in sorted(sites.keys() | authored.keys())}
    for label, run in (("before", old), ("after", new)):
        aimed = Counter(t["site"] for r in run for t in r["targets"])
        reacted = Counter(t["site"] for r in run for t in r["targets"] if t["responded"])
        for k, item in table.items():
            item[f"{label}_landings"] = aimed[k]
            item[f"{label}_responses"] = reacted[k]
    write_csv("Families.csv", list(table.values()))
    events = [Counter(event for r in run for event in set(r["effects"])) for run in (old, new)]
    write_csv("Events.csv", [{"event": e, "before_inputs": events[0][e], "after_inputs": events[1][e]}
                             for e in sorted(events[0].keys() | events[1].keys())])
    for label, run in zip(LABELS, (old, new)):
        print(label, metrics(run))
        print("Flagged levels", len({r["level"] for r in run if flags(r)}))
    print("Authored obstacle families", len(authored))
    print("Positions", Counter(b["position"] for b in boards))
    print("Source SHA-256", before["source"])
    print("Checkpoint SHA-256", initial[0])
    m = metrics(new)
    require(not any(m[k] for k in ("paper", "flagged_inputs", "no_wave_event", "no_response")),
            "Investigate the updated landing or first-wave event discrepancies")
    require(all(len(new[i]["targets"]) == 5 for i in by_kind["GoldenPair"]),
            "Unexpected number of Golden + Golden landings in these fixtures")


if __name__ == "__main__":
    main()
