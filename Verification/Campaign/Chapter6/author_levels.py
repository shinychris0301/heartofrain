"""Rebuild the Chapter 6 level assets from the recorded Android openings."""
import argparse
import hashlib
import importlib.util
import json
import re
import uuid
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
spec = importlib.util.spec_from_file_location("chapter_five", HERE.parent / "Chapter5/author_levels.py")
chapter_five = importlib.util.module_from_spec(spec)
spec.loader.exec_module(chapter_five)
author, LEDGERS = chapter_five.author, chapter_five.LEDGERS
GOALS = dict(chapter_five.GOALS, owls="riverfish", spikes="spiketrap", spiketraps="spiketrap",
             mummies="mummy", violets="violet", luckylockers="laser")
NAMES = (
    "The Garden Path|The Potter's Stair|Spring Ribbons|Two Banks|The Glass Gate|"
    "The Lily Pond|Gardener's Lane|Over the Water|Fern Columns|The Copper Door|"
    "Linen Sprouts|Violets and Linen|The Narrow Crossing|The Long Walk|Four Lanterns|"
    "The Rain Pavilion|Ribbon Steps|Pumpkin Brook|The Carver's Bed|The Lower Garden|"
    "The Coil Walk|Courtyard Steps|Petals on the Path|The Spring Walk|The Walled Garden|"
    "The Crystal Brook|The Flower Wall|The Violet Banks|Ribbons and Linen|The Guardian Path|"
    "Bottled Spring|The Terraced Beds|The Crossing|Bent Ice|The Jewel Garden|"
    "The Sculptor's Walk|Knights by the Spring|Under the Violets|The Orchard Steps|The Thorn Garden|"
    "The Frost Bridge|The Diagonal Path|The Twin Chambers|The Ribbon Stair|The Twin Gates|"
    "The Lower Terrace|The Bottle Walk|The Emerald Steps|The Inner Garden|The Garden of Clear Water"
).split("|")


def json_bytes(value):
    return (json.dumps(value, ensure_ascii=False, indent=2) + "\n").encode()


def bind_campaign(paths, check):
    catalog = ROOT / "Unity/Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset"
    raw = catalog.read_bytes()
    eol = b"\r\n" if b"\r\n" in raw else b"\n"
    head, rest = raw.split(b"  levels:" + eol, 1)
    original, tail = rest.split(b"  surfaces:" + eol, 1)
    legacy_lines = original.splitlines(keepends=True)
    existing = re.findall(rb"guid: ([0-9a-f]{32}),", original)
    if len(legacy_lines) != len(existing) or len(existing) < 250 or len(existing) % 50:
        raise ValueError("Unexpected M48 campaign level list")
    for n, bound in enumerate(existing[:250], 1):
        meta = author.LEVELS / f"C{(n-1)//50+1:02d}_L{n:03d}.json.meta"
        if re.search(rb"(?m)^guid: ([a-f0-9]{32})", meta.read_bytes())[1] != bound:
            raise ValueError(f"The existing M48 binding for level {n} differs from its asset GUID")
    new_lines = []
    for path in paths:
        guid = re.search(rb"(?m)^guid: ([a-f0-9]{32})", path.with_suffix(".json.meta").read_bytes())[1]
        if guid in existing[:250]:
            raise ValueError(f"Duplicate campaign GUID for {path.name}")
        new_lines.append(b"  - {fileID: 4900000, guid: " + guid + b", type: 3}" + eol)
    if len(set(new_lines)) != 50:
        raise ValueError("Duplicate Chapter 6 level GUID")
    catalog_data = (head + b"  levels:" + eol + b"".join(legacy_lines[:250] + new_lines + legacy_lines[300:])
                    + b"  surfaces:" + eol + tail)
    chapter_five.write(catalog, catalog_data, check)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    placements, extras = author.inputs(HERE, ("251_275", "276_300"))
    numbers = range(251, 301)
    if len(NAMES) != 50 or set(placements) != set(numbers):
        raise ValueError("Chapter 6 needs fifty distinct board transcriptions")
    bank = author.ch3.templates()
    meta = (author.LEVELS / "C05_L250.json.meta").read_text("utf-8")
    outputs, receipts, paths = {}, [], []
    for n in numbers:
        level, receipt = author.build(n, placements[n], extras.get(str(n), {}), bank,
                                      ledger_dir=LEDGERS, names=NAMES, goal_map=GOALS)
        path = author.LEVELS / (level["id"] + ".json")
        serialized = json_bytes(level)
        outputs[path] = serialized
        guid = uuid.uuid5(uuid.NAMESPACE_URL, "heartoftherain/chapter6/" + path.name).hex
        outputs[path.with_suffix(".json.meta")] = re.sub(r"(?m)^guid: .*$", "guid: " + guid, meta).encode()
        receipt.update(definitionSHA256=hashlib.sha256(serialized).hexdigest(),
                       ledger=(LEDGERS / f"Level{n}.json").relative_to(ROOT).as_posix())
        receipts.append(receipt)
        paths.append(path)
    outputs[HERE / "Sources.json"] = json_bytes(receipts)
    for path, data in outputs.items():
        chapter_five.write(path, data, args.check)
    bind_campaign(paths, args.check)


if __name__ == "__main__":
    main()
