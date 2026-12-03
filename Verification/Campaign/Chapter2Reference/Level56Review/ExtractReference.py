"""Read retained56 footage only; journal SHA and original PTS are mandatory."""
import argparse
import hashlib
import json
import shutil
import subprocess
from pathlib import Path
from PIL import Image, ImageDraw

p = argparse.ArgumentParser()
p.add_argument("boot")
p.add_argument("video")
p.add_argument("group")
p.add_argument("start", type=float)
p.add_argument("end", type=float)
p.add_argument("step", type=float)
a = p.parse_args()
OUT = Path(__file__).resolve().parent
ROOT = next(p for p in OUT.parents if (p / "Codex_Handoff").is_dir())
BOOT = ROOT / "Verification/Evidence/MatchVillains237/ADBBlueStacks" / ("Boot_" + a.boot)
VIDEO = BOOT / "Video" / (a.video + ".mp4")
journal = BOOT / "Actions.jsonl"
events = [json.loads(line) for line in journal.read_text(encoding="utf-8").splitlines()]
saved = next(e for e in events if e.get("phase") == "video_segment_saved" and Path(e["file"]).name == VIDEO.name)
group = OUT / "SourceFrames" / a.group
group.mkdir(parents=True, exist_ok=True)


def binding(path):
    data = path.read_bytes()
    return {"path": path.relative_to(ROOT).as_posix(), "sha256": hashlib.sha256(data).hexdigest(), "bytes": len(data)}


meta = group / "Metadata.json"
if meta.exists():
    metadata = json.loads(meta.read_text(encoding="utf-8"))
    assert metadata["video"]["sha256"] == saved["sha256"] and metadata["video"]["bytes"] == VIDEO.stat().st_size
else:
    source = binding(VIDEO)
    assert source["sha256"] == saved["sha256"]
    probe = json.loads(subprocess.check_output([shutil.which("ffprobe"), "-v", "error", "-select_streams", "v:0",
        "-show_frames", "-show_entries", "stream=width,height,time_base,avg_frame_rate:format=duration:frame=best_effort_timestamp,best_effort_timestamp_time", "-of", "json", str(VIDEO)], text=True))
    metadata = {"video": source, "journal": binding(journal), "savedEvent": saved, "probe": probe}
    meta.write_text(json.dumps(metadata, indent=2) + "\n", encoding="utf-8")
probe = metadata["probe"]
assert 0 <= a.start <= a.end <= float(probe["format"]["duration"]) and a.step > 0
frames = probe["frames"]
times = [a.start + i * a.step for i in range(int((a.end-a.start)/a.step)+1)]
pts = sorted({int(min(frames, key=lambda f: abs(float(f["best_effort_timestamp_time"])-t))["best_effort_timestamp"]) for t in times})
missing = [n for n in pts if not (group / ("Frame_%010d.png" % n)).exists()]
if missing:
    expression = "+".join("eq(pts\\,%d)" % n for n in missing)
    subprocess.run([shutil.which("ffmpeg"), "-v", "error", "-i", str(VIDEO), "-vf", "select="+expression,
                    "-fps_mode", "passthrough", "-enc_time_base:v", probe["streams"][0]["time_base"], "-frame_pts", "1",
                    str(group / "Frame_%010d.png")], check=True)
rows = [{"pts": n, "seconds": float(next(f["best_effort_timestamp_time"] for f in frames if int(f["best_effort_timestamp"]) == n)),
         "image": binding(group / ("Frame_%010d.png" % n))} for n in pts]
selection = {"group": a.group, "video": metadata["video"], "journal": metadata["journal"], "timeBase": probe["streams"][0]["time_base"],
             "window": [a.start, a.end, a.step], "frames": rows,
             "scope": "Original PTS full PNGs from retained56 reference video. JPEG overview is resized navigation only; no emulator/ADB/Editor used."}
(group / "Selection.json").write_text(json.dumps(selection, indent=2)+"\n", encoding="utf-8")
w, h, cols = 225, 420, 6
atlas = Image.new("RGB", (cols*w, ((len(rows)+cols-1)//cols)*h), "#222222")
draw = ImageDraw.Draw(atlas)
for i, row in enumerate(rows):
    im = Image.open(ROOT / row["image"]["path"]).convert("RGB")
    im.thumbnail((w, h-20)); x,y = i%cols*w, i//cols*h
    atlas.paste(im, (x,y+20)); draw.text((x+2,y+3), "%.6fs / %d" % (row["seconds"],row["pts"]), fill="white")
atlas.save(group / "Overview.jpg", quality=92)
print(json.dumps({"group": a.group, "frames": len(rows), "videoSHA256": metadata["video"]["sha256"], "duration": probe["format"]["duration"]}))

