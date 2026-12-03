"""Compare all16 Level55 reference colors with an actual measured OS opening.

The source table uses15 settled cells and the Sun's translated pre-bonus frame.
Both source and Android classifications use pixels; report modelcolors are not
accepted as pixel outcomes. Staging/parsing this tool does not execute ADB.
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
    evidence_path = root/"Verification/Campaign/Chapter2Reference/Level55Review/OpeningColorEvidence.json"
    evidence = json.loads(evidence_path.read_text(encoding="utf-8-sig"))
    definition_path = root/"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L055.json"
    definition = json.loads(definition_path.read_text(encoding="utf-8-sig"))
    assert evidence["status"] == "PASS" and evidence["level"] == 55 and evidence["count"] == 16
    expected = {(p["x"], p["y"]): p["color"] for p in definition["initialTiles"]}
    assert len(expected) == 16 and set(expected.values()) <= {1, 2, 4, 5}
    report = json.loads(args.measured_report.read_text(encoding="utf-8-sig"))
    actual = Image.open(args.screenshot).convert("RGB")
    assert report["revision"] == "level55-vault-turtles-v1" and report["currentLevel"] == 55
    assert report["configSHA256"] == sha(definition_path)
    assert actual.size == (report["width"], report["height"]) == (900, 1600)
    assert (report["columns"], report["rows"], report["activeCells"]) == (9, 10, 90)
    assert (report["turn"], report["moves"], report["coins"], report["crates"], report["eggs"], report["carts"]) == (0, 21, 18, 10, 44, 2)
    assert (report["worldTurtles"], report["deferredTurtles"], report["vaultMembers"]) == (0, 2, 30)
    centres = {(c["x"], c["y"]): c for c in report["cellCenters"]}
    assert set(centres) == {(x, y) for x in range(9) for y in range(10)}
    radius = max(10, round(math.hypot(report["boardColumnDX"], report["boardColumnDY"])*.28))
    images, cells = {}, []
    symbols = {1: "g", 2: "r", 4: "y", 5: "b"}
    assert len({(c["x"], c["y"]) for c in evidence["cells"]}) == 16
    for c in evidence["cells"]:
        x, y = c["x"], c["y"]
        assert expected[x, y] == c["color"] and symbols[c["color"]] == c["symbol"]
        source_path = root/c["source"]["path"]
        assert sha(source_path) == c["source"]["sha256"]
        if source_path not in images:
            images[source_path] = Image.open(source_path).convert("RGB")
        reference_class, reference_counts = classify(images[source_path], *c["pixelCenter"], 6)
        centre = centres[x, y]
        actual_class, actual_counts = classify(actual, round(centre["screenX"]), round(centre["screenY"]), radius)
        cells.append(dict(x=x, y=y, expected=c["symbol"], reference=reference_class,
                          android=actual_class, source=c["source"], sourcePixelCenter=c["pixelCenter"],
                          sourcePixelCounts=reference_counts, androidPixelCounts=actual_counts,
                          passed=reference_class == actual_class == c["symbol"]))
    mismatches = sum(not c["passed"] for c in cells)
    result = dict(status="PASS" if not mismatches else "FAIL", checked=16, mismatches=mismatches,
                  cells=cells, scope="Read-only mixed-source/Android actual-pixel classification.15settledsourcecells+1prebonusSun; no mechanics/privateRNG/FPS proof.",
                  sourceEvidence=str(evidence_path.relative_to(root)), sourceEvidenceSHA256=sha(evidence_path),
                  definition=str(definition_path.relative_to(root)), definitionSHA256=sha(definition_path),
                  measuredReport=str(args.measured_report), measuredReportSHA256=sha(args.measured_report),
                  screenshot=str(args.screenshot), screenshotSHA256=sha(args.screenshot))
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(result, indent=2)+"\n", encoding="utf-8")
    print(json.dumps({k: result[k] for k in ("status", "checked", "mismatches", "screenshotSHA256")}))
    if mismatches:
        raise SystemExit(1)

if __name__ == "__main__":
    main()
