"""Check the approved 9-column, 9-11-row campaign against actual level JSON.

This is a source-data gate. It cannot establish Android rendering, balance,
backend compatibility, or safe migration of an existing attempt.
"""

import argparse
import hashlib
import json
from pathlib import Path


def audit(levels: Path, manifest: Path | None = None, art: Path | None = None) -> dict:
    expected = None
    if manifest:
        expected = {entry["level"]: entry["levelSHA256"] for entry in json.loads(manifest.read_text(encoding="utf-8"))["levels"]}
    failures = []
    heights = {9: 0, 10: 0, 11: 0}
    masks_checked = 0
    configurations = set()
    for number in range(1, 51):
        path = levels / f"C01_L{number:03}.json"
        try:
            raw = path.read_bytes()
            data = json.loads(raw.decode("utf-8-sig"))
        except (OSError, UnicodeError, ValueError) as error:
            failures.append(f"L{number}: unreadable: {error}")
            continue
        if data.get("globalLevel") != number:
            failures.append(f"L{number}: level identifier mismatch")
        rows, columns = data.get("rows"), data.get("columns")
        if columns != 9:
            failures.append(f"L{number}: {columns} columns; expected 9")
        if rows not in heights:
            failures.append(f"L{number}: {rows} rows; expected 9-11")
        else:
            heights[rows] += 1
        cells = data.get("activeCells") or []
        if not cells or any(not isinstance(cell.get("x"), int) or not isinstance(cell.get("y"), int)
                            or not (0 <= cell["x"] < columns and 0 <= cell["y"] < rows)
                            for cell in cells):
            failures.append(f"L{number}: active cell outside board")
        else:
            active = {(cell["x"], cell["y"]) for cell in cells}
            obstacles = tuple(sorted((item["family"], item["x"], item["y"], item["hp"])
                                     for item in data.get("obstacles", [])))
            configurations.add((rows, columns, tuple(sorted(active)), obstacles))
            if art:
                from PIL import Image
                stem = f"C01_L{number:03}"
                try:
                    with Image.open(art / f"{stem}_Surface.png") as source, Image.open(art / f"{stem}_AlphaMask.png") as mask:
                        expected_size = (columns * 64 + 30, rows * 64 + 30)
                        if source.size != expected_size or mask.size != expected_size:
                            failures.append(f"L{number}: board art dimensions differ from cells")
                        else:
                            rgba = mask.convert("RGBA")
                            for y in range(rows):
                                for x in range(columns):
                                    alpha = rgba.getpixel((15 + x * 64 + 32, 15 + (rows - 1 - y) * 64 + 32))[3]
                                    if (alpha == 255) != ((x, y) in active):
                                        failures.append(f"L{number}: mask/cell mismatch at {x},{y}")
                            masks_checked += 1
                except (OSError, ValueError) as error:
                    failures.append(f"L{number}: board art unreadable: {error}")
        if expected and hashlib.sha256(raw).hexdigest() != expected.get(number):
            failures.append(f"L{number}: differs from verified candidate hash")
    if len(configurations) != 50:
        failures.append(f"Only {len(configurations)} distinct board configurations")
    return {"status": "PASS" if not failures else "FAIL", "levelsChecked": 50,
            "rowCounts": heights, "distinctConfigurations": len(configurations),
            "masksChecked": masks_checked, "failures": failures,
            "scope": "Level-file dimensions and optional candidate hashes only; not device, gameplay, backend, or migration acceptance."}


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--levels", type=Path, required=True)
    parser.add_argument("--manifest", type=Path)
    parser.add_argument("--art", type=Path)
    parser.add_argument("--report", type=Path)
    args = parser.parse_args()
    result = audit(args.levels, args.manifest, args.art)
    text = json.dumps(result, indent=2) + "\n"
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(text, encoding="utf-8")
    print(json.dumps({"status": result["status"], "levelsChecked": 50,
                      "rowCounts": result["rowCounts"],
                      "distinctConfigurations": result["distinctConfigurations"],
                      "masksChecked": result["masksChecked"], "failures": result["failures"]}))
    raise SystemExit(0 if result["status"] == "PASS" else 1)


if __name__ == "__main__":
    main()
