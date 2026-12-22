"""Validate and publish Chapter 10 gameplay clips from paired Unity captures."""
from hashlib import sha256
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory
from zipfile import ZipFile

import imageio_ffmpeg
from PIL import Image


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORK = ROOT / ".verification-cache/Chapter10"
OUT = HERE / "Motion"
REFERENCE = "Verification/Evidence/MatchVillains237/Derived/Campaign401_500/ObstacleSequences/"
# Level, frames at 24 fps, reference figure, title and viewing cue.
CLIPS = {
    "Egg": (451, 30, "Level469_SeventeenEggCascade", "Collecting a Golden Egg",
            "A hen bobs above her nest as golden straw and a white feather fly out. Follow the egg to the counter."),
    "Change": (451, 22, "Level451_ChickenCoops", "Changing nests",
               "After a move without an egg, the ten hens duck out of the upper right and appear in the lower left. Watch the two corners together."),
    "Bridge": (452, 36, "Level452_CoopRemoval", "Opening the bridges",
               "When the final eggs leave, both groups of nine houses come apart. The posts and roofs scatter as pieces fill the openings."),
    "Reward": (500, 39, "Level500", "Reward coins",
               "Watch the coins turn as they travel to the reward display. With reduced motion the coin faces stay visible throughout the flight."),
}


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def encode(staging, key, reduced):
    level, count, source = CLIPS[key][:3]
    name = key + ("-Reduced" if reduced else "")
    folder = WORK / "Motion" / name
    receipt = json.loads((folder / "Capture.json").read_bytes())
    raw = (WORK / "Routes" / f"Level{level}.json").read_bytes()
    archived = HERE / "WinningReplays.zip"
    if archived.exists():
        with ZipFile(archived) as archive:
            if archive.read(f"Level{level}.json") != raw:
                raise ValueError(f"{name} route differs from the published archive.")
    route = json.loads(raw)
    action = route["actions"][receipt["move"] - 1]
    if (receipt["level"], receipt["effect"], receipt["seed"], receipt["moveFingerprint"], receipt["reduced"]) != (
            level, key, route["seed"], action["before"], reduced):
        raise ValueError(f"{name} differs from its verified action.")
    fps = receipt["fps"]
    span = receipt["lastClock"] - receipt["firstClock"]
    lead = receipt["contactClock"] - receipt["firstClock"]
    # Level 500's first power chain groups eight Guardian contacts into five
    # pauses. The game clock stops during these holds while Unity still emits
    # a frame every 1/24 s. The first hold can straddle the start of the clip.
    expected = (count - 1) / 24
    valid_span = .80 <= span <= 1.15 if key == "Reward" else abs(span - expected) <= .10
    minimum_tail = {"Change": .48, "Reward": .58}.get(key, .80)
    if (receipt["frames"] != count or fps != 24 or not valid_span or
            not .10 <= lead <= .32 or span - lead < minimum_tail):
        raise ValueError(f"{name} misses contact. Span {span:.3f}s, lead {lead:.3f}s.")
    evidence = ROOT / (REFERENCE + source + ".json")
    if key == "Reward":
        evidence = evidence.parents[1] / "Layouts/Level500.json"
    figure = json.loads(evidence.read_bytes())["reviewed_source" if key == "Reward" else "figure"]
    if digest(ROOT / figure["file"]) != figure["sha256"]:
        raise ValueError(f"{name} reference sequence changed.")

    samples = set()
    hashes = sha256()
    for i in range(count):
        frame = folder / f"{i:03}.png"
        hashes.update(bytes.fromhex(digest(frame)))
        with Image.open(frame) as image:
            if image.format != "PNG" or image.size != (720, 1600):
                raise ValueError(f"Invalid frame in {frame}")
            samples.add(sha256(image.crop((25, 410, 695, 1230)).tobytes()).digest())
    if len(samples) < (7 if key == "Change" else 14):
        raise ValueError(f"Insufficient movement in {name}")
    movie = staging / (name + ".mp4")
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-hide_banner", "-loglevel", "error", "-y",
                    "-framerate", str(fps), "-i", str(folder / "%03d.png"), "-frames:v", str(count),
                    "-c:v", "libx264", "-threads", "3", "-pix_fmt", "yuv420p", "-preset", "medium", "-crf", "16",
                    "-movflags", "+faststart", str(movie)], check=True)
    receipt.update(routeSha256=sha256(raw).hexdigest(),
                   levelSha256=digest(ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C10_L{level}.json"),
                   pngSequenceSha256=hashes.hexdigest(), videoSha256=digest(movie),
                   file=movie.name, distinctBoardFrames=len(samples), referenceFigure=figure)
    return receipt


def pair(key, left, right):
    _, _, ref, title, caption = CLIPS[key]
    identity = ("effect", "level", "seed", "move", "moveFingerprint", "frames", "fps", "phase", "levelSha256", "routeSha256")
    if any(left[k] != right[k] for k in identity) or left["pngSequenceSha256"] == right["pngSequenceSha256"]:
        raise ValueError(f"Mismatched or duplicate {key} clips.")
    reference = "Reference opening" if key == "Reward" else "Reference sequence"
    panels = "".join(f'<figure><figcaption>{label}</figcaption>'
                     f'<video aria-label="{title}, {label}" width="720" height="1600" preload="auto" muted playsinline controls src="{receipt["file"]}"></video></figure>'
                     for label, receipt in zip(("Standard motion", "Reduced motion"), (left, right)))
    return f'''<section id="{key.lower()}"><h2>{title}</h2>
<p><a href="../Gallery.html#level{left['level']}">Level {left['level']}</a> · Move {left['move']} ·
<a href="../../../../{left['referenceFigure']['file']}">{reference} from {ref[5:8]}</a></p>
<p>{caption}</p>
<div class="tools"><button type="button">Play both</button>
<select aria-label="Playback speed"><option value="1">1×</option><option value=".5">½×</option><option value=".25">¼×</option></select>
<input type="range" min="0" max="{left['frames'] - 1}" step="1" value="0" aria-label="Frame of both clips">
<output>1 / {left['frames']}</output></div><div class="pair">{panels}</div></section>'''


def publish(staging):
    log = WORK / "Motion/Unity.log"
    native = log.read_text(encoding="utf-8", errors="replace")
    if "CHAPTER10_CAMPAIGN_MOTION_OK" not in native or "Initialize engine version: 2022.3.62f3" not in native:
        raise ValueError("A completed Unity motion review is required.")
    receipts, gallery = [], [HEADER]
    for key in CLIPS:
        standard = encode(staging, key, False)
        reduced = encode(staging, key, True)
        receipts.extend([standard, reduced])
        gallery.append(pair(key, standard, reduced))
    gallery.append('<footer><a href="Capture.json">Frame timings, inputs and checksums</a> · '
                   '<a href="../Artwork.md">Original artwork</a></footer>' + CONTROLS)
    (staging / "Bridge.png").write_bytes((WORK / "Motion/Bridge/011.png").read_bytes())
    (staging / "Gallery.html").write_text("\n".join(gallery) + '</main></html>\n', encoding="utf-8")
    (staging / "Capture.json").write_text(json.dumps({"renderer": "GameplayScreen", "unity": "2022.3.62f3",
        "width": 720, "height": 1600, "logSha256": digest(log), "clips": receipts}, indent=2) + "\n", encoding="utf-8")


HEADER = '''<!doctype html><html lang="en"><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Golden Eggs, nesting boxes and reward coins</title><style>
body{background:#f8f3e7;color:#332c21;font:16px/1.5 system-ui,sans-serif;max-width:740px;margin:auto;padding:0 1rem 2rem}
h1,h2{font-family:Georgia,serif;margin-bottom:0}a{color:#236255}p{margin:.5rem 0 1rem}
nav{display:flex;flex-wrap:wrap;gap:.45rem 1rem}header,button{background:#153f42;color:#fff4d6}
header{position:sticky;top:0;z-index:2;display:flex;justify-content:space-between;border-bottom:3px solid #d5aa55;padding:.6rem .8rem}
header a{color:inherit}section{border-top:1px solid #c8bda8;margin:2rem 0}section,h1{scroll-margin-top:3rem}
.pair{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:.8rem}figure{margin:0}figcaption{font-weight:600;margin-bottom:.3rem}
video{display:block;width:100%;height:auto;aspect-ratio:72/125;object-fit:cover;object-position:50% 12%;background:#24332f}
body:has(#full:checked) video,video:fullscreen{aspect-ratio:9/20;object-fit:contain}
.tools{display:flex;align-items:center;gap:.8rem;margin:.7rem 0}label,input,button,select{cursor:pointer;accent-color:#236255}
button,select{border:1px solid #153f42;border-radius:.4rem;padding:.45rem .7rem;font:inherit}
input[type=range]{flex:auto;min-width:3rem;width:3rem}output{font-variant-numeric:tabular-nums;min-width:4rem;text-align:right}
@media(max-width:520px){.pair,.tools{gap:.4rem}button,select{padding:.35rem}body{font-size:.875rem;padding:0 .5rem 1rem}}
</style><main><p><a href="../Gallery.html">Chapter 10 opening boards</a> · <a href="../README.md">Chapter report</a></p>
<header><label><input id="full" type="checkbox"> Show full screens</label><a href="#index">Clip index ↑</a></header>
<h1 id="index">Golden Eggs, nesting boxes and reward coins</h1>
<p>Compare the same move in both motion settings, captured from Unity at 720 × 1600 and 24 frames per second.
Play both clips together or drag the slider to inspect contact, flight and landing one frame at a time.</p>
<nav><a href="#egg">Golden Egg</a><a href="#change">Changing nests</a><a href="#bridge">Opening the bridges</a><a href="#reward">Reward coins</a></nav>'''

CONTROLS = '''<script>
const full = document.querySelector("#full");
full.onchange = () => document.querySelectorAll("video").forEach(v => v.controls = full.checked);
full.onchange();
for (const section of document.querySelectorAll("section")) {
  const videos = [...section.querySelectorAll("video")];
  const [left, right] = videos;
  const button = section.querySelector("button");
  const speed = section.querySelector("select");
  const frame = section.querySelector("input");
  const count = Number(frame.max) + 1;
  let playing = false, tick;
  function showFrame() {
    section.querySelector("output").textContent = (Number(frame.value) + 1) + " / " + count;
  }
  function stop() {
    playing = false;
    cancelAnimationFrame(tick);
    videos.forEach(v => v.pause());
    button.textContent = "Play both";
  }
  function seek() {
    stop();
    videos.forEach(v => v.currentTime = Number(frame.value) / 24);
    showFrame();
  }
  function update() {
    if (!playing) return;
    frame.value = Math.min(count - 1, Math.floor(left.currentTime * 24));
    showFrame();
    if (Math.abs(right.currentTime - left.currentTime) > 1 / 24) right.currentTime = left.currentTime;
    tick = requestAnimationFrame(update);
  }
  frame.oninput = seek;
  speed.onchange = () => videos.forEach(v => v.playbackRate = Number(speed.value));
  button.onclick = () => {
    if (playing) return stop();
    if (Number(frame.value) === count - 1) frame.value = 0;
    seek();
    speed.onchange();
    playing = true;
    button.textContent = "Pause both";
    Promise.all(videos.map(v => v.play())).then(update, stop);
  };
  left.onended = () => {
    if (!playing) return;
    frame.value = count - 1;
    showFrame();
    stop();
  };
  for (const v of videos) v.onpause = () => { if (playing && !v.ended && v.paused) stop(); };
}
</script>'''


if __name__ == "__main__":
    with TemporaryDirectory(prefix="publish-motion-", dir=WORK) as directory:
        staging = Path(directory)
        publish(staging)
        OUT.mkdir(exist_ok=True)
        for path in sorted(staging.iterdir()):
            path.replace(OUT / path.name)
    print(f"Published {2 * len(CLIPS)} paired gameplay clips in {OUT}")
