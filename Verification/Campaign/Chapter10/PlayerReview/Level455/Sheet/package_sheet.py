"""Refresh Golden Heart Level 455 sheet evidence from the local QA captures."""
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
ROOT = HERE.parents[5]
REVIEW = ROOT / ".verification-cache/PlayerReview451_500"
LIVE = REVIEW / "Obstacles/Sheet/Live"
DEVICE = REVIEW / "Device/L455/Result.json"
CAMPAIGN = HERE.parents[2]
EDITOR = ROOT / "Unity/Assets/HeartOfTheRain/Verification/Editor/ChapterTenSheet455Review.cs"


def digest(data):
    return hashlib.sha256(data).hexdigest()


def read_csv(name):
    with (LIVE / name).open(encoding="utf-8-sig", newline="") as src:
        return list(csv.DictReader(src))


def save(name, value):
    (HERE / name).write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")


def audit():
    probe = json.loads((HERE / "SheetProbe.json").read_bytes())
    raw = DEVICE.read_bytes()
    receipt = json.loads(raw)
    with zipfile.ZipFile(CAMPAIGN / "WinningReplays.zip") as archive:
        route = archive.read("Level455.json")
    assert digest(route) == receipt["routeSHA256"]
    assert json.loads(route)["seed"] == probe["seed"] == receipt["seed"] == 455037
    inputs = receipt["inputs"][:5]
    events = read_csv("Events.csv")
    frames = read_csv("Frames.csv")
    assert len(inputs) == len(probe["primary"]) == 5 and probe["blocked"] == 50
    for i, sample in enumerate(inputs):
        move = json.loads(route)["actions"][i]
        trace = probe["primary"][i]
        assert move == trace["move"]
        assert move["before"] == sample["before"]
        assert move["after"] == sample["witness"]["fingerprint"]
        assert all(sample["move"][key] == move[key] for key in ("kind","ax","ay","bx","by"))
        actual = [e for step in sample["witness"]["steps"] for e in step["winter"]]
        expected = [e["event"] for e in events if int(e["turn"]) == i+1 and e["event"] in ("pin", "unroll")]
        assert actual == expected == [e["kind"] for s in trace["contacts"] for e in (s["events"] or [])]
    assert [s["after"] for s in probe["primary"]] == [12,12,8,4,0]
    assert sorted(int(e["index"]) for e in events if e["event"] == "pin") == list(range(12))
    assert sum(e["event"] == "unroll" for e in events) == 1
    assert probe["primary"][-1]["contacts"][-1]["damage"][0]["afterCoverHP"] == 1
    summary = [line for line in (LIVE / "Unity.log").read_text(encoding="utf-8-sig").splitlines()
               if line.startswith("SHEET455_")]
    assert summary[-1] == f"SHEET455_OK frames={len(frames)} pins=12 reveals=1"
    result = {k:receipt[k] for k in ("apkSHA256","routeSHA256","seed","level","budget")}
    result.update(sourceFileSHA256=digest(raw), inputs=inputs)
    save("Device.json", result)
    for name in ("Events.csv", "Frames.csv"):
        shutil.copyfile(LIVE / name, HERE / name)
    return frames, summary


def package():
    frames, summary = audit()
    data = {"editor": "Unity 2022.3.62f3", "game": "Golden Heart", "level": 455,
            "editorScriptSHA256": digest(EDITOR.read_bytes()), "editorLog": summary,
            "fps": 24, "width": 720, "height": 1600, "clips": {}, "stills": {}}
    with tempfile.TemporaryDirectory(dir=LIVE) as tmp:
        for turn in (3, 4, 5):
            n = sum(int(f["turn"]) == turn for f in frames)
            path = LIVE / f"Move{turn}"
            dest = Path(tmp) / f"Move{turn}.mp4"
            assert all((path / f"{i:03}.png").exists() for i in range(n))
            subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-nostdin", "-loglevel", "error",
                            "-threads", "1", "-framerate", "24", "-i", str(path / "%03d.png"),
                            "-frames:v", str(n), "-c:v", "libx264", "-threads", "2",
                            "-pix_fmt", "yuv420p", "-crf", "16", "-movflags", "+faststart",
                            str(dest)], check=True)
            assert imageio_ffmpeg.count_frames_and_secs(str(dest))[0] == n
            data["clips"][dest.name] = {"frames": n, "complete": turn != 3,
                                        "sha256": digest(dest.read_bytes())}
            dest.replace(HERE / dest.name)
    for turn, i, name in [(3,0,"AllPins"), (5,0,"FourPins"), (5,26,"OnePin"), (5,34,"Release"),
                          (5,40,"Rollers"), (5,64,"After")]:
        src = LIVE / f"Move{turn}" / f"{i:03}.png"
        dest = HERE / f"{name}.png"
        shutil.copyfile(src, dest)
        data["stills"][dest.name] = next(f for f in frames if int(f["turn"]) == turn and int(f["frame"]) == i)
        data["stills"][dest.name]["sha256"] = digest(dest.read_bytes())
    save("Capture.json", data)
    print(summary[-1])


if __name__ == "__main__":
    package()
