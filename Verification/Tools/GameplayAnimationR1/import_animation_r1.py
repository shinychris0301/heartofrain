"""Import the approved R1 animation sprites while retaining package GUIDs.

The source ZIP supplies a SHA-256 manifest; the Unity package supplies the
texture import metadata. Run from the repository root with both files in the
user's Downloads directory. The destination is intentionally Resources so the
live board can prefetch only the clips needed by a move.
"""

from __future__ import annotations

import hashlib
import json
from pathlib import Path
import re
import tarfile
import uuid
import zipfile


ROOT = Path(__file__).resolve().parents[3]
DOWNLOADS = Path.home() / "Downloads"
SOURCE = DOWNLOADS / "Heart_of_the_Rain_Animation_Assets_R1_Source.zip"
PACKAGE = DOWNLOADS / "Heart_of_the_Rain_Animation_Assets_R1.unitypackage"
DEST = ROOT / "Unity/Assets/HeartOfTheRain/Gameplay/Art/AnimationR1/Resources/HOTR_AnimationR1"
PREFIX = "Assets/HeartOfTheRain/Gameplay/Art/AnimationR1/"


def folder_meta(path: Path) -> None:
    path.mkdir(parents=True, exist_ok=True)
    meta = Path(str(path) + ".meta")
    if not meta.exists():
        meta.write_text(
            "fileFormatVersion: 2\nguid: " + uuid.uuid4().hex
            + "\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n"
            + "  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
            encoding="utf-8",
        )


def main() -> None:
    with zipfile.ZipFile(SOURCE) as source, tarfile.open(PACKAGE, "r:gz") as package:
        manifest_name = next(n for n in source.namelist() if n.endswith("AnimationManifest.json"))
        manifest = json.loads(source.read(manifest_name))
        entries = {m.name: m for m in package.getmembers() if m.isfile()}
        zip_names = source.namelist()
        existing_guids = set()
        for meta in (ROOT / "Unity/Assets").rglob("*.meta"):
            if DEST in meta.parents:
                continue
            match = re.search(r"(?m)^guid: ([0-9a-f]{32})$", meta.read_text(encoding="utf-8-sig", errors="ignore")[:200])
            if match:
                existing_guids.add(match.group(1))
        for sprite in manifest["sprites"]:
            rel = sprite["path"].removeprefix(PREFIX)
            if rel == sprite["path"] or not rel.endswith(".png") or ".." in Path(rel).parts:
                raise ValueError(f"Invalid package path: {sprite['path']}")
            matches = [name for name in zip_names if name.endswith("/" + rel)]
            if len(matches) != 1:
                raise ValueError(f"Missing/ambiguous ZIP sprite: {rel}")
            content = source.read(matches[0])
            if hashlib.sha256(content).hexdigest() != sprite["sha256"]:
                raise ValueError(f"SHA-256 mismatch: {rel}")
            guid = sprite["guid"]
            if guid in existing_guids:
                raise ValueError(f"GUID collides with current project: {guid}")
            asset = entries.get(f"{guid}/asset")
            metadata = entries.get(f"{guid}/asset.meta")
            if not asset or not metadata or package.extractfile(asset).read() != content:
                raise ValueError(f"Unity package differs from ZIP: {rel}")
            meta = package.extractfile(metadata).read().decode("utf-8")
            if not re.search(rf"(?m)^guid: {guid}$", meta):
                raise ValueError(f"Unity package GUID differs: {rel}")
            # Detailed artwork is repeatedly reduced and rotated on 9–11-column
            # boards. Match the project's corrected R2 artwork filtering.
            meta = meta.replace("enableMipMap: 0", "enableMipMap: 1")
            meta = meta.replace("filterMode: 1", "filterMode: 2")
            meta = meta.replace("textureCompression: 0", "textureCompression: 1")
            target = DEST / rel
            assets_root = ROOT / "Unity/Assets"
            for folder in reversed((target.parent, *target.parent.parents)):
                if folder != assets_root and folder.is_relative_to(assets_root):
                    folder_meta(folder)
            if target.exists() and target.read_bytes() != content:
                raise ValueError(f"Existing import differs: {target}")
            target.write_bytes(content)
            Path(str(target) + ".meta").write_text(meta, encoding="utf-8")
        print(f"Imported and verified {len(manifest['sprites'])} R1 sprites at {DEST}")


if __name__ == "__main__":
    main()
