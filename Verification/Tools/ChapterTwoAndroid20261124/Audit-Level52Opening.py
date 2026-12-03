"""Read-only comparison of all four Level52 ordinary opening tile colors.

Uses retained reference pixels and a fresh Android OS capture. This is not a
mechanics, performance or hidden/occluded obstacle verification.
"""
import argparse
import colorsys
import hashlib
import json
from pathlib import Path

from PIL import Image


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def classify(image, cx, cy, radius):
    counts = dict.fromkeys("rygb", 0)
    for pixel in image.crop((cx-radius, cy-radius, cx+radius+1, cy+radius+1)).getdata():
        hue, saturation, value = colorsys.rgb_to_hsv(*(v/255 for v in pixel))
        if saturation < .45 or value < .18:
            continue
        hue *= 360
        kind = "r" if hue < 25 or hue >= 330 else "y" if hue < 70 else "g" if hue < 170 else "b" if hue < 265 else None
        if kind:
            counts[kind] += 1
    assert sum(counts.values()) > 150, "Tile body is obscured or outside the expected crop"
    return max(counts, key=counts.get), counts


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("screenshot", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[3]
    ledger_path = root/"Verification/Campaign/Chapter2Reference/Layouts/Level052.json"
    ledger = json.loads(ledger_path.read_text(encoding="utf-8-sig"))
    source_path = root/ledger["sources"][0]["path"]
    assert sha(source_path) == ledger["sources"][0]["sha256"], "Retained reference pixels changed"
    reference = Image.open(source_path).convert("RGB")
    actual = Image.open(args.screenshot).convert("RGB")
    assert actual.size == (900, 1600), "Expected the qualified LDPlayer display"
    cells = []
    pitch = ledger["geometry"]["pitch"]
    centre = ledger["geometry"]["firstCellCenter"]
    for row, line in enumerate(ledger["gridTopDown"]):
        for x, kind in enumerate(line):
            if kind not in "rygb":
                continue
            source_class, source_counts = classify(reference, round(centre[0]+pitch[0]*x), round(centre[1]+pitch[1]*row), 27)
            android_class, android_counts = classify(actual, 74+94*x, 449+94*row, 28)
            cells.append(dict(x=x, row=row, ledger=kind, reference=source_class,
                              android=android_class, sourcePixelCounts=source_counts,
                              androidPixelCounts=android_counts,
                              passed=kind == source_class == android_class))
    assert len(cells) == 4, "The retained opening has exactly four ordinary tiles"
    mismatches = sum(not cell["passed"] for cell in cells)
    report = dict(status="PASS" if not mismatches else "FAIL",
                  scope="Fresh Android OS ordinary-tile color comparison against retained reference pixels and ledger; no mechanics or occluded-egg claim.",
                  ledger=str(ledger_path.relative_to(root)), ledgerSHA256=sha(ledger_path),
                  source=str(source_path.relative_to(root)), sourceSHA256=sha(source_path),
                  screenshot=str(args.screenshot), screenshotSHA256=sha(args.screenshot),
                  checked=len(cells), mismatches=mismatches, cells=cells)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, indent=2)+"\n", encoding="utf-8")
    print(json.dumps({k: report[k] for k in ("status", "checked", "mismatches", "screenshotSHA256")}))
    if mismatches:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
