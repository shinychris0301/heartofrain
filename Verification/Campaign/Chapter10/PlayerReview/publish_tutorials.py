"""Cross-check the Chapter 10 editor captures and tool probes against supplied records."""
from hashlib import sha256
import json
from pathlib import Path
import re
import shutil

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
OUTPUT = HERE / "Tutorials"
CAPTURE = ROOT / ".verification-cache/Chapter10/Tutorials"
SOURCE = ROOT / "Verification/Evidence/MatchVillains237/Derived/Campaign401_500"
LOCALES = ("en", "es", "fr", "de", "ru")
EXAMPLES = {
    453: ("Cannon", "Axe", [5,0]),
    455: ("Hammer", "Hammer", [7,8]),
    460: ("Axe", "Ram", [6,7]),
    464: ("Magic Book", "Atlas", None)
}


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def require(value, message):
    if not value:
        raise ValueError(message)


def verify(rec):
    require(digest(ROOT / rec["file"]) == rec["sha256"], rec["file"])


def reference():
    cards = sorted(int(p.stem[5:]) for p in (SOURCE / "Tutorials").glob("Level*.json")
                   if 451 <= int(p.stem[5:]) <= 500)
    require(cards == [451], "Reference introduction list changed")
    lesson = json.loads((SOURCE / "Tutorials/Level451.json").read_bytes())
    for key in ("tutorial", "opening"):
        verify(lesson[key])
    require(lesson["opening_moves"] == 30 and lesson["goal"] == {"GoldenEggs": 50}, "Hen targets")
    examples = []
    observed = json.loads((SOURCE / "BoosterTimelines.json").read_bytes())
    for row in observed["observations"]:
        n = row["level"]
        name, local, location = EXAMPLES[n]
        verify(row["checkpoint"])
        verify(row["frame_strip"])
        checkpoint = json.loads((ROOT / row["checkpoint"]["file"]).read_bytes())
        tool, = checkpoint["tools"]
        for phase in ("before", "selected", "hit", "after"):
            verify(tool[phase])
        require(row["tool"] == name and tool["kind"] == name.replace(" ", "") and
                tool["target_tracking"] == location and tool["moves_after"] == tool["moves_before"] and
                tool["stock_before"] == tool["stock_after"] + 1, f"Changed tool example {n}")
        examples.append(dict(level=n, source=name, local=local, target=location, frames=row["frame_strip"],
                             checkpoint=row["checkpoint"], moves=tool["moves_after"]))
    require(sorted(r["level"] for r in examples) == sorted(EXAMPLES), "Incomplete reference")
    return lesson, examples


def extra_examples():
    model = json.loads((OUTPUT / "ToolExamples.json").read_bytes())
    require(model["scriptSHA256"] == digest(HERE / "ToolExamples.cs") and
            model["replaySHA256"] == digest(HERE.parent / "WinningReplays.zip"), "Tool checks out of date")
    source = []
    for n, attempt, local in [(476, 3, ["Atlas"]), (495, 2, ["Ram", "Axe", "Hammer", "Atlas"])]:
        path = SOURCE / f"Checkpoints/L{n}_A{attempt}.json"
        data = json.loads(path.read_bytes())
        require(len(data["tools"]) == len(local), f"Reference changed at {n}")
        rows = [r for r in model["examples"] if r["level"] == n]
        seeds = {row["seed"] for row in rows}
        require(len(seeds) == 3, f"Missing opening at {n}")
        for seed in seeds:
            actions = [r for r in rows if r["seed"] == seed]
            require([r["tool"] for r in actions] == local and all(r["before"] - r["after"] == 1 for r in actions),
                    f"Missing local tool or wrong debit at {n} seed {seed}")
            for ref, row in zip(data["tools"], actions):
                for key in ("before", "selected", "hit", "after"):
                    verify(ref[key])
                target = ref["target_tracking"]
                if target is not None:
                    require([10-row["y"],row["x"]] == target, f"Target mismatch at {n}")
                require(ref["stock_before"] - ref["stock_after"] == 1 and ref["moves_before"] == ref["moves_after"],
                        f"Reference debit changed at {n}")
        source.append(dict(level=n, path=path.relative_to(ROOT).as_posix(), sha256=digest(path)))
    return dict(host=model["host"], cases=len(model["examples"]), sourceRecords=source,
                resultSHA256=digest(OUTPUT / "ToolExamples.json"))


def main():
    lesson, examples = reference()
    log_path = CAPTURE / "Unity.log"
    log = log_path.read_text(encoding="utf-8", errors="replace")
    require("Initialize engine version: 2022.3.62f3" in log and "CHAPTER10_TUTORIALS_OK" in log,
            "Expected a complete Unity Play Mode tutorial check.")
    require(not re.search(r"(?m)^(?:\S+Exception:|.*error CS\d+:)", log), "Error in the tutorial run")
    checks = re.findall(r"(?m)^CHAPTER10_(?:STARTERS|TUTORIAL_CARD|TOOL_PROMPTS|TOOL|VACANT|EXAMPLE|TUTORIALS)_OK .+$", log)
    require(len(checks) == 13, checks)
    require(any("levels=50 grants=2400" in s and "guardedAtlas=36 rewardOpenings=48" in s for s in checks),
            "Incomplete starter coverage")
    require(any("CARD_OK 451 locales=5" in s for s in checks), "Missing level 451 locales")
    for row in examples:
        tool = row["local"]
        require(any(f"EXAMPLE_OK level={row['level']} tool={tool} " in s and "debit=1" in s for s in checks),
                f"Missing reference target on {row['level']}")
        require(any("TOOL_OK level=" in s and f"tool={tool} " in s and "debit=1" in s for s in checks),
                f"Missing {tool} debit")
    files = [f"Tutorial451-{code}.png" for code in LOCALES]
    files += [f"Level451-{tool}.png" for tool in ("Hammer", "Axe", "Ram")]
    prompt_pixels = {}
    for name in files:
        with Image.open(CAPTURE / name) as image:
            require(image.format == "PNG" and image.size == (720, 1600), name)
            if name.startswith("Level451-"):
                bright = sum(min(image.getpixel((x,y))[:3]) >= 170 for x in range(34,686) for y in range(6,34))
                require(bright >= 80, f"{name} targeting instruction is obscured")
                prompt_pixels[name] = bright

    OUTPUT.mkdir(exist_ok=True)
    for name in files:
        shutil.copyfile(CAPTURE / name, OUTPUT / name)
    receipt = dict(engine="Unity 2022.3.62f3", host="Editor Play Mode", resolution=[720, 1600],
                   logSHA256=digest(log_path), checks=checks, sourceRecords=[lesson], toolExamples=examples,
                   additionalManagedExamples=extra_examples(),
                   promptBrightPixels=prompt_pixels, imageSHA256={name: digest(OUTPUT / name) for name in files})
    (OUTPUT / "Receipt.json").write_text(json.dumps(receipt, indent=2, ensure_ascii=False)+"\n", encoding="utf-8")
    print(f"Checked {len(files)} captures, {len(checks)} receipts and {len(examples)} source examples.")


if __name__ == "__main__":
    main()
