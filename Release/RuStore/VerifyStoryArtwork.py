"""Verify the directly bound chapter sprites in a packaged Unity Android player."""
import argparse
import hashlib
import io
import json
from pathlib import Path
import re
import struct
from zipfile import ZipFile


ROOT = Path(__file__).resolve().parents[2]
HOME = Path("HeartOfTheRain/App/Home/HomePageAssets.asset")
ART = Path("HeartOfTheRain/Resources/GoldenHeart/ChapterIllustrations")
FIELDS = ("chapterBackground", "chapterTwoBackground", "chapterThreeBackground",
          "chapterFourBackground", "chapterFiveBackground", "chapterSixBackground",
          "chapterSevenBackground", "chapterEightBackground", "chapterNineBackground", "chapterTenBackground",
          "chapterElevenBackground")
IMAGES = [Path("HeartOfTheRain/App/Home/Art/HomeChapter01_Portrait.png"),
          Path("HeartOfTheRain/App/Journey/Art/Chapter02_GoldenHeart.png")]
IMAGES += [ART / f"Chapter{chapter:03d}.jpg" for chapter in range(3, 11)] + [ART / "Chapter011.png"]


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def guid(meta):
    [value] = re.findall(r"^guid: ([0-9a-f]{32})$", meta.read_text("utf-8-sig"), re.M)
    return value


def unpack(stream, fmt):
    return struct.unpack(fmt, stream.read(struct.calcsize(fmt)))


def align(stream):
    stream.seek((-stream.tell()) % 4, io.SEEK_CUR)


def read_name(stream):
    length, = unpack(stream, "<I")
    name = stream.read(length).decode()
    align(stream)
    return name


def cstring(stream):
    start = stream.tell()
    end = stream.getvalue().find(b"\0", start)
    if end < 0:
        raise ValueError("Unterminated Unity asset string")
    stream.seek(end + 1)
    return stream.getvalue()[start:end].decode()


class UnityAsset:
    """Stripped type tree, little-endian v22 loose asset used by the QA and release editors."""

    def __init__(self, package, asset_guid):
        blob = package.read("assets/bin/Data/" + asset_guid)
        self.sha256 = hashlib.sha256(blob).hexdigest()
        if (struct.unpack_from(">I", blob, 8)[0] != 22 or blob[16] != 0
                or struct.unpack_from(">Q", blob, 24)[0] != len(blob)):
            raise ValueError(f"Unrecognized Unity serialized file {asset_guid}")
        data_offset = struct.unpack_from(">Q", blob, 32)[0]
        stream = io.BytesIO(blob)
        stream.seek(48)
        version = cstring(stream)
        platform, type_tree, count = unpack(stream, "<i?I")
        if version not in ("2022.3.62f3", "6000.3.27f1") or (platform, type_tree) != (13, False):
            raise ValueError(f"Unrecognized Unity Android type layout in {asset_guid}")
        self.version = version
        classes = []
        for _ in range(count):
            class_id, = unpack(stream, "<i")
            classes.append(class_id)
            # Stripped flag, script index, optional MonoBehaviour script hash, type hash.
            stream.seek(3 + (16 if class_id == 114 else 0) + 16, io.SEEK_CUR)
        count, = unpack(stream, "<I")
        self.objects = {}
        for _ in range(count):
            align(stream)
            path_id, offset, size, type_index = unpack(stream, "<qqIi")
            start = data_offset + offset
            if not (data_offset <= start <= start + size <= len(blob)):
                raise ValueError(f"Object outside {asset_guid}")
            self.objects[path_id] = (classes[type_index], memoryview(blob)[start:start + size])
        count, = unpack(stream, "<I")
        for _ in range(count):
            stream.seek(4, io.SEEK_CUR)
            align(stream)
            stream.seek(8, io.SEEK_CUR)
        count, = unpack(stream, "<I")
        self.externals = []
        for _ in range(count):
            cstring(stream)
            stream.seek(20, io.SEEK_CUR)  # Unity GUID and external reference type
            self.externals.append(cstring(stream))

    def object(self, path_id, expected_class):
        actual_class, data = self.objects[path_id]
        if actual_class != expected_class:
            raise ValueError(f"Expected Unity class {expected_class} at path {path_id}, got {actual_class}")
        return io.BytesIO(data)


def verify_artwork(apk, assets, inputs_path=None):
    inputs = json.loads(inputs_path.read_bytes()) if inputs_path else None
    issues = []
    chapters = []
    yaml = (assets / HOME).read_text("utf-8-sig")
    progression = assets / "HeartOfTheRain/App/Profile/Runtime/CampaignProgression.cs"
    [maximum] = re.findall(r"public const int MaxSupportedLevel\s*=\s*(\d+);", progression.read_text("utf-8-sig"))
    with ZipFile(apk) as package:
        home = UnityAsset(package, guid((assets / HOME).with_suffix(".asset.meta")))
        [home_id] = [path for path, (cls, _) in home.objects.items() if cls == 114]
        fields = home.object(home_id, 114)
        fields.seek(28)  # GameObject PPtr, enabled flag and padding, script PPtr
        read_name(fields)
        for chapter, (field, image) in enumerate(zip(FIELDS, IMAGES, strict=True), 1):
            if chapter >= 8 and int(maximum) < (chapter - 1) * 50:
                break  # The next chapter's story opens after the preceding 50-level chapter.
            meta = image.with_name(image.name + ".meta")
            expected = guid(assets / meta)
            [bound] = re.findall(rf"^  {field}: \{{fileID: 21300000, guid: ([a-f0-9]{{32}}), type: 3\}}$", yaml, re.M)
            if bound != expected:
                issues.append(f"{field} in source refers to {bound}, expected {expected}")
            entry = {"chapter": chapter, "field": field, "guid": expected,
                     "sourceImage": image.as_posix(), "sourceImageSHA256": digest(assets / image),
                     "sourceImporterSHA256": digest(assets / meta)}
            chapters.append(entry)
            if chapter >= 3:
                importer = (assets / meta).read_text("utf-8-sig")
                if not all(re.search(rf"^  {key}: {value}$", importer, re.M)
                           for key, value in (("spriteMode", 1), ("textureType", 8))):
                    issues.append(f"{meta} does not import a single Sprite")
                if inputs is not None:
                    for path, checksum in ((image, entry["sourceImageSHA256"]), (meta, entry["sourceImporterSHA256"])):
                        if inputs.get(path.as_posix()) != checksum:
                            issues.append(f"Build inputs do not match {path}")
            file_id, sprite_id = unpack(fields, "<iq")
            target = home.externals[file_id - 1] if 0 < file_id <= len(home.externals) else None
            entry.update(externalFileID=file_id, spritePathID=sprite_id, resolvedGuid=target)
            picture = UnityAsset(package, expected)
            entry["assetMemberSHA256"] = picture.sha256
            entry["objectClasses"] = {path: cls for path, (cls, _) in picture.objects.items()}
            if target != expected or not sprite_id:
                issues.append(f"{field} does not resolve to the Sprite in {expected}")
                continue
            sprite = picture.object(sprite_id, 213)
            sprite_name = read_name(sprite)
            # Sprite geometry, pixels per unit, pivot, extrude, polygon flag and render-data key.
            sprite.seek(84, io.SEEK_CUR)
            tag_count, = unpack(sprite, "<I")
            for _ in range(tag_count):
                read_name(sprite)
            sprite.seek(12, io.SEEK_CUR)  # SpriteAtlas PPtr, followed by SpriteRenderData.texture
            texture_file, texture_id = unpack(sprite, "<iq")
            if texture_file != 0 or not texture_id:
                issues.append(f"{field} lacks its local Texture2D")
                continue
            texture = picture.object(texture_id, 28)
            texture_name = read_name(texture)
            # Stripped Android Texture2D headers differ between the QA and release editors.
            texture.seek(8 if picture.version == "2022.3.62f3" else 4, io.SEEK_CUR)
            width, height, texture_format = unpack(texture, "<ii8xi")
            entry.update(spriteName=sprite_name, textureName=texture_name, texturePathID=texture_id,
                         width=width, height=height, textureFormat=texture_format)
            # The numbered illustrations are 941 px wide, with a one-pixel height variation.
            if chapter >= 3 and (width < 941 or height < 1671 or texture_format not in (3, 48)):
                issues.append(f"{field} is {width}x{height}, format {texture_format}. "
                              "Expected full-size artwork in RGB24 or ASTC 4x4.")
            if sprite_name != image.stem or texture_name != image.stem:
                issues.append(f"{field} contains unexpected artwork {sprite_name} / {texture_name}")
    return {"apkSHA256": digest(apk), "homeAssetMemberSHA256": home.sha256,
            "inputsSHA256": digest(inputs_path) if inputs_path else None,
            "chapters": chapters, "issues": issues, "passed": not issues}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk", type=Path)
    parser.add_argument("--assets", type=Path, default=ROOT / "Unity/Assets")
    parser.add_argument("--inputs", type=Path, help="Compare the source image and importer hashes to build Inputs.json")
    parser.add_argument("--output", type=Path, help="Write the JSON receipt")
    args = parser.parse_args()
    result = verify_artwork(args.apk, args.assets, args.inputs)
    text = json.dumps(result, indent=2) + "\n"
    if args.output:
        args.output.write_text(text, encoding="utf-8")
    if result["issues"]:
        raise SystemExit("\n".join(result["issues"]))
    print(len(result["chapters"]), "chapter Sprite and Texture2D bindings verified. APK SHA-256", result["apkSHA256"])
