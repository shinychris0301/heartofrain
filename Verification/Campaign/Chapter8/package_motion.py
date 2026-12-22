"""Publish normal-speed clips from the native Chapter 8 GameplayScreen capture."""
import hashlib
import json
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import ZipFile

import imageio_ffmpeg
from PIL import Image


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORK = ROOT / ".verification-cache/Chapter8"
OUT = HERE / "Motion"
CLIPS = {
    "Bell": (351, "Storm Bell", "On the fifth hit, the brass rails and rivets fly away from the enamel housing. The charged bell travels to its target and strikes the row and column."),
    "Pumpkin": (352, "Pumpkin", "The cracked amber core splits with the two painted shell halves. The stem and leaf lift away together."),
    "Reservoir": (356, "Spring Reservoir", "The tank breaks at its fittings. Two sealed capsules leave separate points and settle over their two-cell footprints."),
    "Capsule": (356, "Fish Capsule", "The lid and shell separate as two River Fish leave the case. Each fish lands in its own cell."),
    "Reel": (364, "Blossom Reel", "Watch the flower sweep the lane. Loose petals travel above the tiles and settle around the edges of newly planted beds."),
    "Coil": (387, "Rain Coil", "A Volt forms at the nozzle, travels to its target and contracts into place as the regular tile gives way."),
}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def encode_review(staging):
    log = WORK / "Motion/Unity.log"
    native_log = log.read_text(encoding="utf-8", errors="replace")
    if "CHAPTER8_CAMPAIGN_MOTION_OK" not in native_log or "Initialize engine version: 2022.3.62f3" not in native_log:
        raise ValueError("A completed native campaign capture is required.")
    receipts = []
    gallery = ['''<!doctype html><html lang="en"><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Chapter 8 obstacle motion</title><style>
body{background:#f8f3e7;color:#332c21;font:16px/1.5 system-ui,sans-serif;max-width:760px;margin:auto;padding:0 1rem 2rem}h1,h2{font-family:Georgia,serif}a{color:#236255}
section{border-top:1px solid #c8bda8;margin:2rem 0}section p{max-width:60ch}
.pair{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:1rem}video{display:block;width:100%;height:auto;background:#24332f}figure{margin:0}figcaption{padding:0 0 .4rem}
@media(max-width:520px){.pair{grid-template-columns:1fr}}
</style><main><p><a href="../Gallery.html">Chapter 8 opening boards</a></p>
<h1>Chapter 8 obstacle motion</h1><p>These normal-speed clips show the same campaign move in both motion settings. Unity captured the live GameplayScreen at 720 × 1600 and 24 frames per second.</p>''']
    with ZipFile(HERE / "WinningReplays.zip") as archive:
        for key, (level, title, caption) in CLIPS.items():
            gallery.append(f'<section id="{key.lower()}"><h2>Level {level} · {title}</h2><p>{caption}</p><div class="pair">')
            raw_route = archive.read(f"Level{level}.json")
            route = json.loads(raw_route)
            for reduced in (False, True):
                name = key + ("-Reduced" if reduced else "")
                source = WORK / "Motion" / name
                receipt = json.loads((source / "Capture.json").read_bytes())
                move = route["actions"][receipt["move"] - 1]
                if (receipt["level"], receipt["effect"], receipt["seed"], receipt["moveFingerprint"], receipt["reduced"]) != (
                        level, key, route["seed"], move["before"], reduced):
                    raise ValueError(f"{name} does not match the published campaign input.")
                count, fps = receipt["frames"], receipt["fps"]
                span = receipt["lastClock"] - receipt["firstClock"]
                if (count < 24 or fps != 24 or abs(span - (count - 1) / fps) > .10 or
                        not receipt["firstClock"] - .08 <= receipt["contactClock"] <= receipt["lastClock"]):
                    raise ValueError(f"{name} does not cover contact at normal speed.")
                if reduced and receipts[-1]["move"] != receipt["move"]:
                    raise ValueError(f"Different moves captured across motion settings for {key}")
                # Check the board itself changes, independent of HUD timers or score counters.
                board_samples = set()
                frames_hash = hashlib.sha256()
                for i in range(count):
                    frame = source / f"{i:03}.png"
                    frames_hash.update(bytes.fromhex(digest(frame)))
                    with Image.open(frame) as image:
                        if image.format != "PNG" or image.size != (720, 1600):
                            raise ValueError(f"Invalid native geometry in {frame}")
                        board_samples.add(image.crop((25, 490, 695, 1150)).resize((150, 150)).tobytes())
                if len(board_samples) < count * .55:
                    raise ValueError(f"{name} has too few changing board frames.")
                movie = staging / (name + ".mp4")
                subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-hide_banner", "-loglevel", "error", "-y",
                                "-framerate", str(fps), "-i", str(source / "%03d.png"), "-frames:v", str(count),
                                "-c:v", "libx264", "-pix_fmt", "yuv420p", "-preset", "medium", "-crf", "17",
                                "-movflags", "+faststart", str(movie)], check=True)
                receipt.update(routeSha256=hashlib.sha256(raw_route).hexdigest(),
                               levelSha256=digest(ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C08_L{level}.json"),
                               pngSequenceSha256=frames_hash.hexdigest(), videoSha256=digest(movie), file=movie.name)
                receipts.append(receipt)
                label = "Reduced motion" if reduced else "Standard motion"
                gallery.append(f'<figure><figcaption>{label} · Move {receipt["move"]}</figcaption>'
                               f'<video aria-label="{title}, {label}" width="720" height="1600" preload="metadata" playsinline controls loop src="{movie.name}"></video></figure>')
            gallery.append("</div></section>")
    gallery.append('<p><a href="Capture.json">Capture timings, route inputs and checksums</a> · '
                   '<a href="../ObstacleStudy.md">Reference footage and obstacle rules</a></p>')
    (staging / "Gallery.html").write_text("\n".join(gallery) + '</main></html>\n', encoding="utf-8")
    (staging / "Capture.json").write_text(json.dumps({"renderer": "GameplayScreen", "unity": "2022.3.62f3",
        "width": 720, "height": 1600, "logSha256": digest(log), "clips": receipts}, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    with TemporaryDirectory(prefix="publish-motion-", dir=WORK) as directory:
        staging = Path(directory)
        encode_review(staging)
        OUT.mkdir(exist_ok=True)
        for path in [*sorted(staging.glob("*.mp4")), staging / "Capture.json", staging / "Gallery.html"]:
            path.replace(OUT / path.name)
    print(f"Published {2 * len(CLIPS)} campaign clips in {OUT}")
