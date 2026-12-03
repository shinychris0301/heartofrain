"""Press Start during the signed campaign's chest opening and revisit the story after level 100."""
import argparse
import json
import time

import play_release as release

game = release.game
timing = release.finale.timing


def check_start_lock(root, level):
    stage = root / "Stages" / f"L{level:03}.json"
    report = root / f"StartLock{level:03}.json"
    if report.exists():
        return
    while not stage.is_file():
        time.sleep(2)
    # A win receipt is written before the story starts, and the chest is credited on Home.
    settled = None
    while True:
        profile, _ = game.profile()
        reward = timing.chest(profile, level // 50)
        if reward:
            assert settled and not reward["chapterChestSeen"]
            break
        if profile["completed"] == level:
            settled = profile
        time.sleep(.12 if settled else .65)
    started = time.monotonic()
    attempts = settled["attempts"]
    presses = []
    for offset in (0, .48, .96, 1.5, 2.0):
        time.sleep(max(0, started + offset - time.monotonic()))
        p, _ = game.profile()
        if timing.chest(p, level // 50)["chapterChestSeen"]:
            break
        assert p["attempts"] == attempts
        game.tap(*timing.START)
        presses.append(round(time.monotonic() - started, 3))
    assert len(presses) >= 2, "The test missed the active chest"
    while True:
        p, _ = game.profile()
        if timing.chest(p, level // 50)["chapterChestSeen"]:
            break
        assert time.monotonic() - started < 30
        time.sleep(.07)
    assert p["attempts"] == attempts and p["coins"] == settled["coins"] + 1000
    assert all(p[k] == [x + 3 for x in settled[k]] for k in ("starting", "tools"))
    game.write(report, dict(level=level, attempts=len(attempts), coinsBefore=settled["coins"],
        coinsAfter=p["coins"], pressSeconds=presses, elapsedSeconds=round(time.monotonic()-started, 3),
        noNewAttemptDuringReward=True))


def revisit_story(root):
    while True:
        stage = root / "Stages/L100.json"
        if stage.is_file() and json.loads(stage.read_bytes()).get("frontierRepeatedWithoutGrant"):
            break
        time.sleep(2)
    game.IMAGES = root / "Journey"
    game.IMAGES.mkdir(exist_ok=True)
    build = json.loads(release.BUILD.read_bytes())
    release.finale.journey(build["version"], release.CODE, root / "Journey.json")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("player", choices=("fresh", "returning"))
    args = parser.parse_args()
    root = release.HERE
    if args.player == "returning":
        root = root / "Returning"
        game.ADB[2] = "emulator-5584"
        game.IDENTITIES[game.ADB[2]] = b"ReleaseFeatures371"
    installed = root / ("Installed.json" if args.player == "returning" else "Fresh.json")
    while not installed.is_file():
        time.sleep(2)
    game.identity()
    assert release.installed_hash() == json.loads(release.BUILD.read_bytes())["sha256"]
    levels = (50, 100) if args.player == "fresh" else (100,)
    for level in levels:
        check_start_lock(root, level)
    if args.player == "returning" or release.CODE==372:
        revisit_story(root)
