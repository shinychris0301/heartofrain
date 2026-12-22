"""Publish the two fixed-speed Rain Key clips from GameplayScreen."""
from hashlib import sha256
import json
from pathlib import Path
import re
import subprocess
from tempfile import TemporaryDirectory
from zipfile import ZipFile

import imageio_ffmpeg
from PIL import Image


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
WORK = ROOT / ".verification-cache/Chapter9/RainKeys"


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def encode(level, move, log, archive, staging):
    key = f"RainKey{level}"
    folder = WORK / key
    capture = json.loads((folder / "Capture.json").read_bytes())
    raw = archive.read(f"Level{level}.json")
    route = json.loads(raw)
    expected = (level, move, route["seed"], route["actions"][move-1]["before"], key, 24, 32, False)
    fields = ("level", "move", "seed", "moveFingerprint", "effect", "fps", "frames", "reduced")
    if tuple(capture[name] for name in fields) != expected:
        raise ValueError(f"{key} does not match the campaign move")
    phase = capture["phase"]
    match = re.search(rf"CHAPTER9_RAIN_KEY {level} {phase} snow=([\d.]+) lift=([\d.]+) unlock=([\d.]+)", log)
    if not match:
        raise ValueError(f"Missing live timing for {key}")
    snow, lift, unlock = map(float, match.groups())
    lead = capture["contactClock"] - capture["firstClock"]
    after = capture["lastClock"] - capture["contactClock"]
    if lift < snow or abs(unlock-lift-.32) > .0002 or not .1 < lead < .4 or after < .65:
        raise ValueError(f"Incomplete or premature {key} sequence")
    hashes = sha256()
    distinct = set()
    for i in range(capture["frames"]):
        frame = folder / f"{i:03}.png"
        hashes.update(bytes.fromhex(digest(frame)))
        with Image.open(frame) as image:
            if image.size != (720, 1600) or image.format != "PNG":
                raise ValueError(f"Invalid frame {frame}")
            distinct.add(sha256(image.crop((25, 410, 695, 1230)).tobytes()).digest())
    if len(distinct) < 12:
        raise ValueError(f"Insufficient motion in {key}")
    movie = staging / f"{key}.mp4"
    ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    subprocess.run([ffmpeg, "-loglevel", "error", "-framerate", "24", "-i", str(folder / "%03d.png"),
                    "-frames:v", "32", "-c:v", "libx264", "-threads", "2", "-pix_fmt", "yuv420p",
                    "-crf", "17", "-movflags", "+faststart", str(movie)], check=True)
    total, _ = imageio_ffmpeg.count_frames_and_secs(str(movie))
    if total != 32:
        raise ValueError(f"{key} has {total} frames")
    level_file = ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C09_L{level}.json"
    capture.update(phaseSeconds=dict(snow=snow, lift=lift, unlock=unlock),
                   routeSha256=sha256(raw).hexdigest(), levelSha256=digest(level_file),
                   frameSequenceSha256=hashes.hexdigest(), videoSha256=digest(movie),
                   file=movie.name, distinctBoardFrames=len(distinct))
    return capture


if __name__ == "__main__":
    path = WORK / "Unity.log"
    log = path.read_text("utf8", errors="replace")
    if "CHAPTER9_RAIN_KEYS_OK" not in log or "Initialize engine version: 2022.3.62f3" not in log:
        raise ValueError("Missing complete Unity capture")
    with TemporaryDirectory(dir=WORK) as tmp, ZipFile(HERE.parent / "WinningReplays.zip") as archive:
        staging = Path(tmp)
        clips = [encode(n, m, log, archive, staging) for n, m in ((435, 2), (450, 13))]
        report = dict(renderer="GameplayScreen", unity="2022.3.62f3", width=720, height=1600,
                      logSha256=digest(path), clips=clips)
        (staging / "RainKeys.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf8")
        for file in staging.iterdir():
            file.replace(HERE / file.name)
        print([(c["file"], c["frames"], c["phaseSeconds"]) for c in clips])
