"""Compare all21 clean-reference Level53 colors with an actual OS screenshot.

The app's measured cell projection locates pixel crops; classifications come
from the original reference image and actual Android pixels, not model colors.
This does not establish obstacle mechanics or performance.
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
    assert sum(counts.values()) > 100, "Tile is obscured or outside its expected pixel crop"
    return max(counts, key=counts.get), counts


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("screenshot", type=Path)
    parser.add_argument("measured_report", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[4]
    recovery_path = root/"Verification/Campaign/Chapter2Reference/Level53Review/RecoveredOpeningColors.json"
    recovery = json.loads(recovery_path.read_text(encoding="utf-8-sig"))
    source_info = next(s for s in recovery["sources"] if "/SourceFrames/Entry/" in s["path"] and s["path"].endswith(".png"))
    source_path = root/source_info["path"]
    assert sha(source_path) == source_info["sha256"], "Clean pre-event reference pixels changed"
    source = Image.open(source_path).convert("RGB")
    actual = Image.open(args.screenshot).convert("RGB")
    report = json.loads(args.measured_report.read_text(encoding="utf-8-sig"))
    assert report["revision"] == "level53-turtles-terraces-v1" and report["currentLevel"] == 53
    assert actual.size == (report["width"], report["height"])
    assert report["columns"] == 9 and report["rows"] == 11 and report["activeCells"] == 93
    assert report["turn"] == 0 and report["moves"] == 18 and report["eggs"] == 48 and report["crates"] == 21 and report["carts"] == 3
    centres = {(c["x"], c["y"]): c for c in report["cellCenters"]}
    assert len(centres) == 93 and all((x, 10) not in centres for x in range(6))
    pitch = math.hypot(report["boardColumnDX"], report["boardColumnDY"])
    radius = max(10, round(pitch*.28))
    kinds = {1: "g", 2: "r", 4: "y", 5: "b"}
    cells = []
    for cell in recovery["allKnownCells"]:
        x, y = cell["x"], cell["y"]
        centre = centres[x, y]
        sx, sy = cell["pixelCenter"]
        reference_class, reference_counts = classify(source, sx, sy, 24)
        actual_class, actual_counts = classify(actual, round(centre["screenX"]), round(centre["screenY"]), radius)
        expected = kinds[cell["color"]]
        cells.append(dict(x=x, y=y, expected=expected, reference=reference_class,
                          android=actual_class, referencePixelCounts=reference_counts,
                          androidPixelCounts=actual_counts,
                          passed=reference_class == actual_class == expected))
    assert len(cells) == 21
    mismatches = sum(not c["passed"] for c in cells)
    result = dict(status="PASS" if not mismatches else "FAIL", checked=21,
                  mismatches=mismatches, cells=cells,
                  scope="Read-only actual Android opening pixel comparison against clean pre-event reference colors; measured projection locates crops. No mechanics, private RNG or FPS claim.",
                  recovery=str(recovery_path.relative_to(root)), recoverySHA256=sha(recovery_path),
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
