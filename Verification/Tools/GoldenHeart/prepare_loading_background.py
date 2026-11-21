"""Prepare the new portrait loading art without cropping its three characters.

Create an outpaint input with transparent top/bottom bands, fill those bands
with image generation, then composite the exact supplied center back in.
"""

import argparse
from pathlib import Path
from PIL import Image, ImageChops


ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / "Verification/Source/GoldenHeart/Loading_New_Source.jpg"
OUTPAINT = ROOT / "Verification/Source/GoldenHeart/Loading_Outpaint_Base.png"
TARGET = ROOT / "Unity/Assets/HeartOfTheRain/App/Launch/Art/GoldenHeart_Loading.png"
SIZE = (942, 1670)
TOP = 190


def center() -> Image.Image:
    source = Image.open(SOURCE).convert("RGB")
    height = round(source.height * SIZE[0] / source.width)
    if TOP + height > SIZE[1]:
        raise ValueError("Supplied center image exceeds the loading canvas")
    return source.resize((SIZE[0], height), Image.Resampling.LANCZOS)


def make_input(path: Path) -> None:
    canvas = Image.new("RGBA", SIZE)
    canvas.paste(center(), (0, TOP))
    path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(path, optimize=True)
    print("outpaint input:", path, canvas.size)


def finish(path: Path) -> None:
    generated = Image.open(path).convert("RGB")
    if generated.size != SIZE:
        generated = generated.resize(SIZE, Image.Resampling.LANCZOS)
    OUTPAINT.parent.mkdir(parents=True, exist_ok=True)
    generated.save(OUTPAINT, optimize=True)
    original = center()
    mask = Image.new("L", original.size, 255)
    # Only the outermost 18 pixels blend with the newly extended scenery.
    # Faces, costumes, and almost all of the supplied art remain exact.
    for y in range(18):
        value = round(255 * y / 18)
        mask.paste(value, (0, y, original.width, y + 1))
        mask.paste(value, (0, original.height - y - 1, original.width, original.height - y))
    foreground = Image.new("RGB", SIZE)
    foreground.paste(original, (0, TOP))
    full_mask = Image.new("L", SIZE)
    full_mask.paste(mask, (0, TOP))
    finished = Image.composite(foreground, generated, full_mask)
    preserved = finished.crop((0, TOP + 18, SIZE[0], TOP + original.height - 18))
    reference = original.crop((0, 18, SIZE[0], original.height - 18))
    if ImageChops.difference(preserved, reference).getbbox() is not None:
        raise AssertionError("Supplied characters/center artwork changed during the outpaint")
    finished.save(TARGET, optimize=True)
    print("Unity artwork:", TARGET, finished.size, TARGET.stat().st_size)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("action", choices=("input", "finish"))
    parser.add_argument("path", type=Path)
    args = parser.parse_args()
    if args.action == "input":
        make_input(args.path)
    else:
        finish(args.path)
