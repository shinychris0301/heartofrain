"""Verify and archive the individual touchscreen attempts from the single LDPlayer guest."""
import hashlib
import json
from collections import Counter
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

from PIL import Image


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORK = ROOT / ".verification-cache/PlayerReview301_400"
DEVICE = WORK / "Device"
LEVELS = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"


def load(path):
    return json.loads(path.read_bytes())


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    guest = load(DEVICE / "Device.json")
    assert guest["slot"] == 1 and guest["serial"] == "127.0.0.1:5557"
    files = [DEVICE / "Device.json"]
    levels, effects = [], Counter()
    for level in range(301, 401):
        path = DEVICE / f"L{level}.json"
        row = load(path)
        source = LEVELS / f"C{(level-1)//50+1:02d}_L{level}.json"
        definition = load(source)
        assert row["level"] == level and row["moveBudget"] == definition["movesProposal"]
        assert row["apkSHA256"] in guest["builds"].values()
        if row.get("attemptId"):
            seed_bytes = hashlib.sha256(("hotr-attempt-seed-v1|" + row["attemptId"]).encode()).digest()[:4]
            assert row["seed"] == (int.from_bytes(seed_bytes, "big") or 1)
        assert {(p["x"], p["y"]) for p in row["mask"]} == {(p["x"], p["y"]) for p in definition["activeCells"]}
        assert {g["family"]: g["count"] for g in row["goals"]} == {g["family"]: g["count"] for g in definition["goals"]}
        assert row["openingChoices"] > 0 and not row["findings"], (level,row["findings"])
        moves = row["inputs"]
        assert moves and moves[0]["before"] == row["openingFingerprint"]
        assert all(m["kind"] in ("swap", "tap") and m["choices"] > 0 for m in moves)
        assert all(prev["after"] == current["before"] for prev, current in zip(moves, moves[1:]))
        assert row["movesLeft"] == row["moveBudget"] - len(moves)
        before, settled = row["before"], row["settlement"]
        won = row["status"] == "Won"
        assert row["status"] in ("Won", "Out of moves") and settled["attemptState"] == ("Won" if won else "Lost")
        assert before["completed"] == level-1 and settled["completed"] == level-1+int(won)
        assert settled["coins"] == before["coins"] + (50 if won else 0)
        assert settled["stars"] == before["stars"] + int(won)
        assert settled["lives"] == before["lives"] - int(not won)
        assert all(before[key] == settled[key] == [0]*4 for key in ("tools", "starting"))
        assert won or row["movesLeft"] == 0
        files.append(path)
        for field in ("opening", "terminal"):
            image = DEVICE / row[field]
            with Image.open(image) as capture:
                assert capture.size == (900,1600)
            files.append(image)
        for image in [row.get("introductionScreen")] + [s.get("screen") for s in row.get("lesson",[])]:
            if image:
                files.append(DEVICE / image)
        for retry in range(1, row.get("loadingRetries", 0) + 1):
            files.append(DEVICE / f"L{level}-LoadingRetry{retry}.webp")
        effects.update(set(row.get("effects") or []))
        levels.append(dict(level=level, status=row["status"], seed=row["seed"], actions=len(moves), movesLeft=row["movesLeft"],
                           playbackSpeed=row["playback"], loadingRetries=row.get("loadingRetries", 0),
                           levelSHA256=digest(source), apkSHA256=row["apkSHA256"]))
    archive = HERE / "AndroidAttempts.zip"
    temporary = archive.with_suffix(".tmp")
    with ZipFile(temporary, "w", ZIP_DEFLATED, compresslevel=5) as target:
        for file in sorted(set(files)):
            target.write(file,file.name)
    temporary.replace(archive)
    summary = dict(guest=guest, attempts=len(levels), wins=sum(row["status"] == "Won" for row in levels),
                   touches=sum(row["actions"] for row in levels), effectFamiliesByLevel=dict(sorted(effects.items())),
                   archiveSHA256=digest(archive), levels=levels)
    (HERE/"AndroidResults.json").write_text(json.dumps(summary,indent=2)+"\n",encoding="utf-8")
    print(f"{summary['attempts']} Android attempts, {summary['wins']} wins, {summary['touches']} accepted board inputs")


if __name__ == "__main__":
    main()
