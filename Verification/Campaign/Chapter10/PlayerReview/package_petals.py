"""Publish the L454 native capture and the matching live HUD observations."""
from csv import DictReader
from hashlib import sha256
import json
from pathlib import Path
import re
from shutil import copyfile
import struct
import subprocess
from tempfile import TemporaryDirectory
from zipfile import ZipFile

import imageio_ffmpeg


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
WORK = ROOT / ".verification-cache/PlayerReview451_500/Obstacles/Petals"
CLIP = WORK / "Petals454"


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def require(ok, detail):
    if not ok:
        raise ValueError(detail)


def publish(folder):
    log = (WORK / "Unity.log").read_text("utf-8-sig", errors="replace")
    require("Initialize engine version: 2022.3.62f3" in log and "CHAPTER10_PETALS_OK" in log,
            "The live game did not complete the capture")
    with ZipFile(HERE.parent / "WinningReplays.zip") as archive:
        raw = archive.read("Level454-454173.json")
    route = json.loads(raw)
    capture = json.loads((CLIP / "Capture.json").read_bytes())
    expected = (454, 454173, 10, route["actions"][9]["before"], "powerFall", 24, 67, False)
    fields = ("level", "seed", "move", "moveFingerprint", "phase", "fps", "frames", "reduced")
    require(tuple(capture[name] for name in fields) == expected, "Unexpected move or frame count")
    match = re.search(r"CHAPTER10_PETAL_TIMING start=([\d.]+) paint=([\d.]+) clear=([\d.]+) launch=([\d.]+) arrival=([\d.]+)", log)
    require(match, "Missing live petal timings")
    start, paint, clear, launch, arrival = map(float, match.groups())
    require(paint + .159 <= clear <= launch < arrival, "Early collection")
    first = capture["firstClock"] - start
    last = capture["lastClock"] - start
    require(first < 1.7 and last > arrival + .25 and abs(last-first-66/24) < .07, "Incomplete clip")
    samples = list(DictReader((CLIP / "HUD.csv").read_text("utf-8-sig").splitlines()))
    visible = [r for r in samples if first-.001 <= float(r["phaseTime"]) <= last+.001]
    require(len(visible) >= 60 and all(r["petalText"].isdigit() for r in visible), "Missing or negative live HUD value")
    frame_hashes = sha256()
    different = set()
    for i in range(capture["frames"]):
        frame = CLIP / f"{i:03}.png"
        digest_bytes = bytes.fromhex(digest(frame))
        frame_hashes.update(digest_bytes)
        different.add(digest_bytes)
        with frame.open("rb") as stream:
            header = stream.read(24)
        require(header[:4] == b"\x89PNG" and struct.unpack(">II", header[16:]) == (720,1600), str(frame))
    require(len(different) >= 48, "Too few distinct frames")
    movie = folder / "Petals454.mp4"
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-nostdin", "-loglevel", "error", "-threads", "1",
                    "-framerate", "24", "-i", str(CLIP / "%03d.png"), "-frames:v", "67", "-c:v",
                    "libx264", "-threads", "2", "-pix_fmt", "yuv420p", "-crf", "16", "-movflags", "+faststart",
                    str(movie)], check=True)
    require(imageio_ffmpeg.count_frames_and_secs(str(movie))[0] == 67, "Missing video frames")
    stills = []
    for key, stamp in (("Chain",2.5),("Reveal",paint+.08),("Flight",launch+.25),("Arrival",arrival+.13)):
        index = round((stamp-first)*24)
        output = folder / f"Petals454-{key}.png"
        copyfile(CLIP / f"{index:03}.png", output)
        stills.append(dict(file=output.name, sha256=digest(output), index=index, phaseTime=round(first+index/24,4)))
    display = folder / "Petals454-HUD.csv"
    copyfile(CLIP / "HUD.csv", display)
    capture.update(renderer="Unity Editor 2022.3.62f3 GameplayScreen", width=720, height=1600,
                   timing=dict(start=start,paint=paint,clear=clear,launch=launch,arrival=arrival),
                   file=movie.name,videoSha256=digest(movie), routeSha256=sha256(raw).hexdigest(),
                   logSha256=digest(WORK / "Unity.log"), framesSha256=frame_hashes.hexdigest(),
                   hudSha256=digest(display), hudObservations=len(visible),
                   minVisible=min(int(r["petalText"]) for r in visible),
                   maxVisible=max(int(r["petalText"]) for r in visible),
                   distinctFrames=len(different), stills=stills)
    (folder / "Petals454.json").write_text(json.dumps(capture,indent=2)+"\n", encoding="utf-8")
    print(capture)


if __name__ == "__main__":
    with TemporaryDirectory(dir=WORK) as tmp:
        folder = Path(tmp)
        publish(folder)
        for file in folder.iterdir():
            file.replace(HERE / file.name)

