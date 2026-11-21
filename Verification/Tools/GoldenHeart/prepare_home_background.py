"""Extend Chapter 1 scenery vertically for Home without cropping its sides.

The source is shared with Journey and story. Only the generated Home variant
is assigned to HomePageAssets. Image generation fills transparent bands; this
script then restores every source pixel except narrow seam blends.
"""

import argparse
from pathlib import Path

from PIL import Image, ImageChops


ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / "Unity/Assets/HeartOfTheRain/App/Home/Art/Chapter01_GoldenHeart.png"
OUTPAINT = ROOT / "Verification/Source/GoldenHeart/HomeChapter01_Outpaint_Base.png"
TARGET = ROOT / "Unity/Assets/HeartOfTheRain/App/Home/Art/HomeChapter01_Portrait.png"
SIZE = (1122, 2493)  # 720:1600 phone aspect; taller than the original 1122x1402.
TOP = 325
SEAM = 80


def original() -> Image.Image:
    image = Image.open(SOURCE).convert("RGB")
    if image.size != (1122, 1402):
        raise ValueError(f"Unexpected source size: {image.size}")
    return image


def input_image(path: Path) -> None:
    canvas = Image.new("RGBA", SIZE)
    canvas.paste(original(), (0, TOP))
    path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(path, optimize=True)
    print(f"Edit input: {path} {canvas.size}")


def finish(path: Path) -> None:
    generated = Image.open(path).convert("RGB")
    if generated.size != SIZE:
        generated = generated.resize(SIZE, Image.Resampling.LANCZOS)
    OUTPAINT.parent.mkdir(parents=True, exist_ok=True)
    generated.save(OUTPAINT, optimize=True)
    source = original()
    center = Image.new("RGB", SIZE)
    center.paste(source, (0, TOP))
    alpha = Image.new("L", SIZE)
    for y in range(source.height):
        amount = 255
        if y < SEAM:
            amount = round(255 * y / SEAM)
        elif y >= source.height - SEAM:
            amount = round(255 * (source.height - y - 1) / SEAM)
        alpha.paste(amount, (0, TOP + y, SIZE[0], TOP + y + 1))
    result = Image.composite(center, generated, alpha)
    if ImageChops.difference(
        result.crop((0, TOP + SEAM, SIZE[0], TOP + source.height - SEAM)),
        source.crop((0, SEAM, SIZE[0], source.height - SEAM)),
    ).getbbox() is not None:
        raise AssertionError("Original Chapter 1 painting was modified")
    TARGET.parent.mkdir(parents=True, exist_ok=True)
    result.save(TARGET, optimize=True)
    print(f"Home artwork: {TARGET} {result.size} {TARGET.stat().st_size} bytes")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("action", choices=("input", "finish"))
    parser.add_argument("path", type=Path)
    args = parser.parse_args()
    if args.action == "input":
        input_image(args.path)
    else:
        finish(args.path)
