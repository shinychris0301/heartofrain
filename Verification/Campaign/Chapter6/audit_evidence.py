"""Verify the retained Match Villains evidence used to transcribe Chapter 6."""
import hashlib
import json
from pathlib import Path


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
DERIVED = ROOT / "Verification/Evidence/MatchVillains237/Derived"
LEVELS = range(251, 301)


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def verify_file(record):
    path = ROOT / record["file"]
    actual = hashlib.sha256(path.read_bytes()).hexdigest()
    if actual != record["sha256"].lower():
        raise ValueError(f"{path.name} differs from its retained source")
    return record["file"]


def main():
    study = read(DERIVED / "Completion300/Checks.json")
    wins = {row["level"]: row for row in study["source_audit"]}
    sources = read(HERE / "Sources.json")
    if [row["level"] for row in sources] != list(LEVELS):
        raise ValueError("Chapter 6 needs one source receipt for each level from 251 to 300")
    extras = dict(read(HERE / "sources251_275.json"), **read(HERE / "sources276_300.json"))
    total_cells = 0
    recovered = 0
    obscured = 0
    frames = set()
    clips = set()
    panel_pairs = 0
    for row in sources:
        number = row["level"]
        win = wins[number]
        layout = read(ROOT / row["ledger"])
        physical = layout["playable_rows"]
        columns = layout["geometry"]["cols"]
        if (len(physical) != layout["geometry"]["rows"] or
                any(line != sorted(set(line)) or any(c < 0 or c >= columns for c in line) for line in physical)):
            raise ValueError(f"Level {number} has an invalid source mask")
        cells = sum(map(len, physical))
        if (cells != row["cells"] or cells != win["physical_cells"] or layout["level"] != number
                or layout["reviewed_source"] != win["opening"]):
            raise ValueError(f"Level {number} disagrees with the original capture records")
        frames.add(verify_file(win["opening"]))
        frames.add(verify_file(win["home"]))
        receipt = read(ROOT / win["win_source"])
        if receipt["level"] != number or receipt["result"] != "win":
            raise ValueError(f"Missing original win evidence for level {number}")
        extra = extras.get(str(number), {})
        photo = extra.get("source", win["opening"]["file"])
        if photo != row["reference"]:
            raise ValueError(f"Level {number} used a different opening")
        frames.add(verify_file({"file": photo, "sha256": row["sha256"]}))
        for witness in extra.get("witnesses", []):
            frames.add(verify_file(witness))
        for clip in extra.get("clips", []):
            if not 0 <= clip["startSeconds"] < clip["endSeconds"]:
                raise ValueError(f"Level {number} has an invalid footage interval")
            clips.add(verify_file(clip))
        for panel in layout.get("covered_panels", []):
            frames.add(verify_file(panel["closed"]))
            frames.add(verify_file(panel["open"]))
            panel_pairs += 1
        grid = "".join(row["colorGridTopDown"])
        recovered += sum(grid.count(color) for color in "grby")
        obscured += grid.count("?")
        total_cells += cells
    print(f"{len(sources)} Match Villains openings and wins, {total_cells} playable cells, "
          f"{panel_pairs} pairs of panel witnesses, {len(frames)} distinct image hashes and "
          f"{len(clips)} footage hashes verified.")
    print(f"Ordinary tile colors in the authoring receipts: {recovered} sampled and {obscured} obscured.")


if __name__ == "__main__":
    main()
