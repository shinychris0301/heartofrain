"""Prepare crisp, alpha-safe loading logos from the retained full-resolution masters.

Run from the repository root with Pillow installed. The source PNGs live outside
Unity's Assets folder so only the prepared textures enter an Android build.
"""

from pathlib import Path
from PIL import Image, ImageChops, ImageFilter


ROOT = Path(__file__).resolve().parents[3]
MASTER = ROOT / "Verification/Source/GoldenHeart"
OUTPUT = ROOT / "Unity/Assets/HeartOfTheRain/App/Launch/Art"
SIZE = (1280, 640)


def prepare(name: str) -> None:
    source = Image.open(MASTER / (name.replace(".png", "_Master.png"))).convert("RGBA")
    # Reduce once with a high-quality filter. Runtime bilinear sampling then has
    # far less minification work to do on narrow screens.
    reduced = source.resize(SIZE, Image.Resampling.LANCZOS)
    rgb = reduced.convert("RGB").filter(ImageFilter.UnsharpMask(radius=1.05, percent=115, threshold=2))
    alpha = reduced.getchannel("A").filter(ImageFilter.UnsharpMask(radius=0.8, percent=125, threshold=1))
    # Preserve antialiasing immediately around solid painted forms while
    # removing the broad translucent halo left by the generated master.
    core = alpha.point(lambda value: 255 if value >= 175 else 0)
    edge_zone = core.filter(ImageFilter.MaxFilter(9))
    alpha = ImageChops.multiply(alpha, edge_zone)
    alpha = alpha.point(lambda value: 0 if value < 48 else 255 if value > 210 else round((value - 48) * 255 / 162))
    rgb.putalpha(alpha)
    destination = OUTPUT / name
    rgb.save(destination, optimize=True)
    print(destination, rgb.size, destination.stat().st_size)


if __name__ == "__main__":
    prepare("GoldenHeart_Logo_RU.png")
    prepare("GoldenHeart_Logo.png")
