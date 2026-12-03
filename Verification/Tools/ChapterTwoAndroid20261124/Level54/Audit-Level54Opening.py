"""Compare all40 reference Level54 colors with a measured actual OS opening.

Projection fields locate crops. Both reference and Android classifications use
actual pixels; the report's model color is not used as a pixel result.
"""
import argparse
import colorsys
import hashlib
import json
import math
from pathlib import Path

from PIL import Image


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def classify(image, cx, cy, radius):
    counts = dict.fromkeys("rygb", 0)
    patch = image.crop((cx-radius, cy-radius, cx+radius+1, cy+radius+1))
    pixels = patch.get_flattened_data() if hasattr(patch, "get_flattened_data") else patch.getdata()
    for pixel in pixels:
        hue, saturation, value = colorsys.rgb_to_hsv(*(v/255 for v in pixel))
        if saturation < .45 or value < .18:
            continue
        hue *= 360
        kind = "r" if hue < 25 or hue >= 330 else "y" if hue < 70 else "g" if hue < 170 else "b" if hue < 265 else None
        if kind:
            counts[kind] += 1
    assert sum(counts.values()) > 100, "Tile is obscured or outside its pixel crop"
    return max(counts, key=counts.get), counts


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("screenshot", type=Path)
    parser.add_argument("measured_report", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[4]
    ledger_path = root/"Verification/Campaign/Chapter2Reference/Layouts/Level054.json"
    ledger = json.loads(ledger_path.read_text(encoding="utf-8-sig"))
    source_info = next(s for s in ledger["sources"] if s["path"].endswith(".png"))
    source_path = root/source_info["path"]
    assert sha(source_path) == source_info["sha256"], "Reference opening pixels changed"
    source = Image.open(source_path).convert("RGB")
    actual = Image.open(args.screenshot).convert("RGB")
    report = json.loads(args.measured_report.read_text(encoding="utf-8-sig"))
    assert report["revision"] == "level54-turtles-lights-v1" and report["currentLevel"] == 54
    assert actual.size == (report["width"], report["height"]) == (900, 1600)
    assert (report["columns"], report["rows"], report["activeCells"]) == (8, 10, 76)
    assert (report["turn"], report["moves"], report["lights"], report["carts"]) == (0, 18, 32, 4)
    centres = {(c["x"], c["y"]): c for c in report["cellCenters"]}
    assert len(centres) == 76 and all((7, y) not in centres for y in range(2, 6))
    pitch = math.hypot(report["boardColumnDX"], report["boardColumnDY"])
    radius = max(10, round(pitch*.28))
    sx0, sy0 = ledger["geometry"]["firstCellCenter"]
    sxpitch, sypitch = ledger["geometry"]["pitch"]
    cells = []
    for row, text in enumerate(ledger["gridTopDown"]):
        for x, expected in enumerate(text):
            if expected not in "rygb":
                continue
            y = ledger["rows"]-1-row
            centre = centres[x, y]
            reference_class, reference_counts = classify(source, round(sx0+x*sxpitch), round(sy0+row*sypitch), 24)
            actual_class, actual_counts = classify(actual, round(centre["screenX"]), round(centre["screenY"]), radius)
            cells.append(dict(x=x, y=y, expected=expected, reference=reference_class,
                              android=actual_class, referencePixelCounts=reference_counts,
                              androidPixelCounts=actual_counts,
                              passed=reference_class == actual_class == expected))
    assert len(cells) == 40
    mismatches = sum(not c["passed"] for c in cells)
    result = dict(status="PASS" if not mismatches else "FAIL", checked=40,
                  mismatches=mismatches, cells=cells,
                  scope="Read-only reference/Android opening pixel comparison. No mechanics, private RNG or FPS claim.",
                  ledger=str(ledger_path.relative_to(root)), ledgerSHA256=sha(ledger_path),
                  source=str(source_path.relative_to(root)), sourceSHA256=sha(source_path),
                  measuredReport=str(args.measured_report), measuredReportSHA256=sha(args.measured_report),
                  screenshot=str(args.screenshot), screenshotSHA256=sha(args.screenshot))
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(result, indent=2)+"\n", encoding="utf-8")
    print(json.dumps({k: result[k] for k in ("status", "checked", "mismatches", "screenshotSHA256")}))
    if mismatches:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
