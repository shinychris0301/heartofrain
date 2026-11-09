"""Bind the validated nine-column candidate while retaining old saved-attempt art.

Only the twenty wide boards change.  M48's original resource textures remain
intact for VersionedLevel117; new active textures get separate resource paths.
"""
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
CAMPAIGN = ROOT / "Verification/Campaign/NineColumns228"
CHANGED = tuple(range(21, 31)) + tuple(range(41, 51))


def sha(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def stage(game: Path, allow_main: bool = False) -> dict:
    game = game.resolve()
    if not game.is_dir() or (game == (ROOT / "Unity").resolve() and not allow_main):
        raise ValueError("An isolated Unity project is required")
    assets = game / "Assets/HeartOfTheRain"
    board_asset = assets / "M48/M48Chapter01Boards.asset"
    before_asset = board_asset.read_text("utf-8")
    result = {}
    for key, suffix in (("surfaceResources", "Surface"), ("maskResources", "AlphaMask")):
        match = re.search(r"(?m)^  " + key + r":\r?\n((?:  - M48Textures/[^\r\n]+\r?\n){50})", before_asset)
        if not match:
            raise ValueError("Unexpected M48 " + key + " binding")
        result[key] = (match, match.group(1).splitlines())
    original_manifest = json.loads((assets / "Resources/HOTR_LegacyLevels117/Graphics.json").read_text("utf-8"))["entries"]
    entries = []
    for level in CHANGED:
        stem = f"C01_L{level:03}"
        source = assets / "M47/Data/Levels" / f"{stem}.json"
        candidate = CAMPAIGN / "Levels" / f"{stem}.json"
        old = source.read_bytes()
        new = candidate.read_bytes()
        old_data = json.loads(old.decode("utf-8-sig"))
        new_data = json.loads(new.decode("utf-8-sig"))
        legacy = original_manifest[level - 1]
        if old_data["columns"] != 11 or old_data["rows"] != 11 or new_data["columns"] != 9 or not 9 <= new_data["rows"] <= 11:
            raise ValueError(stem + " dimensions changed since candidate review")
        if sha(old) != legacy["config"]:
            raise ValueError(stem + " old attempt hash does not match legacy resource")
        for key, suffix in (("surfaceResources", "Surface"), ("maskResources", "AlphaMask")):
            row = result[key][1][level - 1]
            expected = legacy["surface" if key == "surfaceResources" else "mask"]
            if row.strip() != "- " + expected:
                raise ValueError(stem + " legacy graphics binding changed")
            current = assets / "M48/Resources" / (expected + ".png")
            if not current.is_file() or sha(current.read_bytes()) != legacy["surfaceSHA256" if key == "surfaceResources" else "maskSHA256"]:
                raise ValueError(stem + " old graphics are not preserved")
            proposed = CAMPAIGN / "Art" / f"{stem}_{suffix}.png"
            if not proposed.is_file() or not (assets / "M47/Art/Boards" / f"{stem}_{suffix}.png.meta").is_file():
                raise ValueError(stem + " candidate art/import settings missing")
        entries.append((level, stem, source, new))
    # Validation above completes before changing any active board.
    for level, stem, source, new in entries:
        source.write_bytes(new)
        for key, suffix in (("surfaceResources", "Surface"), ("maskResources", "AlphaMask")):
            proposed = (CAMPAIGN / "Art" / f"{stem}_{suffix}.png").read_bytes()
            source_art = assets / "M47/Art/Boards" / f"{stem}_{suffix}.png"
            source_art.write_bytes(proposed)  # Retain the source texture GUID.
            original_path = original_manifest[level - 1]["surface" if key == "surfaceResources" else "mask"]
            original_meta = (assets / "M48/Resources" / (original_path + ".png.meta")).read_text("utf-8")
            new_name = f"Live293_{stem}_{suffix}"
            new_path = assets / "M48/Resources/M48Textures" / (new_name + ".png")
            if new_path.exists() or new_path.with_suffix(".png.meta").exists():
                raise ValueError("Fresh active graphics path required: " + new_name)
            new_path.write_bytes(proposed)
            new_guid = hashlib.md5(("HOTR-Live293-" + new_name).encode()).hexdigest()
            new_path.with_suffix(".png.meta").write_text(re.sub(r"(?m)^guid: [0-9a-f]{32}$", "guid: " + new_guid, original_meta), "utf-8")
            result[key][1][level - 1] = "  - M48Textures/" + new_name
    updated = before_asset
    for key in ("surfaceResources", "maskResources"):
        match, lines = result[key]
        updated = updated.replace(match.group(1), "\n".join(lines) + "\n", 1)
    board_asset.write_text(updated, "utf-8")
    return {"changedLevels": list(CHANGED), "oldGraphicsRetained": True,
            "activeBoardAssetSha256": sha(board_asset.read_bytes())}


if __name__ == "__main__":
    import argparse
    parser = argparse.ArgumentParser()
    parser.add_argument("game", type=Path)
    parser.add_argument("--apply-main", action="store_true", help="Apply validated candidate to the source project after native verification")
    args = parser.parse_args()
    print(json.dumps(stage(args.game, args.apply_main)))
