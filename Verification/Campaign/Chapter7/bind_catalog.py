"""Verify the live ordering and append Chapter 7 without changing earlier bindings."""
import argparse
from pathlib import Path
import re


ROOT = Path(__file__).resolve().parents[3]
GAME = ROOT / "Unity/Assets/HeartOfTheRain"


def bind(check):
    catalog = GAME / "M48/M48Chapter01Boards.asset"
    original = catalog.read_bytes()
    eol = b"\r\n" if b"\r\n" in original else b"\n"
    head, body = original.split(b"  levels:" + eol, 1)
    entries, tail = body.split(b"  surfaces:" + eol, 1)
    bindings = entries.splitlines(keepends=True)
    if len(bindings) not in (300, 350, 400):
        raise ValueError(f"Unexpected live level count {len(bindings)}")
    lines = bindings[:350]
    expected = []
    for level in range(1, 351):
        definition = GAME / f"M47/Data/Levels/C{(level-1)//50+1:02}_L{level:03}.json"
        if not definition.is_file():
            raise FileNotFoundError(definition)
        meta = definition.with_suffix(".json.meta")
        [guid] = re.findall(rb"(?m)^guid: ([0-9a-f]{32})\r?$", meta.read_bytes())
        expected.append(b"  - {fileID: 4900000, guid: " + guid + b", type: 3}" + eol)
    if len(set(expected)) != 350 or expected[:len(lines)] != lines:
        raise ValueError("Existing bindings disagree with the level metadata")
    if len(lines) == len(expected):
        return
    if check:
        raise ValueError("Chapter 7 levels are missing from the catalog")
    catalog.write_bytes(head + b"  levels:" + eol + b"".join(expected) + b"  surfaces:" + eol + tail)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    bind(parser.parse_args().check)
