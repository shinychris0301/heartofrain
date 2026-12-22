"""Package the two transcribed inputs. The unmodified campaign route is separate."""
import csv
import json
from pathlib import Path
import shutil
import subprocess
import tempfile

import imageio_ffmpeg

from package_sheet import digest, HERE, ROOT, LIVE


SOURCE = LIVE.parent / "Contrast"
EDITOR = ROOT / "Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTenSheet455Contrast.cs"


def package():
    log = [line for line in (SOURCE / "Unity.log").read_text(encoding="utf-8-sig").splitlines()
           if line.startswith("TRANSCRIBED455_")]
    assert len(log) == 3 and log[-1] == "TRANSCRIBED455_OK"
    data = {"editor": "Unity 2022.3.62f3", "level": 455, "seed": 455037,
            "source": "Reconstructed visible chambers. Golden Heart targeting and refills.",
            "editorScriptSHA256": digest(EDITOR.read_bytes()), "editorLog": log,
            "fps": 24, "width": 720, "height": 1600, "clips": {}, "stills": {}}
    with (SOURCE / "TranscribedFrames.csv").open(encoding="utf-8-sig", newline="") as src:
        frames = list(csv.DictReader(src))
    with (SOURCE / "TranscribedEvents.csv").open(encoding="utf-8-sig", newline="") as src:
        events = list(csv.DictReader(src))
    with tempfile.TemporaryDirectory(dir=SOURCE) as tmp:
        for move in (10, 7):
            clip = [f for f in frames if int(f["move"]) == move]
            contacts = [e for e in events if int(e["move"]) == move]
            strikes = [float(e["seconds"]) for e in contacts if e["event"] == "pin"]
            assert len(strikes) >= (2 if move == 10 else 1)
            assert ("first=8" if move == 10 else "first=0") in next(s for s in log if f"_SWAP {move} " in s)
            path = SOURCE / f"Move{move}"
            dest = Path(tmp) / f"Move{move}.mp4"
            assert all((path / f"{i:03}.png").exists() for i in range(len(clip)))
            subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-nostdin", "-loglevel", "error",
                            "-threads", "1", "-framerate", "24", "-i", str(path / "%03d.png"),
                            "-frames:v", str(len(clip)), "-c:v", "libx264", "-threads", "2",
                            "-pix_fmt", "yuv420p", "-crf", "16", "-movflags", "+faststart",
                            str(dest)], check=True)
            assert imageio_ffmpeg.count_frames_and_secs(str(dest))[0] == len(clip)
            data["clips"][dest.name] = {"frames": len(clip), "sha256": digest(dest.read_bytes())}
            dest.replace(HERE / dest.name)
            second = strikes[1]+0.12 if move == 10 else strikes[0]+0.19
            for pick, label in [(0, "Before"), (strikes[0]+0.08, "Hit"), (second, "Wave"),
                                (float(clip[-1]["seconds"]), "After")]:
                sample = min(clip, key=lambda x: abs(float(x["seconds"])-pick))
                dest = HERE / f"Move{move}-{label}.png"
                shutil.copyfile(path / f"{int(sample['frame']):03}.png", dest)
                data["stills"][dest.name] = dict(sample, sha256=digest(dest.read_bytes()))
    for name in ("TranscribedEvents.csv", "TranscribedFrames.csv"):
        shutil.copyfile(SOURCE / name, HERE / name)
    (HERE / "Transcribed.json").write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    print(log)


if __name__ == "__main__":
    package()
