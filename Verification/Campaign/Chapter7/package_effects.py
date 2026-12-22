"""Publish Chapter 7's validated native GameplayScreen captures as lossless WebP."""
import argparse
import hashlib
import io
import json
import math
from pathlib import Path
from tempfile import TemporaryDirectory

from PIL import Image


HERE = Path(__file__).resolve().parent
NATIVE = HERE.parents[2] / ".verification-cache/Chapter7/Effects"
EVENTS = {
    "Guardian-Crown": 301,
    "Guardian-Release": 301,
    "Case-LastKey": 305,
    "Key-Flight": 305,
    "Case-Shatter": 305,
}
SIZE = (720, 1600)
LATE_FRAMES = {
    "Guardian-Crown-Scattered": 301,
    "Guardian-Release-Scattered": 301,
    "Case-Shatter-Scattered": 305,
}


def convert_frame(source, output):
    png = source.read_bytes()
    with Image.open(io.BytesIO(png)) as image:
        if image.format != "PNG" or image.size != SIZE or image.mode not in ("RGB", "RGBA"):
            raise ValueError(f"{source} must be a full-size native RGB or RGBA PNG")
        image.load()
        image.save(output, "WEBP", lossless=True, quality=80, method=4, exact=True)
        with Image.open(output) as decoded:
            if (decoded.format != "WEBP" or decoded.size != SIZE or
                    decoded.convert("RGBA").tobytes() != image.convert("RGBA").tobytes()):
                raise ValueError(f"{output.name} failed the lossless pixel comparison")
    return hashlib.sha256(png).hexdigest(), hashlib.sha256(output.read_bytes()).hexdigest()


def package(native, destination):
    report = json.loads((native / "ChapterSevenEffects.json").read_bytes())
    if (report["status"], report["renderer"], report["width"], report["height"]) != ("PASS", "GameplayScreen", *SIZE):
        raise ValueError("The native GameplayScreen capture has not passed at 720 × 1600")
    names = [(event, suffix) for suffix in ("", "-ReducedMotion") for event in EVENTS]
    names.extend((event, "") for event in LATE_FRAMES)
    expected_levels = EVENTS | LATE_FRAMES
    frames = report["frames"]
    by_name = {frame["file"]: frame for frame in frames}
    if len(frames) != len(names) or set(by_name) != {event + suffix + ".png" for event, suffix in names}:
        raise ValueError("Expected five events in both motion settings and three later standard-motion frames")

    destination.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=destination) as folder:
        stage = Path(folder)
        packaged = []
        for event, suffix in names:
            name = event + suffix + ".png"
            frame = by_name[name]
            if frame["level"] != expected_levels[event] or not frame["phase"] or frame["visibleDraws"] < 1:
                raise ValueError(f"{name} has unexpected capture metadata")
            for key in ("eventTime", "phaseTime"):
                # The contact can precede the current phase when the camera samples a later refill.
                if not math.isfinite(frame[key]) or key == "phaseTime" and frame[key] < 0:
                    raise ValueError(f"{name} has an invalid {key}")
            fragments = frame["fragments"]
            if event in ("Guardian-Crown", "Guardian-Release", "Case-Shatter"):
                if fragments < 1 or (suffix and fragments >= by_name[event + ".png"]["fragments"]):
                    raise ValueError(f"{name} has an unexpected debris count")
            elif fragments < (1 if event in LATE_FRAMES else 0):
                raise ValueError(f"{name} has an invalid debris count")

            output = stage / Path(name).with_suffix(".webp")
            png_hash, webp_hash = convert_frame(native / name, output)
            packaged.append({**frame, "file": output.name, "pngSha256": png_hash, "webpSha256": webp_hash})

        contents = {**report, "frames": packaged}
        (stage / "Capture.json").write_text(json.dumps(contents, indent=2) + "\n", encoding="utf-8", newline="\r\n")
        # Publish only after every source and encoded frame has passed. Install the receipt last.
        for name in [row["file"] for row in packaged] + ["Capture.json"]:
            target = destination / name
            staged = stage / name
            if not target.is_file() or target.read_bytes() != staged.read_bytes():
                staged.replace(target)
    print(f"Verified and packaged {len(packaged)} pixel-identical frames in {destination}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--native", type=Path, default=NATIVE, help="Native Effects stage output directory")
    parser.add_argument("--output", type=Path, default=HERE / "Effects", help="Published Capture.json and frame directory")
    args = parser.parse_args()
    package(args.native, args.output)
