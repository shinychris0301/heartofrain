"""Rebuild Chapter 5 from photographed placements and native reference ledgers."""
import argparse
import hashlib
import importlib.util
import json
import re
import uuid
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
spec = importlib.util.spec_from_file_location("board_author", HERE.parent / "Chapter4/author_levels.py")
author = importlib.util.module_from_spec(spec)
spec.loader.exec_module(author)
LEDGERS = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign201_300/Layouts"
NAMES = """Springhouse Reach|Carver's Stair|Ribbon Weir|Willow Pools|The Twin Locks|Sheaf and Sickle|Lamplighter's Crossing|Spirits of the Mill|The Glass Pantry|Channel Steps|Lantern Loom|Frosted Bend|The Long Bank|The Quarry Path|The Granary Keys|Water Furrows|Winter Petals|Eight Green Reeds|Millwright's Walk|The Market Gate|Harvest Runnels|The Spillway|Gardener's Spring|The Old Granary|The Buried Lock|Winding Brook|The Orchard Well|Market Day|The Millrace|The Keeper's Store|The Nectar Garden|Blossom Steps|The Egg Market|Honey Court|The Thorn Grate|Harvest Ribbons|Two Springs|The Frozen Larder|The Knight's Garden|The Coppersmith|The Fish Market|Lantern Court|The Harvest Yard|Flowers under Glass|The Gatehouse|The Sweetwater Mill|The Lamplit Walk|The Bottling Yard|The Carver's Garden|Bread for Every Table""".split("|")
GOALS = dict(author.GOALS, pufferfish="riverfish", fish="riverfish", sculpture="sculpture",
             purplevines="violet", hungryflower="bloom", hungryflowers="bloom",
             violet="violet", spiketrap="spiketrap", egg="egg", emerald="emerald",
             purpledevice="camera", balloons="rainlight", jewels="lockergem")


def write(path, data, check):
    if path.exists() and path.read_bytes() == data:
        return
    if check:
        raise ValueError(f"{path.name} differs from its source")
    path.write_bytes(data)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    options = parser.parse_args()
    placements, extras = author.inputs(HERE, ("201_225", "226_250"))
    numbers = range(201, 251)
    if len(NAMES) != 50 or set(placements) != set(numbers):
        raise ValueError("Chapter 5 requires 50 distinct, reviewed boards")
    bank = author.ch3.templates()
    receipts = []
    meta = (author.LEVELS / "C05_L201.json.meta").read_text(encoding="utf-8")
    for number in numbers:
        level, receipt = author.build(number, placements[number], extras.get(str(number), {}), bank,
                                      ledger_dir=LEDGERS, names=NAMES, goal_map=GOALS)
        path = author.LEVELS / (level["id"]+".json")
        serialized = (json.dumps(level, indent=2, ensure_ascii=False)+"\n").encode()
        write(path, serialized, options.check)
        metapath = path.with_suffix(".json.meta")
        if not metapath.exists():
            guid = uuid.uuid5(uuid.NAMESPACE_URL, "heartoftherain/chapter5/"+path.name).hex
            write(metapath, re.sub(r"(?m)^guid: .*$", "guid: "+guid, meta).encode(), options.check)
        receipt.update(definitionSHA256=hashlib.sha256(serialized).hexdigest(),
                       ledger=(LEDGERS / f"Level{number}.json").relative_to(ROOT).as_posix())
        receipts.append(receipt)
    write(HERE/"Sources.json", (json.dumps(receipts, indent=2, ensure_ascii=False)+"\n").encode(), options.check)


if __name__ == "__main__":
    main()
