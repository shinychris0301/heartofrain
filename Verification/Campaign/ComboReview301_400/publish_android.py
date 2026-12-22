"""Verify the touchscreen replays and publish their move histories and combo captures."""
import csv
import hashlib
import json
from collections import Counter
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORK = ROOT / ".verification-cache/ComboReview301_400"
DEVICE = WORK / "Device"


def load(path):
    return json.loads(path.read_bytes())


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def validate():
    start = load(DEVICE / "Start.json")
    manifest = load(DEVICE / "Device.json")
    terminal = load(DEVICE / "Complete.json")
    assert manifest["slot"] == 1 and terminal["profilesAfter"] == manifest["profilesBefore"]
    assert start["completed"] == 300 and start["starting"] == start["tools"] == [0] * 4
    counts, normal_speed_counts = Counter(), Counter()
    files = [DEVICE / name for name in ("Start.json", "Device.json", "Complete.json")]
    rows = []
    wallet = start
    for level in range(301, 401):
        run = DEVICE / f"L{level}"
        record = load(run / "Result.json")
        route_path = WORK / "DeviceRoutes" / f"L{level}.json"
        route = load(route_path)
        assert record["routeSHA256"] == sha(route_path)
        assert record["level"] == level and record["seed"] == route["seed"]
        assert record["before"] == wallet and record["apkSHA256"] == manifest["apkSHA256"]
        pairs = {c["turn"]: c for c in route["combos"]}
        assert len(pairs) == route["comboCount"] >= 1
        assert len(record["inputs"]) == len(route["actions"]) <= record["budget"]
        for i, (actual, expected) in enumerate(zip(record["inputs"], route["actions"]), 1):
            w, move = actual["witness"], actual["move"]
            assert actual["turn"] == w["turn"] == i and w["level"] == level and w["moves"] == record["budget"] - i
            assert actual["before"] == expected["before"] and w["fingerprint"] == expected["after"]
            assert all(move[k] == expected[k] for k in ("kind", "ax", "ay"))
            if expected["kind"] == "tap":
                assert (move["bx"], move["by"]) == (move["ax"], move["ay"])
            else:
                assert (move["bx"], move["by"]) == (expected["bx"], expected["by"])
            if i in pairs:
                p = pairs[i]
                assert sorted(actual["pair"]) == sorted([p["powerA"], p["powerB"]])
                assert [s["plan"] for s in w["steps"] if s["plan"] >= 0][0] == actual["comboKind"] == p["kind"]
                counts[p["kind"]] += 1
                if record["playback"] == 1:
                    normal_speed_counts[p["kind"]] += 1
            else:
                assert "comboKind" not in actual
        assert record["inputs"][-1]["witness"]["status"] == "Won"
        assert all(g["count"] == 0 for g in record["inputs"][-1]["witness"]["goals"])
        settled = record["settlement"]
        assert settled["completed"] == level and settled["stars"] == wallet["stars"] + 1
        assert settled["coins"] == wallet["coins"] + 50
        assert all(settled[k] == wallet[k] for k in ("lives", "starting", "tools"))
        wallet = record.get("chapterWallet", settled)
        files.extend([run / name for name in ("Result.json", "Opening.webp", "FirstCombo.webp", "Result.webp")])
        if level in (301,305,351):
            assert record.get("lastIntroduction") == {301:"crownlion",305:"diamondcase",351:"stormbell"}[level]
            files.extend(run.glob("Introduction.webp"))
        if record["playback"] == 1:
            files.extend(sorted(run.glob("Pair*.webp")))
        if level in (350,400):
            assert wallet["coins"] == settled["coins"] + 1000 and wallet["tools"] == [i + 3 for i in settled["tools"]]
            files.extend([run / "ChapterOpening.webp", run / "ChapterChest.webp"])
        if level == 305:
            assert [v["guided"] for v in record["inputs"][:3]] == [True, True, False]
            files.extend(run / f"Guided{turn}.webp" for turn in (1,2))
        rows.append(dict(level=level,seed=record["seed"],moveBudget=record["budget"],used=len(record["inputs"]),
                         left=record["inputs"][-1]["witness"]["moves"],pairs=len(pairs),
                         pairKinds=" ".join(str(p["kind"]) for p in pairs.values()),playback=record["playback"],
                         finalFingerprint=record["inputs"][-1]["witness"]["fingerprint"]))
    assert len(rows) == 100 and wallet == terminal["wallet"]
    assert set(counts) == set(normal_speed_counts) and len(counts) == 15
    return rows, files, counts, normal_speed_counts, wallet, manifest


def main():
    rows, files, counts, normal, wallet, manifest = validate()
    archive = HERE / "AndroidComboEvidence.zip"
    temporary = archive.with_suffix(".tmp")
    with ZipFile(temporary, "w", ZIP_DEFLATED, compresslevel=5) as target:
        for file in files:
            target.write(file, file.relative_to(DEVICE))
        target.write(WORK/"LoadingFix/Build.json", "Build.json")
        for row in rows:
            route = WORK/"DeviceRoutes"/f"L{row['level']}.json"
            target.write(route, f"Routes/{route.name}")
    temporary.replace(archive)
    with (HERE/"AndroidComboClears.csv").open("w", newline="", encoding="utf-8") as stream:
        writer = csv.DictWriter(stream, fieldnames=rows[0].keys())
        writer.writeheader()
        writer.writerows(rows)
    summary = dict(attempts=len(rows),won=len(rows),moves=sum(r["used"] for r in rows),combinations=sum(counts.values()),
                   perKind=dict(sorted(counts.items())),normalSpeedPerKind=dict(sorted(normal.items())),
                   normalSpeedLevels=[r["level"] for r in rows if r["playback"] == 1],finalWallet=wallet,
                   apkSHA256=manifest["apkSHA256"],profilesPreserved=manifest["profilesBefore"],archiveSHA256=sha(archive))
    (HERE/"AndroidComboSummary.json").write_text(json.dumps(summary, indent=2)+"\n", encoding="utf-8")
    print(summary["attempts"], "Android wins,", summary["moves"], "moves,", summary["combinations"], "merged pairs")


if __name__ == "__main__":
    main()
