"""Read-only pixel check of the replacement APK's 36 ordinary opening tiles.

The retained independent source audit supplies the source classifications. This
checks a fresh 900x1600 Android OS screenshot, never edits a gameplay asset, and
does not infer Turtle mechanics from a still image.
"""
import argparse
import colorsys
import hashlib
import json
from pathlib import Path

from PIL import Image


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("screenshot", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[3]
    prior_path = root / "Verification/Campaign/Chapter2Draft/PreviousRevisions/Level051_Build051D/DeviceEvidence/SourcePixelParity.json"
    prior = json.loads(prior_path.read_text(encoding="utf-8-sig"))
    source = root / prior["sourcePath"]
    assert sha(source) == prior["sourceSha256"], "Retained source changed"
    image = Image.open(args.screenshot).convert("RGB")
    assert image.size == (900, 1600), "Expected the qualified LDPlayer display"
    cells = []
    for cell in prior["ordinaryCells"]:
        x, row = cell["x"], cell["row"]
        cx, cy = 74 + 94*x, 449 + 94*row
        counts = dict.fromkeys("rygb", 0)
        for pixel in image.crop((cx-28, cy-28, cx+29, cy+29)).getdata():
            hue, saturation, value = colorsys.rgb_to_hsv(*(v/255 for v in pixel))
            if saturation < .45 or value < .25:
                continue
            hue *= 360
            kind = "r" if hue < 25 or hue >= 330 else "y" if hue < 70 else "g" if hue < 170 else "b" if hue < 265 else None
            if kind:
                counts[kind] += 1
        classified = max(counts, key=counts.get)
        assert sum(counts.values()) > 150, f"Ordinary cell {x},{row} is obscured"
        expected = cell["sourceClass"]
        cells.append(dict(x=x, row=row, reference=expected,
                          android=classified, pixelCounts=counts,
                          passed=classified == expected))
    assert len(cells) == 36
    mismatches = [cell for cell in cells if not cell["passed"]]
    report = dict(status="PASS" if not mismatches else "FAIL",
                  scope="Read-only fresh Android OS opening pixel check against retained independent source classifications; no mechanics or device-input claim.",
                  sourceAudit=str(prior_path.relative_to(root)),
                  sourceAuditSHA256=sha(prior_path),
                  sourceSHA256=sha(source), screenshot=str(args.screenshot),
                  screenshotSHA256=sha(args.screenshot), ordinaryCells=cells,
                  checked=36, mismatches=len(mismatches))
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, indent=2)+"\n", encoding="utf-8")
    print(json.dumps({k: report[k] for k in ("status", "checked", "mismatches", "screenshotSHA256")}))
    if mismatches:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
