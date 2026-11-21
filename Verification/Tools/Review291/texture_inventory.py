"""Review 291: read-only APK size inventory for Heart of the Rain.

Walks every texture .meta under a Unity project's Assets folder, reads the Android
import policy and the source PNG/JPG header, estimates the packaged size per format,
and reconciles that against the real per-file sizes in the signed APK listing
(assets/bin/Data/<guid> files are one file per asset, named by source GUID).

Usage:
  python -I texture_inventory.py <apk_listing.txt> <project_root> [<project_root2>] --out <dir>

Nothing under the projects is modified.
"""
import csv
import json
import math
import os
import re
import struct
import sys
from pathlib import Path

TEXTURE_EXT = {".png", ".jpg", ".jpeg", ".tga", ".psd", ".tif", ".tiff", ".bmp", ".exr", ".gif"}

# UnityEditor.TextureImporterFormat numeric values (2022.3 / 6000).
FORMAT_NAMES = {
    -1: "Automatic", 1: "Alpha8", 2: "ARGB16", 3: "RGB24", 4: "RGBA32", 5: "ARGB32", 7: "RGB16",
    9: "R16", 10: "DXT1", 12: "DXT5", 13: "RGBA16", 14: "RGB48", 15: "RGBA64", 17: "RGBAHalf",
    19: "RGBAFloat", 20: "RGB9E5", 22: "RGB9e5Float", 24: "BC6H", 25: "BC7", 26: "BC4", 27: "BC5",
    28: "DXT1Crunched", 29: "DXT5Crunched", 30: "PVRTC_RGB2", 31: "PVRTC_RGBA2", 32: "PVRTC_RGB4",
    33: "PVRTC_RGBA4", 34: "ETC_RGB4", 41: "EAC_R", 42: "EAC_R_SIGNED", 43: "EAC_RG", 44: "EAC_RG_SIGNED",
    45: "ETC2_RGB4", 46: "ETC2_RGB4_PUNCHTHROUGH_ALPHA", 47: "ETC2_RGBA8", 48: "ASTC_4x4", 49: "ASTC_5x5",
    50: "ASTC_6x6", 51: "ASTC_8x8", 52: "ASTC_10x10", 53: "ASTC_12x12", 54: "ASTC_RGBA_4x4", 55: "ASTC_RGBA_5x5",
    56: "ASTC_RGBA_6x6", 57: "ASTC_RGBA_8x8", 58: "ASTC_RGBA_10x10", 59: "ASTC_RGBA_12x12", 62: "RG16", 63: "R8",
    64: "ETC_RGB4Crunched", 65: "ETC2_RGBA8Crunched", 66: "ASTC_HDR_4x4", 67: "ASTC_HDR_5x5", 68: "ASTC_HDR_6x6",
    69: "ASTC_HDR_8x8", 70: "ASTC_HDR_10x10", 71: "ASTC_HDR_12x12", 72: "RG32", 73: "RGB48", 74: "RGBA64",
}
COMPRESSION_NAMES = {0: "Uncompressed", 1: "Compressed", 2: "CompressedHQ", 3: "CompressedLQ"}

# Bytes per block (block w, block h, bytes) for block formats; bytes per pixel for raw formats.
BLOCK = {
    "DXT1": (4, 4, 8), "DXT5": (4, 4, 16), "BC4": (4, 4, 8), "BC5": (4, 4, 16), "BC6H": (4, 4, 16), "BC7": (4, 4, 16),
    "ETC_RGB4": (4, 4, 8), "ETC2_RGB4": (4, 4, 8), "ETC2_RGB4_PUNCHTHROUGH_ALPHA": (4, 4, 8), "ETC2_RGBA8": (4, 4, 16),
    "EAC_R": (4, 4, 8), "EAC_RG": (4, 4, 16),
    "ASTC_4x4": (4, 4, 16), "ASTC_5x5": (5, 5, 16), "ASTC_6x6": (6, 6, 16), "ASTC_8x8": (8, 8, 16),
    "ASTC_10x10": (10, 10, 16), "ASTC_12x12": (12, 12, 16),
    "ASTC_RGBA_4x4": (4, 4, 16), "ASTC_RGBA_5x5": (5, 5, 16), "ASTC_RGBA_6x6": (6, 6, 16), "ASTC_RGBA_8x8": (8, 8, 16),
}
RAW_BPP = {"Alpha8": 1, "R8": 1, "ARGB16": 2, "RGBA16": 2, "RGB16": 2, "R16": 2, "RG16": 2, "RGB24": 3,
           "RGBA32": 4, "ARGB32": 4, "RGBAHalf": 8, "RGBAFloat": 16, "RGB48": 6, "RGBA64": 8, "RG32": 4}


def read_image_header(path: Path):
    """Return (width, height, has_alpha, note) from PNG/JPEG/TGA headers without decoding."""
    try:
        with open(path, "rb") as f:
            head = f.read(64)
            if head[:8] == b"\x89PNG\r\n\x1a\n":
                w, h = struct.unpack(">II", head[16:24])
                bit_depth, color_type = head[24], head[25]
                # colour types: 0 grey, 2 RGB, 3 palette, 4 grey+alpha, 6 RGBA. Palette may carry tRNS.
                alpha = color_type in (4, 6)
                if color_type == 3:
                    f.seek(8)
                    alpha = False
                    while True:
                        chunk = f.read(8)
                        if len(chunk) < 8:
                            break
                        length, ctype = struct.unpack(">I4s", chunk)
                        if ctype == b"tRNS":
                            alpha = True
                            break
                        if ctype == b"IDAT":
                            break
                        f.seek(length + 4, 1)
                return w, h, alpha, f"png ct{color_type} bd{bit_depth}"
            if head[:2] == b"\xff\xd8":
                f.seek(2)
                while True:
                    marker = f.read(2)
                    if len(marker) < 2 or marker[0] != 0xFF:
                        break
                    if marker[1] in (0xC0, 0xC1, 0xC2):
                        seg = f.read(7)
                        h, w = struct.unpack(">HH", seg[3:7])
                        return w, h, False, "jpeg"
                    length = struct.unpack(">H", f.read(2))[0]
                    f.seek(length - 2, 1)
            if path.suffix.lower() == ".tga":
                w, h = struct.unpack("<HH", head[12:16])
                return w, h, head[16] == 32, "tga"
    except OSError:
        pass
    return 0, 0, False, "unreadable"


def parse_meta(text: str):
    """Extract the importer fields that matter from a TextureImporter .meta."""
    out = {}
    m = re.search(r"(?m)^guid: ([0-9a-f]{32})$", text)
    out["guid"] = m.group(1) if m else ""
    out["is_texture_importer"] = "TextureImporter:" in text
    def grab(key, default=None, cast=int):
        mm = re.search(r"(?m)^\s*%s: (-?\d+)\s*$" % re.escape(key), text)
        return cast(mm.group(1)) if mm else default
    out["textureType"] = grab("textureType")
    out["spriteMode"] = grab("spriteMode")
    out["enableMipMap"] = grab("enableMipMap", 0)
    out["isReadable"] = grab("isReadable", 0)
    out["sRGBTexture"] = grab("sRGBTexture", 1)
    out["alphaIsTransparency"] = grab("alphaIsTransparency", 0)
    out["npotScale"] = grab("npotScale", 0)
    out["streamingMipmaps"] = grab("streamingMipmaps", 0)
    out["maxTextureSize_top"] = grab("maxTextureSize", 2048)
    out["textureCompression_top"] = grab("textureCompression", 1)
    out["crunchedCompression_top"] = grab("crunchedCompression", 0)
    out["compressionQuality_top"] = grab("compressionQuality", 50)
    out["textureFormat_top"] = grab("textureFormat", -1)
    out["singleChannelComponent"] = grab("singleChannelComponent", 0)
    out["alphaUsage"] = grab("alphaUsage", 1)
    platforms = {}
    for block in re.finditer(r"(?ms)^  - serializedVersion: \d+\n    buildTarget: (\S+)\n(.*?)(?=^  - serializedVersion|^  \w|\Z)", text):
        name, body = block.group(1), block.group(2)
        def g(key, default=0):
            mm = re.search(r"(?m)^\s*%s: (-?\d+)\s*$" % re.escape(key), body)
            return int(mm.group(1)) if mm else default
        platforms[name] = {
            "maxTextureSize": g("maxTextureSize", 2048), "textureFormat": g("textureFormat", -1),
            "textureCompression": g("textureCompression", 1), "compressionQuality": g("compressionQuality", 50),
            "crunchedCompression": g("crunchedCompression", 0), "overridden": g("overridden", 0),
            "allowsAlphaSplitting": g("allowsAlphaSplitting", 0), "resizeAlgorithm": g("resizeAlgorithm", 0),
            "androidETC2FallbackOverride": g("androidETC2FallbackOverride", 0),
        }
    out["platforms"] = platforms
    out["packingTag"] = bool(re.search(r"(?m)^\s*spritePackingTag: \S+", text))
    return out


def effective_android(meta, has_alpha):
    """Return (format_name, max_size, crunched, quality, source_of_policy)."""
    p = meta["platforms"]
    android = p.get("Android")
    default = p.get("DefaultTexturePlatform")
    if android and android["overridden"]:
        fmt = FORMAT_NAMES.get(android["textureFormat"], str(android["textureFormat"]))
        src = "Android override"
        settings = android
    elif default:
        fmt = FORMAT_NAMES.get(default["textureFormat"], str(default["textureFormat"]))
        src = "Default platform"
        settings = default
    else:
        fmt = FORMAT_NAMES.get(meta["textureFormat_top"], "Automatic")
        src = "Top-level"
        settings = {"maxTextureSize": meta["maxTextureSize_top"], "textureCompression": meta["textureCompression_top"],
                    "crunchedCompression": meta["crunchedCompression_top"], "compressionQuality": meta["compressionQuality_top"]}
    comp = settings.get("textureCompression", 1)
    crunched = bool(settings.get("crunchedCompression", 0))
    if fmt == "Automatic":
        if comp == 0:
            fmt = "RGBA32" if has_alpha else "RGB24"
            fmt_note = "Automatic/Uncompressed"
        else:
            # Unity default Android compression for Automatic is ASTC in 2022.2+/6000 when the
            # project leaves texture compression at its default; the real block size is read
            # back from the packaged bytes (see inferred_format).
            fmt = {1: "ASTC_6x6", 2: "ASTC_4x4", 3: "ASTC_8x8"}.get(comp, "ASTC_6x6")
            fmt_note = "Automatic/" + COMPRESSION_NAMES.get(comp, str(comp))
            if crunched:
                fmt_note += "+crunch"
    else:
        fmt_note = fmt
    return fmt, fmt_note, settings.get("maxTextureSize", 2048), crunched, settings.get("compressionQuality", 50), src


def imported_dims(w, h, max_size, npot_scale):
    if w == 0 or h == 0:
        return 0, 0
    if npot_scale and npot_scale != 0:
        def pot(v, mode):
            lo = 1 << max(0, (v - 1).bit_length() - 1)
            hi = 1 << (v - 1).bit_length()
            if mode == 1:  # ToNearest
                return hi if (hi - v) <= (v - lo) else lo
            if mode == 2:  # ToLarger
                return hi
            return lo  # ToSmaller
        w, h = pot(w, npot_scale), pot(h, npot_scale)
    longest = max(w, h)
    if longest > max_size:
        f = max_size / longest
        w, h = max(1, round(w * f)), max(1, round(h * f))
    return w, h


def estimate_bytes(fmt, w, h, mips):
    if w == 0 or h == 0:
        return 0
    total = 0
    lw, lh = w, h
    while True:
        if fmt in RAW_BPP:
            total += lw * lh * RAW_BPP[fmt]
        elif fmt in BLOCK:
            bw, bh, bb = BLOCK[fmt]
            total += math.ceil(lw / bw) * math.ceil(lh / bh) * bb
        else:
            return -1
        if not mips or (lw == 1 and lh == 1):
            break
        lw, lh = max(1, lw // 2), max(1, lh // 2)
    return total


def infer_format(apk_bytes, w, h, mips):
    """Classify the packaged bytes-per-pixel so the real Android format is known."""
    if not apk_bytes or w == 0 or h == 0:
        return "", 0.0
    px = w * h * (4 / 3 if mips else 1)
    bpp = apk_bytes / px
    candidates = [("RGBA32", 4.0), ("RGB24", 3.0), ("RGBA16/ARGB16", 2.0), ("8bpp block (ASTC4x4/ETC2_RGBA8/DXT5/Alpha8)", 1.0),
                  ("ASTC_5x5", 16 / 25), ("ASTC_6x6", 16 / 36), ("4bpp block (ETC2_RGB4/DXT1/ETC_RGB4)", 0.5),
                  ("ASTC_8x8", 0.25), ("ASTC_10x10", 0.16), ("ASTC_12x12", 0.111)]
    best = min(candidates, key=lambda c: abs(c[1] - bpp))
    if abs(best[1] - bpp) / best[1] > 0.12:
        return f"unclassified ({bpp:.3f} B/px)", bpp
    return best[0], bpp


def load_listing(path: Path):
    entries = {}
    for line in path.read_text(encoding="utf-8", errors="replace").splitlines():
        m = re.match(r"\s*(\d+)\s+(\S+)\s+(\d+)\s+(-?\d+)%\s+\S+\s+\S+\s+([0-9a-f]{8})\s+(.*)$", line)
        if m:
            entries[m.group(6).strip()] = {"raw": int(m.group(1)), "compressed": int(m.group(3)), "method": m.group(2)}
    return entries


def walk_project(root: Path):
    """Map guid -> record for every asset with a .meta (textures get full import policy)."""
    assets_root = root / "Assets"
    records = {}
    for meta in assets_root.rglob("*.meta"):
        asset = meta.with_suffix("")
        try:
            text = meta.read_text(encoding="utf-8", errors="replace")
        except OSError:
            continue
        m = re.search(r"(?m)^guid: ([0-9a-f]{32})$", text)
        if not m:
            continue
        rel = asset.relative_to(root).as_posix()
        rec = {"guid": m.group(1), "path": rel, "ext": asset.suffix.lower(), "is_dir": asset.is_dir(),
               "source_bytes": asset.stat().st_size if asset.is_file() else 0,
               "in_resources": "/Resources/" in rel, "editor_only": "/Editor/" in rel}
        if rec["ext"] in TEXTURE_EXT and asset.is_file():
            info = parse_meta(text)
            if info["is_texture_importer"]:
                w, h, alpha, note = read_image_header(asset)
                fmt, fmt_note, max_size, crunched, quality, policy_src = effective_android(info, alpha)
                iw, ih = imported_dims(w, h, max_size, info["npotScale"])
                mips = bool(info["enableMipMap"])
                rec.update({
                    "texture": True, "width": w, "height": h, "has_alpha": alpha, "header": note,
                    "imported_w": iw, "imported_h": ih, "mips": mips, "textureType": info["textureType"],
                    "spriteMode": info["spriteMode"], "isReadable": info["isReadable"], "npotScale": info["npotScale"],
                    "android_format": fmt, "android_policy": fmt_note, "android_max": max_size, "android_crunched": crunched,
                    "android_quality": quality, "policy_source": policy_src,
                    "android_overridden": bool(info["platforms"].get("Android", {}).get("overridden", 0)),
                    "default_format": FORMAT_NAMES.get(info["platforms"].get("DefaultTexturePlatform", {}).get("textureFormat", -1), "?"),
                    "default_compression": COMPRESSION_NAMES.get(info["platforms"].get("DefaultTexturePlatform", {}).get("textureCompression", 1), "?"),
                    "estimated_bytes": estimate_bytes(fmt, iw, ih, mips),
                    "rgba32_bytes": estimate_bytes("RGBA32", iw, ih, mips),
                    "astc4x4_bytes": estimate_bytes("ASTC_4x4", iw, ih, mips),
                    "astc6x6_bytes": estimate_bytes("ASTC_6x6", iw, ih, mips),
                    "etc2_bytes": estimate_bytes("ETC2_RGBA8" if alpha else "ETC2_RGB4", iw, ih, mips),
                    "packingTag": info["packingTag"],
                })
        records[rec["guid"]] = rec
    return records


def main(argv):
    if "--out" not in argv:
        print(__doc__)
        return 2
    out_dir = Path(argv[argv.index("--out") + 1])
    positional = [a for i, a in enumerate(argv[1:], 1) if a != "--out" and argv[i - 1] != "--out"]
    listing_path, roots = Path(positional[0]), [Path(p) for p in positional[1:]]
    out_dir.mkdir(parents=True, exist_ok=True)
    listing = load_listing(listing_path)
    data_files = {k.rsplit("/", 1)[-1]: v for k, v in listing.items() if k.startswith("assets/bin/Data/")}
    projects = {}
    for root in roots:
        projects[root.name if root.name != "Game" else root.parent.name] = walk_project(root)

    primary_name = list(projects)[0]
    primary = projects[primary_name]
    rows = []
    unmapped = []
    for name, entry in data_files.items():
        if not re.fullmatch(r"[0-9a-f]{32}", name):
            continue
        rec = None
        for pname, recs in projects.items():
            if name in recs:
                rec = dict(recs[name]); rec["mapped_from"] = pname
                break
        if rec is None:
            unmapped.append({"guid": name, **entry})
            continue
        rec["apk_raw"] = entry["raw"]; rec["apk_compressed"] = entry["compressed"]
        if rec.get("texture"):
            inferred, bpp = infer_format(entry["raw"], rec["imported_w"], rec["imported_h"], rec["mips"])
            rec["inferred_format"] = inferred; rec["apk_bytes_per_pixel"] = round(bpp, 3)
            est = rec["estimated_bytes"]
            rec["estimate_delta"] = entry["raw"] - est if est > 0 else None
        rows.append(rec)

    # Project-only textures (not in APK) for dead-weight / projected inclusion analysis.
    apk_guids = {r["guid"] for r in rows}
    not_packaged = []
    for pname, recs in projects.items():
        for g, rec in recs.items():
            if rec.get("texture") and g not in apk_guids:
                r = dict(rec); r["project"] = pname; not_packaged.append(r)

    summary = {
        "listing": str(listing_path), "apk_entries": len(listing),
        "apk_raw_total": sum(v["raw"] for v in listing.values()),
        "apk_compressed_total": sum(v["compressed"] for v in listing.values()),
        "data_files": len(data_files), "mapped": len(rows), "unmapped": len(unmapped),
        "unmapped_raw": sum(u["raw"] for u in unmapped), "unmapped_compressed": sum(u["compressed"] for u in unmapped),
        "projects": {p: {"assets": len(r), "textures": sum(1 for x in r.values() if x.get("texture"))} for p, r in projects.items()},
    }
    (out_dir / "Apk313Mapped.json").write_text(json.dumps({"summary": summary, "rows": rows, "unmapped": unmapped}, indent=1), encoding="utf-8")
    (out_dir / "NotPackagedTextures.json").write_text(json.dumps(not_packaged, indent=1), encoding="utf-8")
    fields = ["path", "guid", "mapped_from", "apk_raw", "apk_compressed", "width", "height", "imported_w", "imported_h", "has_alpha", "mips",
              "android_policy", "android_format", "inferred_format", "apk_bytes_per_pixel", "estimated_bytes", "estimate_delta",
              "android_max", "android_crunched", "android_quality", "policy_source", "android_overridden", "default_format",
              "default_compression", "textureType", "spriteMode", "isReadable", "in_resources", "source_bytes",
              "rgba32_bytes", "astc4x4_bytes", "astc6x6_bytes", "etc2_bytes", "packingTag"]
    with open(out_dir / "Apk313Textures.csv", "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=fields, extrasaction="ignore")
        w.writeheader()
        for r in sorted((r for r in rows if r.get("texture")), key=lambda r: -r["apk_raw"]):
            w.writerow(r)
    print(json.dumps(summary, indent=1))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
