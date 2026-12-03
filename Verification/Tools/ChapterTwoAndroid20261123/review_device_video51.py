"""Read-only finalized Level51 Android video decoding for independent review.

No ADB, Editor, source-image edits or application input. Full selected PNGs are
decoded without resizing; labelled overviews are separate navigation aids.
"""
from pathlib import Path
import hashlib
import json
import shutil
import subprocess
from PIL import Image, ImageDraw


def binding(path):
    path = Path(path)
    return {"path": path.as_posix(), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}


class VideoReview:
    def __init__(self, folder, name, output):
        self.folder, self.name, self.output = Path(folder), name, Path(output)
        self.video = self.folder / (name + ".mp4")
        self.receipt_path = self.folder / (name + ".record.json")
        self.receipt = json.loads(self.receipt_path.read_text(encoding="utf-8-sig"))
        assert self.receipt.get("stoppedUtc"), "Recording is not finalized."
        assert binding(self.video)["sha256"] == self.receipt["sha256"], "Recording hash differs."
        self.output.mkdir(parents=True, exist_ok=True)
        self.metadata = self._probe("VideoMetadata.json", ["-show_streams", "-show_format"])
        self.frames = self._probe("FrameTimestamps.json", ["-select_streams", "v:0", "-show_frames", "-show_entries", "frame=pts,pts_time"]) ["frames"]
        self.timebase = self.metadata["streams"][0]["time_base"]
        numerator, denominator = [int(n) for n in self.timebase.split("/")]
        self.seconds_per_tick = numerator / denominator

    def _probe(self, name, args):
        target = self.output / name
        if target.exists():
            return json.loads(target.read_text(encoding="utf8"))
        result = json.loads(subprocess.check_output([shutil.which("ffprobe"), "-v", "error", *args, "-of", "json", str(self.video)]))
        target.write_text(json.dumps(result, indent=2), encoding="utf8")
        return result

    def extract(self, times, prefix="Frame"):
        indices = sorted(set(min(range(len(self.frames)), key=lambda i: abs(float(self.frames[i]["pts_time"]) - t)) for t in times))
        missing = [i for i in indices if not (self.output / (prefix + "_%09d.png" % self.frames[i]["pts"])).exists()]
        if missing:
            expression = "+".join("eq(n\\,%d)" % i for i in missing)
            subprocess.run([shutil.which("ffmpeg"), "-hide_banner", "-loglevel", "error", "-threads", "1", "-copyts", "-i", str(self.video), "-vf", "select=" + expression, "-fps_mode", "passthrough", "-enc_time_base", self.timebase, "-frame_pts", "1", str(self.output / (prefix + "_%09d.png"))], check=True)
        rows = [{"frameIndex": i, "ptsTicks": self.frames[i]["pts"], "ptsSeconds": float(self.frames[i]["pts_time"]), **binding(self.output / (prefix + "_%09d.png" % self.frames[i]["pts"]))} for i in indices]
        (self.output / (prefix + "Selection.json")).write_text(json.dumps(rows, indent=2), encoding="utf8")
        return rows

    def atlas(self, rows, name, crop=None, cell_width=360, columns=4):
        pictures = []
        for row in rows:
            picture = Image.open(row["path"]).convert("RGB")
            if crop:
                picture = picture.crop(crop)
            height = round(picture.height * cell_width / picture.width)
            pictures.append(picture.resize((cell_width, height)))
        cell_height = max(p.height for p in pictures) + 24
        canvas = Image.new("RGB", (columns * cell_width, ((len(rows) + columns - 1) // columns) * cell_height), (32, 32, 32))
        draw = ImageDraw.Draw(canvas)
        for i, (row, picture) in enumerate(zip(rows, pictures)):
            x, y = i % columns * cell_width, i // columns * cell_height
            canvas.paste(picture, (x, y))
            draw.text((x + 4, y + cell_height - 20), "PTS %.6fs" % row["ptsSeconds"], fill="white")
        target = self.output / name
        canvas.save(target, quality=94)
        return {**binding(target), "processing": "Labelled resized/cropped navigation aid; exact full-frame PNGs are retained."}

    def provenance(self):
        stream = self.metadata["streams"][0]
        return {"video": binding(self.video), "recordReceipt": binding(self.receipt_path), "runId": self.receipt["runId"], "commandId": self.receipt["commandId"], "revision": self.receipt["revision"], "timeBase": self.timebase, "width": stream["width"], "height": stream["height"], "duration": float(self.metadata["format"]["duration"]), "metadata": binding(self.output / "VideoMetadata.json"), "frameTimestamps": binding(self.output / "FrameTimestamps.json"), "decoder": binding(Path(__file__)), "extraction": "ffprobe original frame PTS; ffmpeg -threads 1 -copyts exact frame-index selection -fps_mode passthrough -enc_time_base original -frame_pts 1. No resizing of full PNGs."}
