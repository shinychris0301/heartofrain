"""Validate and publish Chapter 8 GameplayScreen impact captures."""
import argparse
import hashlib
import io
import json
from pathlib import Path
import re
from zipfile import ZipFile

from PIL import Image, ImageChops


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORK = ROOT / ".verification-cache/StormBellStudy"
LEVELS = ROOT / "Unity/Assets/HeartOfTheRain/M47/Data/Levels"
CHAPTER = HERE.parent / "Chapter8"
EVENTS = ("Bell-Closed", "Bell-Opened", "Bell-Clapper", "Bell-Lip", "Bell-Casting",
          "Bell-Shatter", "Bell-Flight", "Bell-Discharge", "Bell-Full-Cross", "Bell-Collection", "Linen-Release", "Pumpkin-Release")
STANDARD_MOTION_EVENTS = ("Bell-Doors-Scattered", "Bell-Frame-Scattered", "Linen-Scattered")


def capture_report(path):
    report = json.loads(path.read_bytes())
    if (report["status"], report["renderer"], report["width"], report["height"]) != ("PASS", "GameplayScreen", 720, 1600):
        raise ValueError("Expected a complete portrait GameplayScreen capture")
    return report


def publish():
    native = WORK / "Effects"
    report = capture_report(native / "ChapterEightEffects.json")
    level352 = (LEVELS / "C08_L352.json").read_bytes()
    opening_pumpkins = sum(p["family"] == "pumpkin" and p["hp"] == 2 for p in json.loads(level352)["obstacles"])
    if (report.get("level352Sha256") != hashlib.sha256(level352).hexdigest() or
            report.get("level352Pumpkins") != opening_pumpkins or opening_pumpkins != 44):
        raise ValueError("The live Pumpkin captures must match the current 44-Pumpkin level 352 definition")
    frames = {row["file"]: row for row in report["frames"]}
    names = {event + motion + ".png" for event in EVENTS for motion in ("", "-ReducedMotion")}
    names.update(event + ".png" for event in STANDARD_MOTION_EVENTS)
    if len(report["frames"]) != len(names) or frames.keys() != names:
        raise ValueError("Expected the two motion settings and the three standard-motion scatter frames")
    for event in ("Bell-Opened", "Bell-Shatter", "Linen-Release", "Pumpkin-Release"):
        if not 0 < frames[event + "-ReducedMotion.png"]["fragments"] < frames[event + ".png"]["fragments"]:
            raise ValueError(f"{event} must show fewer moving fragments in reduced motion")
    for name, row in frames.items():
        expected_level = 261 if name.startswith("Linen-") else 352 if name.startswith("Pumpkin-") else 351
        if row["level"] != expected_level or row["visibleDraws"] < 1:
            raise ValueError(f"Unexpected board for {name}")
    report["fixtures"] = {"351": "Original 8 by 6 two-cabinet test board in a private catalog", "261": "Campaign Linen Sprout level", "352": "Campaign Pumpkin level"}
    publish_images(report, native, HERE / "Effects")


def publish_vaults():
    native = WORK / "VaultEffects"
    report = capture_report(native / "ChapterEightVaultEffects.json")
    log_data = (native / "Unity.log").read_bytes()
    log = log_data.decode("utf-8", errors="replace")
    report["unity"] = "2022.3.62f3"
    if "CHAPTER8_VAULT_EFFECT_CAPTURE_OK" not in log or f'Initialize engine version: {report["unity"]}' not in log:
        raise ValueError("Expected successful native vault capture log")
    report["logSha256"] = hashlib.sha256(log_data).hexdigest()
    halo = dict(re.findall(r"^CHAPTER8_VAULT_RIM_VISIBLE (\S+) litPixels=(\d+)", log, re.M))
    route_results = json.loads((CHAPTER / "RouteResults.json").read_bytes())["rows"]
    expected = {}
    report["levels"] = []
    with ZipFile(CHAPTER / "WinningReplays.zip") as archive:
        for number in (370, 395):
            source = (LEVELS / f"C08_L{number}.json").read_bytes()
            level = json.loads(source)
            route_name = f"Level{number}.json"
            route_data = (WORK / "VaultRoutes" / route_name).read_bytes()
            route = json.loads(route_data)
            digest = hashlib.sha256(source).hexdigest()
            if archive.read(route_name) != route_data or not any(
                row["level"] == number and row["seed"] == route["seed"] == level["tileSeed"]
                and row["definitionSHA256"] == digest and row["openingFingerprint"] == route["actions"][0]["before"]
                and row["status"] == "Won" for row in route_results
            ):
                raise ValueError(f"Vault recorder route is stale for level {number}")
            report["levels"].append({"level": number, "definitionSHA256": digest,
                                     "routeSha256": hashlib.sha256(route_data).hexdigest()})
            for vault in [level["referenceVault"], *level.get("additionalReferenceVaults", [])]:
                base = f'Vault{number}-{vault["x"]}-{vault["y"]}'
                for event in ("BeforeQuota", "Quota", "Release"):
                    for mode in ("", "-ReducedMotion"):
                        expected[f"{base}-{event}{mode}.png"] = number, event, mode
    names = [row["file"] for row in report["frames"]]
    if len(names) != len(expected) or set(names) != expected.keys():
        raise ValueError("Missing or stale native vault frames")
    for row in report["frames"]:
        name = row["file"]
        number, event, mode = expected[name]
        if row["level"] != number or row["visibleDraws"] < 1:
            raise ValueError(f"Unexpected board for {name}")
        if event == "Quota":
            row["litPixelsOutsideDial"] = int(halo[Path(name).stem])
            if row["litPixelsOutsideDial"] < 15:
                raise ValueError(f"Dim vault dial in {name}")
        if event == "Release" and row["fragments"] < (4 if mode else 9):
            raise ValueError(f"Missing vault debris in {name}")
    publish_images(report, native, CHAPTER / "Effects")


def publish_images(report, native, destination):
    encoded = {}
    for row in report["frames"]:
        name = row["file"]
        source = (native / name).read_bytes()
        with Image.open(io.BytesIO(source)) as raster:
            if raster.format != "PNG" or raster.size != (720, 1600):
                raise ValueError(f"Unexpected native frame {name}")
            full = raster.convert("RGB")
            output = io.BytesIO()
            full.save(output, "WEBP", lossless=True, quality=80, method=4)
            data = output.getvalue()
            with Image.open(io.BytesIO(data)) as decoded:
                if ImageChops.difference(full, decoded.convert("RGB")).getbbox():
                    raise ValueError(f"Decoded pixels differ in {name}")
        row["file"] = Path(name).with_suffix(".webp").name
        row["pngSha256"] = hashlib.sha256(source).hexdigest()
        row["webpSha256"] = hashlib.sha256(data).hexdigest()
        encoded[row["file"]] = data
    destination.mkdir(exist_ok=True)
    for name, data in encoded.items():
        (destination / name).write_bytes(data)
    (destination / "Capture.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(f"Verified and published {len(encoded)} native gameplay frames in {destination}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--vaults", action="store_true", help="Package the level 370 and 395 Color Vaults.")
    if parser.parse_args().vaults:
        publish_vaults()
    else:
        publish()
