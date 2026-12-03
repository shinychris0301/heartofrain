"""Verify all 27 catalog entries against the published native and Android evidence and build the level index."""
import argparse
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
DRAFT = HERE.parent
ROOT = DRAFT.parents[2]
LATE = DRAFT / "ReferenceReview073_100"


def read(path):
    return json.loads(path.read_bytes())


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def build(unity_only=False):
    levels = range(74, 101)
    visuals = {row["level"]: row for row in read(HERE / "VisualAudit.json")["levels"]}
    frames = {row["level"]: row for row in read(LATE / "CaptureReport.json")["levels"]}
    photos = {row["level"]: row for row in read(LATE / "SourceAudit.json")["levels"]}
    native = read(HERE / "GameplayResults.json")
    model = {(row["level"], row["seed"]): row for row in native["routes"]}
    assert native["status"] == "PASS"
    assert len(model) == len(native["routes"]) == 81
    assert set(visuals) == set(levels)
    if not unity_only:
        android = read(HERE / "Android/DeviceResults.json")
        touches = read(HERE / "Android/TouchRecords.json")
        device = {row["level"]: row for row in android["levels"]}
        assert android["status"] == "PASS" and set(device) == set(levels)
    captured = read(HERE / "VisualEvidence.json")
    for row in [captured["graphicsManifest"], captured["nativeReport"], *captured["prelevelsAndIntroductions"]]:
        assert digest(ROOT / row["path"]) == row["sha256"]
    labels = {"rainlight": "lights", "egg": "eggs", "crate": "crates", "syrupbottle": "bottles",
              "camera": "Cameras", "violet": "grass beds", "ghost": "Spirits", "millcart": "Turtles",
              "ironseal": "Knights", "emerald": "emeralds", "pumpkin": "Pumpkins", "sword": "swords",
              "laser": "lasers", "coin": "coins"}
    mobile_note = "" if unity_only else " The Android column shows OS touches in the installed QA player on the opening seed."
    lines = ["# Levels 74–100", "",
             "Each level links to the authored opening on the real Unity GameplayScreen. Clear lengths show the moves used on the opening seed and the two configured retries." + mobile_note + " [Review and adjustments](README.md)", "",
             "| Level and Unity opening | Objectives shown before play and on the HUD | Moves allowed | Unity clear lengths |" + ("" if unity_only else " Android touches to win |"),
             "| --- | --- | ---: | --- |" + ("" if unity_only else " ---: |")]
    for n in levels:
        live = ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L{n:03}.json"
        level = read(live)
        sha = digest(live)
        image, ui = frames[n], visuals[n]
        assert sha == photos[n]["definitionSHA256"] == image["definitionSHA256"] == digest(DRAFT / live.name)
        assert digest(DRAFT / "Screenshots" / f"Level{n}.png") == image["imageSHA256"] == ui["openingImageSHA256"]
        assert ui["openingFingerprint"] == image["openingFingerprint"]
        assert [(g["family"], g["count"]) for g in level["goals"]] == [(g["family"], g["count"]) for g in ui["goals"]]
        assert all(g["hud"] == g["prelevel"] for g in ui["goals"])
        assert ui["portraitGoalSlots"] == ui["landscapeGoalSlots"] == len(level["goals"])
        seeds = [level["tileSeed"], *level["retryOpeningSeeds"]]
        attempts = [model[n, seed] for seed in seeds]
        assert len(attempts) == 3 and all(r["won"] and r["definitionSHA256"] == sha and r["moves"] <= r["budget"] for r in attempts)
        device_cell = ""
        if not unity_only:
            phone = device[n]
            assert phone["openingFingerprint"] == image["openingFingerprint"] and phone["sourceSHA256"] == sha
            assert phone["allGoalsCleared"] and phone["moves"] == attempts[0]["moves"]
            actions = touches[str(n)]
            assert len(actions) == phone["moves"] + 1 and actions[-1]["fingerprint"] == phone["terminalFingerprint"]
            assert actions[-1]["status"] == "Won" and actions[-1]["remainingGoals"] == 0
            device_cell = f" {phone['moves']} |"
        labels["floor"] = "soil cells" if level.get("soilMode") else "rainwater cells"
        goals = []
        for goal in level["goals"]:
            count = goal["count"]
            label = labels[goal["family"]]
            goals.append(f"{count} {label.removesuffix('s') if count == 1 else label}")
        clear = " / ".join(str(r["moves"]) for r in attempts)
        lines.append(f"| [{n} · {level['name']}](../Screenshots/Level{n}.png) | {', '.join(goals)} | {level['movesProposal']} | {clear} |" + device_cell)
    (HERE / "Levels.md").write_text("\n".join(lines) + "\n", encoding="utf8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity-only", action="store_true")
    build(parser.parse_args().unity_only)
