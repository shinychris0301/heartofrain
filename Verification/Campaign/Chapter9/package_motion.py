"""Verify live GameplayScreen clips and publish matched inputs at 24 fps."""
from hashlib import sha256
import json
from pathlib import Path
import shutil
import subprocess
from tempfile import TemporaryDirectory
from zipfile import ZipFile

import imageio_ffmpeg
from PIL import Image


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORK = ROOT / ".verification-cache/Chapter9"
OUT = HERE / "Motion"
# Level, move, frame count (including five lead-in frames), title, viewing cue.
CLIPS = {
    "Snowman": (423, 1, 32, "Snowman impact", "A match strikes three snowmen in a column. Follow the pieces of snow and the colored fragments as they separate."),
    "Snow": (426, 3, 32, "Snow cleared", "A match removes two patches of exposed snow. Watch the edges of the white ground as the pieces scatter."),
    "Regrowth": (431, 1, 31, "Snowmen forming", "Two snowmen return side by side after the ordinary pieces settle."),
    "Pin": (430, 1, 50, "Pins flying loose", "Four pins come loose near the corner where two sheets meet. A second hit removes two more pins. The upper sheet rolls away while the lower one stays pinned."),
    "Reveal": (445, 2, 37, "The last pins", "Three pins release the right strip. Follow its folding edges to see the Pumpkins and Spring Reservoir underneath."),
    "Reservoir": (414, 3, 43, "Spring Reservoir", "The tank on the right breaks open. Two capsules travel to separate landing sites."),
    "Capsule": (414, 4, 43, "Fish Capsule", "The capsule breaks into pieces and two River Fish leave the same shell. Watch them land on different tiles."),
    "Coil": (447, 4, 43, "Rain Coil", "Three Volts leave the same coil on the left and travel to different cells above it."),
    "Reel": (444, 4, 43, "Blossom Reel", "A reel breaks near the center. Follow the sweep to the left as each patch of petals appears."),
    "Bloom": (427, 7, 32, "Snap Bloom", "Watch a power-up emerge in the flower’s cell below the center of the board."),
}
COMPARISONS = {"Snowman": (401, 2, 26), "Snow": (401, 4, 30), "Regrowth": (401, 1, 22),
               "Pin": (405, 2, 24), "Reveal": (405, 7, 32)}


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def encode(staging, archive, key, reduced=False, comparison=False):
    level, move_number, expected_frames = COMPARISONS[key] if comparison else CLIPS[key][:3]
    name = key + ("-Reduced" if reduced else "")
    folder = Path("After") / name if comparison else Path(name)
    source = WORK / "Motion" / folder
    receipt = json.loads((source / "Capture.json").read_bytes())
    raw_route = archive.read(f"Level{level}.json")
    route = json.loads(raw_route)
    move = route["actions"][move_number - 1]
    if (receipt["level"], receipt["effect"], receipt["move"], receipt["seed"], receipt["moveFingerprint"], receipt["reduced"]) != (
            level, key, move_number, route["seed"], move["before"], reduced):
        raise ValueError(f"{folder} differs from the published campaign input.")
    count, fps = receipt["frames"], receipt["fps"]
    span = receipt["lastClock"] - receipt["firstClock"]
    lead = receipt["contactClock"] - receipt["firstClock"]
    # The L430 crossing immediately after the pin release triggers one .12 s
    # GuardianImpactClock442 pause. Unity keeps rendering at 24 fps during it.
    hold = .12 if (level, move_number) == (430, 1) else 0
    if (count != expected_frames or fps != 24 or abs(span + hold - (count - 1) / fps) > .10 or
            not (-.08 if comparison else .10) <= lead <= .32 or
            (not comparison and span - lead < .75)):
        raise ValueError(f"{folder} misses the effect window. Received {count} frames at {fps} fps, span {span:.3f}s, lead {lead:.3f}s.")

    # Sample the board only, excluding UI timers and score text.
    board_samples = set()
    frames_hash = sha256()
    for i in range(count):
        frame = source / f"{i:03}.png"
        frames_hash.update(bytes.fromhex(digest(frame)))
        with Image.open(frame) as image:
            if image.format != "PNG" or image.size != (720, 1600):
                raise ValueError(f"Invalid frame geometry in {frame}")
            board_samples.add(sha256(image.crop((25, 410, 695, 1230)).tobytes()).digest())
    if len(board_samples) < min(12, count // 2):
        raise ValueError(f"{folder} has too few changing board frames.")
    movie = staging / folder.with_suffix(".mp4")
    movie.parent.mkdir(exist_ok=True)
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-hide_banner", "-loglevel", "error", "-y",
                    "-framerate", str(fps), "-i", str(source / "%03d.png"), "-frames:v", str(count),
                    "-c:v", "libx264", "-threads", "3", "-pix_fmt", "yuv420p", "-preset", "medium", "-crf", "17",
                    "-movflags", "+faststart", str(movie)], check=True)
    receipt.update(routeSha256=sha256(raw_route).hexdigest(),
                   levelSha256=digest(ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C09_L{level}.json"),
                   pngSequenceSha256=frames_hash.hexdigest(), videoSha256=digest(movie),
                   file=movie.relative_to(staging).as_posix(), distinctBoardFrames=len(board_samples))
    return receipt


def pair(key, left, right, comparison=False):
    title, cue = CLIPS[key][3:]
    labels = ("Before", "Revised") if comparison else ("Standard motion", "Reduced motion")
    identity = ("effect", "level", "seed", "move", "moveFingerprint", "frames", "fps", "phase", "levelSha256", "routeSha256")
    if any(left[k] != right[k] for k in identity):
        raise ValueError(f"The two {key} clips do not show the same move, phase and timing.")
    anchor = ("compare-" if comparison else "") + key.lower()
    text = "" if comparison else f"<p>{cue}</p>"
    panels = "".join(f'<figure><figcaption>{label}</figcaption>'
                     f'<video aria-label="{title}, {label}" width="720" height="1600" preload="auto" muted playsinline controls src="{receipt["file"]}"></video></figure>'
                     for label, receipt in zip(labels, (left, right)))
    return f'''<section id="{anchor}"><h2>{title}</h2>
<p class="location"><a href="../Gallery.html#level{left['level']}">Level {left['level']}</a> · Move {left['move']}</p>
{text}<div class="pair">{panels}</div>
<div class="tools"><button type="button">Play both</button>
<select aria-label="Playback speed"><option value="1">1×</option><option value=".5">½×</option><option value=".25">¼×</option></select>
<input type="range" min="0" max="{left['frames'] - 1}" step="1" value="0" aria-label="Frame of both clips">
<output>1 / {left['frames']}</output></div></section>'''


def encode_review(staging):
    log = WORK / "Motion/Unity.log"
    native_log = log.read_text(encoding="utf-8", errors="replace")
    if "CHAPTER9_CAMPAIGN_MOTION_OK" not in native_log or "Initialize engine version: 2022.3.62f3" not in native_log:
        raise ValueError("A completed native campaign capture is required.")
    # Keep the first published review as an immutable baseline on later runs.
    original = WORK / "OriginalMotion"
    if not (original / "Capture.json").exists():
        original = OUT / "Before"
    prior = json.loads((original / "Capture.json").read_bytes())
    before = {clip["effect"]: clip for clip in prior["clips"] if not clip["reduced"]}
    before_dir = staging / "Before"
    before_dir.mkdir()
    receipts, revised = [], []
    gallery = [HEADER, '<nav>' + "".join(f'<a href="#{key.lower()}">{clip[3]}</a>' for key, clip in CLIPS.items())
               + '<a href="#comparisons">Before and after</a></nav>']
    with ZipFile(HERE / "WinningReplays.zip") as archive:
        for key in CLIPS:
            standard = encode(staging, archive, key)
            reduced = encode(staging, archive, key, reduced=True)
            receipts.extend([standard, reduced])
            gallery.append(pair(key, standard, reduced))
        gallery.append('<h1 id="comparisons">Before and after</h1><p>These five comparisons replay the original moves on levels 401 and 405. Each pair uses the same opening, seed, action and frame count.</p>')
        for key in COMPARISONS:
            old = before[key]
            movie = original / old["file"]
            if movie.name != f"{key}.mp4" or digest(movie) != old["videoSha256"]:
                raise ValueError(f"The original {key} clip differs from its capture record.")
            shutil.copyfile(movie, before_dir / movie.name)
            current = encode(staging, archive, key, comparison=True)
            if old["videoSha256"] == current["videoSha256"]:
                raise ValueError(f"The {key} clip has not changed.")
            revised.append(current)
            gallery.append(pair(key, dict(old, file="Before/" + movie.name), current, comparison=True))
    gallery.append('<footer><a href="Capture.json">Capture timings, route inputs and checksums</a> · '
                   '<a href="Before/Capture.json">Original capture record</a> · '
                   '<a href="../ObstacleStudy.md">Reference footage and obstacle rules</a></footer>' + CONTROLS)
    (staging / "Gallery.html").write_text("\n".join(gallery) + '</main></html>\n', encoding="utf-8")
    (before_dir / "Capture.json").write_text(json.dumps(dict(prior, clips=list(before.values())), indent=2) + "\n", encoding="utf-8")
    (staging / "Capture.json").write_text(json.dumps({"renderer": "GameplayScreen", "unity": "2022.3.62f3",
        "width": 720, "height": 1600, "logSha256": digest(log), "clips": receipts, "comparisons": revised,
        "baseline": "Before/Capture.json", "baselineSHA256": digest(before_dir / "Capture.json")}, indent=2) + "\n", encoding="utf-8")


HEADER = '''<!doctype html><html lang="en"><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Chapter 9 obstacle motion</title><style>
body{background:#f8f3e7;color:#332c21;font:16px/1.5 system-ui,sans-serif;max-width:900px;margin:auto;padding:0 1rem 2rem}
h1,h2{font-family:Georgia,serif;margin-bottom:0}a{color:#236255}p{margin:.5rem 0 1rem}
nav{display:flex;flex-wrap:wrap;gap:.45rem 1rem}header,button{background:#153f42;color:#fff4d6}
header{position:sticky;top:0;z-index:2;display:flex;justify-content:space-between;border-bottom:3px solid #d5aa55;padding:.6rem .8rem}
header a{color:inherit}section{border-top:1px solid #c8bda8;margin:2rem 0}section,h1{scroll-margin-top:3rem}
.pair{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:.8rem}figure{margin:0}figcaption{font-weight:600;margin-bottom:.3rem}
video{display:block;width:100%;height:auto;aspect-ratio:4/5;object-fit:cover;object-position:50% 53%;background:#24332f}
body:has(#full:checked) video,video:fullscreen{aspect-ratio:9/20;object-fit:contain}
.tools{display:flex;align-items:center;gap:.8rem;margin-top:.7rem}label,input,button,select{cursor:pointer;accent-color:#236255}
button,select{border:1px solid #153f42;border-radius:.4rem;padding:.45rem .7rem;font:inherit}
input[type=range]{flex:auto;min-width:3rem;width:3rem}output{font-variant-numeric:tabular-nums;min-width:4rem;text-align:right}
@media(max-width:520px){.pair,.tools{gap:.4rem}button,select{padding:.35rem}body{font-size:.875rem;padding:0 .5rem 1rem}}
</style><main><p><a href="../Gallery.html">Chapter 9 opening boards</a></p>
<header><label><input id="full" type="checkbox"> Show full screens</label><a href="#index">Clip index ↑</a></header>
<h1 id="index">Chapter 9 obstacle motion</h1>
<p>Compare the same move in both motion settings, captured from Unity at 720 × 1600 and 24 frames per second.
Play both clips together or drag the slider to inspect contact, flight and landing one frame at a time.</p>'''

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
        encode_review(staging)
        OUT.mkdir(exist_ok=True)
        for path in sorted(staging.rglob("*")):
            if path.is_file():
                target = OUT / path.relative_to(staging)
                target.parent.mkdir(exist_ok=True, parents=True)
                path.replace(target)
    print(f"Published {2 * len(CLIPS)} campaign clips and {len(COMPARISONS)} before/after pairs in {OUT}")
