"""Publish two short level 455 Unity Editor samples and their draw-order traces."""
import csv
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import tempfile
import zipfile

import imageio_ffmpeg


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[6]
SOURCE = ROOT / ".verification-cache/PlayerReview451_500/Obstacles/Sheet/Track"
EDITOR = ROOT / "Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTenTrack455Review.cs"


def digest(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()


def read(name, trial):
    with (SOURCE / name).open(encoding="utf-8-sig", newline="") as src:
        return [r for r in csv.DictReader(src) if int(r["trial"]) == trial]


def package():
    logs = [line for line in (SOURCE / "Unity.log").read_text(encoding="utf-8-sig").splitlines()
            if line.startswith("TRACK455_")]
    assert len(logs) == 3 and logs[-1] == "TRACK455_OK"
    data = {"editor": "Unity 2022.3.62f3", "level": 455, "sampleHz": 120, "videoFps": 24,
            "editorScriptSHA256": digest(EDITOR), "editorLog": logs,
            "assemblySHA256": digest(ROOT / "Unity/Library/ScriptAssemblies/Assembly-CSharp.dll"),
            "width": 720, "height": 1600, "clips": {}, "stills": {}}
    baseline = json.loads((HERE.parent / "BeforeTracks.json").read_bytes())
    baseline_build = data["assemblySHA256"] == baseline["assemblySha256"]
    dest_dir = HERE / ("Before" if baseline_build else "After")
    dest_dir.mkdir(exist_ok=True)
    for trial, family, key in [(78, "emerald", "emeraldSleeveChip419"), (33, "camera", "cameraBindingHalo")]:
        samples = read("Samples.csv", trial)
        clock = read("Clock.csv", trial)
        draws = read("Draws.csv", trial)
        old = next(c for c in baseline["contacts"] if c["source"] == f"trial{trial}" and c["family"] == family)
        at = float(next(c for c in clock if c["event"] == family)["seconds"])
        if data["assemblySHA256"] == baseline["assemblySha256"]:
            assert abs(at - old["at"]) < 0.0001
        first = next(int(d["frame"]) for d in draws if d["key"] == key)
        # Editor's ScreenCapture queues end-of-frame pixels. Here the next poll
        # records that draw buffer. The roller glints and chip onset verify phase.
        assert 0 < first < len(samples)
        assert f"frames={len(samples)} " in next(s for s in logs if f"_TRIAL {trial} " in s)
        path = SOURCE / f"Trial{trial}"
        dest = dest_dir / f"Trial{trial}.png"
        shutil.copyfile(path / f"{first - 1:03}.png", dest)
        data["stills"][dest.name] = {"request": first - 1, "drawSample": samples[first],
            "key": key, "drawsAtOnset": sum(d["key"] == key and int(d["frame"]) == first for d in draws),
            "sha256": digest(dest)}
        if not baseline_build:
            spec = json.loads((HERE / "Before/Capture.json").read_bytes())["stills"][dest.name]
            request = spec["request"]
            dest = dest_dir / f"Trial{trial}-SameTime.png"
            shutil.copyfile(path / f"{request:03}.png", dest)
            data["stills"][dest.name] = {"request": request, "drawSample": samples[request + 1],
                "key": key, "drawsAtSample": sum(d["key"] == key and int(d["frame"]) == request+1 for d in draws),
                "sha256": digest(dest)}
        with tempfile.TemporaryDirectory(dir=SOURCE) as tmp:
            dest = Path(tmp) / f"Trial{trial}.mp4"
            assert all((path / f"{i:03}.png").exists() for i in range(len(samples)))
            subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-nostdin", "-loglevel", "error",
                            "-threads", "1", "-framerate", "24", "-i", str(path / "%03d.png"),
                            "-frames:v", str(len(samples)), "-c:v", "libx264", "-threads", "1",
                            "-pix_fmt", "yuv420p", "-crf", "16", "-movflags", "+faststart",
                            str(dest)], check=True)
            assert imageio_ffmpeg.count_frames_and_secs(str(dest))[0] == len(samples)
            data["clips"][dest.name] = {"frames": len(samples), "sha256": digest(dest)}
            dest.replace(dest_dir / dest.name)
    for name in ("Clock.csv", "Samples.csv", "Model.csv"):
        shutil.copyfile(SOURCE / name, dest_dir / name)
    with zipfile.ZipFile(dest_dir / "Draws.zip", "w", compression=zipfile.ZIP_DEFLATED) as z:
        z.write(SOURCE / "Draws.csv", arcname="Draws.csv")
    (dest_dir / "Capture.json").write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    print(logs)


if __name__ == "__main__":
    package()
