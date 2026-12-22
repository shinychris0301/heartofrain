"""Import the Golden Heart gameplay delivery and derive material shards from its tiles."""

import argparse
import hashlib
import json
import re
from io import BytesIO
from pathlib import Path

from PIL import Image, ImageDraw


HERE = Path(__file__).resolve().parent
UNITY_ASSETS = HERE.parents[2] / "Unity/Assets"
ART_PATH = "HeartOfTheRain/Gameplay/Art/Refresh403/Resources/HOTR_GameplayRefresh403"
SOURCE_PATH = "Assets/GoldenHeart/Match3/Sprites"
GROUPS = {
    "Board": ("BoardAndBoosters", "Board", ("Board_Backplate", "Board_Cell", "Board_CellSelection", "Board_GoldFrame")),
    "Tiles": ("BoardAndBoosters", "Tiles", ("Tile_GreenLeaf", "Tile_RedHeart", "Tile_GoldenSun", "Tile_BlueDrop")),
    "Boosters": ("BoardAndBoosters", "Boosters", ("Booster_SunHammer", "Booster_MuromAxe")),
    "PowerUps": ("PowerUps", "PowerUps", ("PowerUp_SunRocket", "PowerUp_SunRocketVertical", "PowerUp_RainbowSwirl", "PowerUp_StarDynamite")),
    "Effects": ("PowerUps", "Effects/PowerUps", ("FX_LightBeam", "FX_LightRing", "FX_RocketFlame", "FX_SoftLight", "FX_Spark")),
}
TILES = {"Leaf": "Tile_GreenLeaf", "Heart": "Tile_RedHeart", "Sun": "Tile_GoldenSun", "Drop": "Tile_BlueDrop"}
ART_GUID = re.compile(r"(?m)^guid: ([0-9a-f]{32})$")
POLYGONS = (
    ((8, 41), (32, 15), (88, 22), (65, 75), (25, 82)),
    ((11, 71), (38, 13), (75, 29), (88, 63), (55, 85)),
    ((7, 42), (35, 29), (59, 11), (88, 30), (69, 58), (42, 84)),
)
CROPS = {
    "Leaf": ((192, 222), (259, 247), (303, 187)),
    "Heart": ((164, 170), (345, 190), (261, 296)),
    "Sun": ((220, 210), (294, 286), (234, 284)),
    "Drop": ((251, 196), (222, 302), (305, 305)),
}


def sha256(data):
    return hashlib.sha256(data).hexdigest()


def generated_guid(asset):
    return sha256(("GoldenHeart:GameplayArt403:" + asset.relative_to(UNITY_ASSETS).as_posix()).encode())[:32]


def folder_meta(guid):
    return f"fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n"


def write_exact(path, content):
    if path.exists():
        if path.read_bytes() != content:
            raise ValueError(f"Existing asset differs from the delivery: {path}")
    else:
        path.write_bytes(content)


def metadata_path(asset):
    return asset.with_name(asset.name + ".meta")


def guid_from(meta):
    result = ART_GUID.search(meta)
    if not result:
        raise ValueError("Missing Unity asset GUID")
    return result[1]


def import_meta(source, guid, size, readable):
    result = ART_GUID.sub("guid: " + guid, source)
    if readable:
        result = result.replace("  isReadable: 0", "  isReadable: 1")
    result = re.sub(r"(maxTextureSize: |spritePixelsToUnits: )512", rf"\g<1>{size}", result)
    if size != 512:
        # A 96px sprite stays at native resolution on mobile and needs no mips.
        result = result.replace("  spriteMeshType: 0", "  spriteMeshType: 1")
        result = result.replace("maxTextureSize: 96", "maxTextureSize: 128")
    return result.encode()


def crystal_shard(tile, center, polygon):
    scale = 3
    x, y = center
    sample = tile.crop((x - 55, y - 55, x + 55, y + 55)).resize((96, 96), Image.Resampling.LANCZOS)
    if min(sample.getchannel("A").getextrema()) < 128:
        raise ValueError(f"Shard material crop crosses its tile silhouette at {center}")
    mask = Image.new("L", (96 * scale, 96 * scale))
    mask_painter = ImageDraw.Draw(mask)
    points = [(a * scale, b * scale) for a, b in polygon]
    mask_painter.polygon(points, fill=255)
    colored = sample.convert("RGB").resize(mask.size, Image.Resampling.BICUBIC)
    bevels = Image.new("RGBA", mask.size)
    painter = ImageDraw.Draw(bevels)
    painter.polygon([points[0], points[1], points[2], (43 * scale, 48 * scale)], fill=(255, 245, 220, 42))
    painter.line(points[:3], fill=(255, 255, 245, 135), width=3 * scale, joint="curve")
    painter.line(points[2:] + points[:1], fill=(24, 22, 38, 92), width=3 * scale, joint="curve")
    sprite = Image.alpha_composite(colored.convert("RGBA"), bevels)
    sprite.putalpha(mask)
    output = BytesIO()
    sprite.resize((96, 96), Image.Resampling.LANCZOS).save(output, format="PNG", optimize=True)
    return output.getvalue()


def plan_import(incoming, manifest):
    root = UNITY_ASSETS / ART_PATH
    outputs = {}
    receipts = []
    expected = {package: {source["path"]: source["sha256"] for source in record["files"]}
                for package, record in manifest.items() if package != "Companion"}
    for group, (pack, subfolder, names) in GROUPS.items():
        for name in names:
            relative = Path(SOURCE_PATH, subfolder, name + ".png")
            original = incoming / pack / relative
            data = original.read_bytes()
            digest = sha256(data)
            if digest != expected[pack][relative.as_posix()]:
                raise ValueError(f"Sprite differs from the extracted archive: {original}")
            with Image.open(BytesIO(data)) as sprite:
                if sprite.mode != "RGBA" or sprite.size != (512, 512):
                    raise ValueError(f"Unexpected sprite dimensions or alpha: {original}")
                alpha = sprite.getchannel("A")
                min_alpha, max_alpha = alpha.getextrema()
                if min_alpha != 0 or max_alpha < 64:
                    raise ValueError(f"Unexpected sprite transparency: {original}")
                bounds = alpha.getbbox()
            source_meta = metadata_path(original).read_text()
            guid = guid_from(source_meta)
            target = root / group / original.name
            outputs[target] = data
            outputs[metadata_path(target)] = import_meta(source_meta, guid, 512, group == "Board")
            receipts.append(dict(path=target.relative_to(UNITY_ASSETS).as_posix(), sourcePackage=pack,
                                 sourcePath=relative.as_posix(), sha256=digest, guid=guid, alphaBounds=bounds))
    template = (incoming / "PowerUps" / SOURCE_PATH / "Effects/PowerUps/FX_Spark.png.meta").read_text()
    for color, name in TILES.items():
        tile = Image.open(BytesIO(outputs[root / "Tiles" / (name + ".png")]))
        for variant, (center, polygon) in enumerate(zip(CROPS[color], POLYGONS), 1):
            target = root / "Effects" / f"FX_TileShard_{color}_{variant}.png"
            data = crystal_shard(tile, center, polygon)
            guid = generated_guid(target)
            outputs[target] = data
            outputs[metadata_path(target)] = import_meta(template, guid, 96, False)
            receipts.append(dict(path=target.relative_to(UNITY_ASSETS).as_posix(), sourceTile=name + ".png",
                                 sampleCenter=center, polygon=polygon, sha256=sha256(data), guid=guid))
    for directory in (root.parent.parent, root.parent, root, *(root / group for group in GROUPS)):
        outputs[metadata_path(directory)] = folder_meta(generated_guid(directory)).encode()
    return outputs, receipts


def verify_guids(outputs):
    assigned = {}
    for meta, content in outputs.items():
        if meta.suffix != ".meta":
            continue
        guid = guid_from(content.decode())
        if guid in assigned:
            raise ValueError(f"Repeated delivery GUID: {guid}")
        assigned[guid] = meta
    for local in UNITY_ASSETS.rglob("*.meta"):
        match = ART_GUID.search(local.read_text(encoding="utf-8-sig", errors="replace"))
        if match and match[1] in assigned and assigned[match[1]] != local:
            raise ValueError(f"Delivery GUID already belongs to {local}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("incoming", type=Path, help="Extracted BoardAndBoosters, PowerUps, and Companion folders")
    incoming = parser.parse_args().incoming
    manifest = json.loads((incoming / "SourceManifest.json").read_bytes())
    outputs, receipts = plan_import(incoming, manifest)
    verify_guids(outputs)
    for target, data in outputs.items():
        target.parent.mkdir(parents=True, exist_ok=True)
        write_exact(target, data)
    previews = [source for source in manifest["Companion"] if source["path"].endswith((".mp4", ".gif"))]
    receipt = dict(packages={name: {"archive": item["package"], "sha256": item["packageSha256"]}
                            for name, item in manifest.items() if name != "Companion"},
                   previews=previews, receivedSprites=19, derivedShards=12, resources=receipts)
    document = (json.dumps(receipt, ensure_ascii=False, indent=2) + "\n").encode()
    write_exact(HERE / "ArtSources.json", document)


if __name__ == "__main__":
    main()
