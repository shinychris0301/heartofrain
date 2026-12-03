"""Play the three free-tool lessons on the isolated Android review emulator."""
import argparse
import hashlib
import json
from pathlib import Path
from statistics import median
import sys
import time

from PIL import Image, ImageStat

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORK = Path("E:/HOTR_BuildTemp/BoosterSpotlights364")
sys.path.insert(0, str(HERE.parent / "Integrated001_100"))
import play_device as game

TOOLS = {17: 2, 22: 1, 29: 3}
OUTSIDE = {17: (3, 6), 22: (3, 5), 29: (1, 4)}
TARGETS = {17: [(0, 7), (8, 7)], 22: [(4, 10), (4, 2)]}
visuals = game.Visuals(game.WORK)


def save(frame, path):
    frame.save(path, "WEBP", lossless=True, method=2)


def tap(x, y):
    game.tap(x, y)
    time.sleep(.65)


def wait(check, label, seconds=100):
    deadline = time.monotonic() + seconds
    while time.monotonic() < deadline:
        frame = game.screen()
        if check(frame):
            return frame
        time.sleep(.4)
    save(frame, WORK / "Unexpected.webp")
    raise RuntimeError(label)


def start_level(level):
    fixture = WORK / "Profiles" / str(level) / "profile.json"
    envelope = json.loads(fixture.read_bytes())
    assert hashlib.sha256(envelope["payload"].encode()).hexdigest() == envelope["sha256"]
    profile = json.loads(envelope["payload"])
    assert profile["completed"] == level - 1 and len(profile["attempts"]) == level - 1 and profile["tools"] == [0]*4
    assert game.adb("shell", "getprop", "ro.product.model").strip() == b"BoosterLessons"
    game.adb("shell", "am", "force-stop", game.PACKAGE)
    stage = "/data/local/tmp/BoosterSpotlightQA.json"
    game.adb("push", fixture, stage)
    for name in ("profile.json", "profile.backup.json"):
        destination = game.PROFILE.rsplit("/", 1)[0] + "/" + name
        game.adb("shell", "cat " + stage + " > " + destination)
    saved, _ = game.profile()
    assert saved == profile
    game.adb("shell", "am", "start", "-n", game.PACKAGE + "/com.unity3d.player.UnityPlayerActivity")
    wait(visuals.is_home, "Home")
    tap(450, 1248)
    wait(visuals.is_preview, "Level preview")


def aim(level, data, directory, prefix):
    tap(450, 1264)
    wait(lambda frame: visuals.moves(frame) == data["movesProposal"], "Opening board")
    time.sleep(1)
    position = (111 + 175*TOOLS[level], 1476)
    tap(*position)
    if level != 29:
        save(game.screen(), directory / (prefix + "-Explain.webp"))
        tap(*position)
    time.sleep(.65)
    frame = game.screen()
    assert visuals.moves(frame) == data["movesProposal"]
    save(frame, directory / (prefix + "-Aim.webp"))
    return frame


def brightness(frame, data):
    gray = frame.convert("L")
    values = {}
    for cell in data["activeCells"]:
        xy = cell["x"], cell["y"]
        x, y = game.point(data["columns"], data["rows"], *xy)
        values[xy] = ImageStat.Stat(gray.crop((x-14, y-14, x+14, y+14))).mean[0]
    return values


def board_tap(data, cell):
    tap(*game.point(data["columns"], data["rows"], *cell))


def lose_and_retry(before):
    tap(815, 1476)
    tap(798, 1047)
    tap(449, 1128)
    wait(visuals.is_preview, "Try Again after confirming exit")
    lost, _ = game.profile()
    assert lost["attempts"][-1]["state"] == "Lost" and lost["lives"] == before["lives"] - 1
    assert before["tools"] == lost["tools"] and before["completed"] == lost["completed"]


def play(level, baseline):
    data = json.loads((ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L{level:03}.json").read_bytes())
    start_level(level)
    rows = []
    directory = WORK / "Before" if baseline else HERE
    directory.mkdir(exist_ok=True)
    for retry in range(1 if baseline else 2):
        prefix = f"L{level:03}-" + ("Retry" if retry else "First")
        aimed = aim(level, data, directory, prefix)
        if baseline:
            break
        first = brightness(aimed, data)
        before, _ = game.profile()
        assert before["attempts"][-1]["level"] == level and before["attempts"][-1]["state"] == "Started"
        assert before["tools"] == [0]*4 and not before["attempts"][-1].get("toolCommands")
        wrong = [OUTSIDE[level]] + ([(4, 0)] if level == 22 else [])
        for cell in wrong:
            board_tap(data, cell)
            frame = game.screen()
            after_wrong, _ = game.profile()
            assert visuals.moves(frame) == data["movesProposal"] and game.wallet(before) == game.wallet(after_wrong)
            assert not after_wrong["attempts"][-1].get("toolCommands")
            measured = brightness(frame, data)
            assert median(abs(measured[c] - first[c]) for c in first) < 3
        target = TARGETS[level][retry] if level in TARGETS else None
        if target:
            board_tap(data, target)
        else:
            tap(450, 800)
        def restored(frame):
            if visuals.moves(frame) != data["movesProposal"]:
                return False
            light = brightness(frame, data)
            return median(light[c] / max(1, first[c]) for c in first) > 2.1
        wait(restored, "Free action releases the board")
        time.sleep(1.75)
        normal = game.screen()
        assert restored(normal)
        if not retry:
            save(normal, directory / (prefix + "-Used.webp"))
        after, _ = game.profile()
        assert game.wallet(before) == game.wallet(after) and not after["attempts"][-1].get("toolCommands")
        light = brightness(normal, data)
        rows.append(dict(visit="retry" if retry else "first", seed=after["attempts"][-1]["seed"],
                         wrongTiles=wrong, accepted=target or "Shuffle", moves=visuals.moves(normal),
                         owned=after["tools"][TOOLS[level]], lives=after["lives"],
                         medianBoardBrightnessAfterUse=round(median(light[c]/max(first[c],1) for c in first), 2)))
        if level == 29:
            colors = [-1] * (data["columns"] * data["rows"])
            for tile in data["initialTiles"]:
                colors[tile["x"] + tile["y"] * data["columns"]] = tile["color"]
            same, read = game.matching_colors(normal, data["columns"], data["rows"], colors)
            assert read >= 20 and read - same >= 5, "The Atlas must visibly rearrange the opening gems"
            rows[-1]["changedGemColors"] = read - same
            rows[-1]["readableGemColors"] = read
        if not retry:
            lose_and_retry(after)
    if not baseline:
        assert rows[0]["seed"] != rows[1]["seed"] and rows[0]["lives"] == rows[1]["lives"]+1
    return rows


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--baseline", action="store_true")
    parser.add_argument("--ready", type=int, choices=TOOLS)
    args = parser.parse_args()
    game.ADB[2] = "127.0.0.1:5573"
    game.IDENTITIES[game.ADB[2]] = b"BoosterLessons"
    game.identity()
    build = json.loads(((HERE.parent/"HammerTarget012" if args.baseline else HERE)/"Build.json").read_bytes())
    remote = game.adb("shell","pm","path",game.PACKAGE).decode().strip().removeprefix("package:")
    assert game.adb("shell","sha256sum",remote).decode().split()[0] == build["sha256"]
    if args.ready:
        start_level(args.ready)
        definition = json.loads((ROOT / f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L{args.ready:03}.json").read_bytes())
        aim(args.ready,definition,WORK,"Manual")
    else:
        report = dict(versionCode=build["versionCode"],sha256=build["sha256"],
                      device="Android " + game.adb("shell","getprop","ro.build.version.release").decode().strip() + " emulator",levels={})
        for level in TOOLS:
            report["levels"][level] = play(level,args.baseline)
            print(level,report["levels"][level],flush=True)
        if not args.baseline:
            report["status"] = "PASS"
            game.write(HERE / "Android.json", report)
