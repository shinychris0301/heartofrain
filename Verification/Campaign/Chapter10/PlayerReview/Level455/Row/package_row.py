"""Publish the separate transcribed 455 rocket pair. Accept a suffix for later comparison runs."""
import csv
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

import imageio_ffmpeg


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[5]
SOURCE = ROOT / ".verification-cache/PlayerReview451_500/Obstacles/Sheet/Row"
EDITOR = ROOT / "Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTenSheet455Row.cs"


def digest(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()


def read(name):
    with (SOURCE / name).open(encoding="utf-8-sig", newline="") as src:
        return list(csv.DictReader(src))


def package(suffix):
    assert not suffix or suffix.isalnum()
    prefix = "Row5" + suffix
    logs = [line for line in (SOURCE / "Unity.log").read_text(encoding="utf-8-sig").splitlines()
            if line.startswith("ROW455_OK")]
    assert len(logs) == 1 and "left=40/40" in logs[0]
    data = {"editor": "Unity 2022.3.62f3", "level": 455, "seed": 455037,
            "source": "Reconstructed 19-move left chamber, two pins, tap x1 y5, refill stream 233",
            "editorScriptSHA256": digest(EDITOR), "editorLog": logs,
            "fps": 24, "width": 720, "height": 1600, "stills": {}}
    frames = read("Row5-Frames.csv")
    events = read("Row5-Events.csv")
    strikes = [float(e["seconds"]) for e in events if e["event"] == "pin"]
    unrolls = [float(e["seconds"]) for e in events if e["event"] == "unroll"]
    assert f"frames={len(frames)} " in logs[0]
    path = SOURCE / "Row5"
    with tempfile.TemporaryDirectory(dir=SOURCE) as tmp:
        dest = Path(tmp) / (prefix + ".mp4")
        assert all((path / f"{i:03}.png").exists() for i in range(len(frames)))
        subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-nostdin", "-loglevel", "error",
                        "-threads", "1", "-framerate", "24", "-i", str(path / "%03d.png"),
                        "-frames:v", str(len(frames)), "-c:v", "libx264", "-threads", "2",
                        "-pix_fmt", "yuv420p", "-crf", "16", "-movflags", "+faststart",
                        str(dest)], check=True)
        assert imageio_ffmpeg.count_frames_and_secs(str(dest))[0] == len(frames)
        data["clip"] = {"name": dest.name, "frames": len(frames), "sha256": digest(dest)}
        dest.replace(HERE / dest.name)
    samples = [(0,"Before"),(float(frames[-1]["seconds"]),"After")]
    if strikes:
        samples.append((strikes[0] + 0.06,"Hit"))
    if unrolls:
        samples.append((unrolls[0] + 0.10,"Release"))
    for pick, label in samples:
        sample = min(frames, key=lambda x: abs(float(x["seconds"])-pick))
        dest = HERE / f"{prefix}-{label}.png"
        shutil.copyfile(path / f"{int(sample['frame']):03}.png", dest)
        data["stills"][dest.name] = dict(sample, sha256=digest(dest))
    for label in ("Events", "Frames"):
        shutil.copyfile(SOURCE / f"Row5-{label}.csv", HERE / f"{prefix}-{label}.csv")
    (HERE / f"{prefix}.json").write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    print(logs)


if __name__ == "__main__":
    package(sys.argv[1] if len(sys.argv) > 1 else "")
