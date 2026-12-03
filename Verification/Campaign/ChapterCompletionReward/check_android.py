"""Exercise a dedicated signed installation. The milestone game receives ordinary Android touches."""
import argparse
import hashlib
import json
import sys
import time
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "Integrated001_100"))
import play_device as game

WORK = Path("E:/HOTR_BuildTemp/ChapterRewards366")
SERIAL = "127.0.0.1:5577"
game.ADB[2] = SERIAL
game.IDENTITIES[SERIAL] = b"ChapterRewards"
game.QUEUE = WORK / "Routes"
game.IMAGES = HERE / "Device"
game.STAGES = WORK / "DeviceStages"
RESULT = HERE / "Android.json"


def wallet():
    return game.profile()[0]


def chapter_rows(p):
    return [r for r in p["rewards"] if r["source"] == "chapter-completion"]


def assert_paid(before, after, count):
    assert after["coins"] == before["coins"] + 1000 * count
    assert all(after[key] == [v + 3 * count for v in before[key]] for key in ("starting", "tools"))
    assert all(after[key] == before[key] for key in ("completed", "currentLevel", "stars", "lives"))


def wait_for(test, limit=160):
    until = time.monotonic() + limit
    while time.monotonic() < until:
        if test():
            return
        time.sleep(.13)
    raise RuntimeError("Timed out waiting for " + test.__name__)


def start():
    game.adb("shell", "am", "start", "-n", game.PACKAGE + "/com.unity3d.player.UnityPlayerActivity")


def stop():
    game.adb("shell", "am", "force-stop", game.PACKAGE)


def take(name, frame=None):
    game.IMAGES.mkdir(exist_ok=True)
    (game.screen() if frame is None else frame).save(game.IMAGES / (name + ".webp"), "WEBP", lossless=True, method=3)

def capture_level(frame, number, label):
    name = f"L{number:03}-{label}"
    take(name, frame)
    return "Device/" + name + ".webp"


game.capture = capture_level


def green_button():
    # The only bright green control on the shaded central reward card.
    frame = np.asarray(game.screen(), dtype=int)
    region = frame[480:1140, 320:580]
    mask = (region[:, :, 1] > 100) & (region[:, :, 1] > region[:, :, 0] * 1.5) & (region[:, :, 1] > region[:, :, 2] * 1.33)
    rows = np.where(mask.sum(axis=1) > 95)[0]
    assert len(rows) > 12, "Reward Continue button missing"
    bands = np.split(rows, np.where(np.diff(rows) > 7)[0] + 1)
    button = max(bands, key=len)
    return 450, int((button[-1] + button[0]) / 2 + 480)


def record_opening(name):
    frame_dir = WORK / name
    frame_dir.mkdir(exist_ok=True)
    frames = []
    until = time.monotonic() + 2.2
    while time.monotonic() < until:
        frames.append((time.monotonic(), game.screen()))
    for i, (_, frame) in enumerate(frames):
        frame.save(frame_dir / f"{i:03}.png")
    assert len(frames) >= 3
    # Keep the on-device timings, including time to read the fully open reward.
    seq = [frame.resize((450, 800), Image.Resampling.LANCZOS) for _, frame in frames]
    durations = [max(30, int(1000 * (frames[i + 1][0] - frames[i][0]))) for i in range(len(frames) - 1)]
    game.IMAGES.mkdir(exist_ok=True)
    seq[0].save(game.IMAGES / (name + ".webp"), save_all=True, append_images=seq[1:],
                duration=durations + [1700], loop=0, quality=88, method=4)


def upgrade():
    summary = json.loads((HERE / "Build.json").read_bytes())
    apk = HERE.parents[2] / f"Release/RuStore/Builds/GoldenHeart_{summary['version']}_{summary['versionCode']}.apk"
    assert summary["versionCode"] == 366 and apk.is_file()
    stop()
    p, digest = game.profile()
    assert p["completed"] == 51 and not chapter_rows(p)
    assert b"versionCode=362 " in game.adb("shell", "dumpsys", "package", game.PACKAGE)
    game.write(WORK / "UpgradeBaseline.json", game.wallet(p))
    assert b"Success" in game.adb("install", "-r", apk)
    assert game.profile()[1] == digest, "Installation itself changed the profile"
    start()
    wait_for(lambda: len(chapter_rows(wallet())) == 1)
    record_opening("Chapter1-opening")
    after = wallet()
    assert_paid(p, after, 1)
    assert not chapter_rows(after)[0]["chapterChestSeen"]
    take("Chapter1-return")
    with Image.open(game.IMAGES / "Chapter1-return.webp") as image:
        reference = image.convert("RGB")
    stop()
    start()
    # The same, already credited receipt is still waiting for acknowledgement.
    time.sleep(3)
    def reopened():
        return game.Visuals.distance(game.screen(), reference, [(235,660,660,1040),(260,1040,640,1110)]) < 12
    wait_for(reopened)
    time.sleep(1.4)
    assert_paid(p, wallet(), 1)
    take("Chapter1-reopened")
    game.tap(*green_button())
    wait_for(lambda: chapter_rows(wallet())[0]["chapterChestSeen"])
    after = wallet()
    assert_paid(p, after, 1)
    stop()
    start()
    player = game.Play()
    player.wait(52, "AcknowledgedHome", player.v.is_home, 155)
    assert len(chapter_rows(wallet())) == 1
    assert_paid(p, wallet(), 1)
    os_version=game.adb("shell","getprop","ro.build.version.release").decode().strip()
    abi=game.adb("shell","getprop","ro.product.cpu.abi").decode().strip()
    game.write(RESULT, dict(version=summary["version"], code=366, device=f"Android {os_version} emulator ({abi}, ARM64 release APK)",
               upgrade=dict(fromBuild=362,completed=51,installationPreservedSave=True,before=game.wallet(p),
                            after=game.wallet(after),reopenedAfterForceStop=True,acknowledgedByTouch=True,
                            reenteredHomeWithoutRepeat=True)))


def prepare_99():
    result=json.loads(RESULT.read_bytes())
    assert result["upgrade"]["reenteredHomeWithoutRepeat"] and wallet()["completed"] == 51
    stop()
    game.adb("pull", game.PROFILE, WORK / "Upgraded51.json")
    # The source contains all 100 settled native clears. Roll back only the last
    # win to start the signed player at level 100 with 99 preceding win receipts.
    checkpoint = json.loads((game.WORK / "UnityFull2/NativeCheckpoint.json").read_bytes())["profile"]
    final = checkpoint["attempts"].pop()
    assert final["level"] == 100 and final["firstClear"] and final["state"] == "Won"
    assert not any(final["selected"]) and not final["toolCommands"] and not checkpoint["rewards"]
    checkpoint.update(completed=99, currentLevel=100, coins=checkpoint["coins"]-final["awardedCoins"],
                      stars=checkpoint["stars"]-final["awardedStars"])
    assert [a["level"] for a in checkpoint["attempts"] if a["state"]=="Won" and a["firstClear"]] == list(range(1,100))
    payload = json.dumps(checkpoint, ensure_ascii=False, separators=(",", ":"))
    fixture = WORK / "99-clears.json"
    game.write(fixture, dict(format=1,payload=payload,sha256=hashlib.sha256(payload.encode()).hexdigest()))
    game.adb("push", fixture, game.PROFILE)
    game.adb("push", fixture, game.PROFILE.replace("profile.json", "profile.backup.json"))
    assert wallet()["completed"] == 99
    start()
    wait_for(lambda: len(chapter_rows(wallet()))==1)
    time.sleep(2)
    game.tap(*green_button())
    wait_for(lambda: chapter_rows(wallet())[0]["chapterChestSeen"])
    game.write(WORK / "Before100.json", game.wallet(wallet()))


def play_100():
    player=game.Play()
    rec={"level":100,"inputs":[]}
    a,before=player.enter(100,rec)
    assert before["completed"]==99 and len(chapter_rows(before))==1
    rec.update(seed=a["seed"],levelHash=a["config"])
    route=player.route(100,a,False,rec)
    player.wait(100,"Opening",lambda f:player.board_seen(f,route,route["openingColors"],route["budget"]),60)
    for step in range(len(route["moves"])):
        player.perform(100,route,step,rec)
        game.write(WORK/"Level100Inputs.json",rec)
    settled=wallet()
    assert settled["completed"]==100 and len(chapter_rows(settled))==1
    assert settled["attempts"][-1]["state"]=="Won" and settled["coins"]==before["coins"]+50
    assert settled["starting"]==before["starting"] and settled["tools"]==before["tools"]
    time.sleep(2)
    take("Level100-final-collections")
    deadline=time.monotonic()+150
    while len(chapter_rows(wallet()))==1:
        assert time.monotonic()<deadline,"Chapter 2 did not return Home"
        if not game.in_game():
            game.dismiss_terminal_ad()
        else:
            frame=np.asarray(game.screen(),dtype=int)[1390:1510,320:580]
            green=(frame[:,:,1]>frame[:,:,0]*1.35)&(frame[:,:,1]>frame[:,:,2]*1.3)
            if green.sum()>2000:
                game.adb("shell","input","keyevent","KEYCODE_BACK")
        time.sleep(.20)
    record_opening("Chapter2-opening")
    take("Chapter2-return")
    presented=wallet()
    assert_paid(settled,presented,1)
    assert not chapter_rows(presented)[-1]["chapterChestSeen"]
    game.tap(*green_button())
    wait_for(lambda: chapter_rows(wallet())[-1]["chapterChestSeen"])
    notice=Image.open(game.HERE/"Final362/Late/Images/L100-ReopenedFrontier.webp").convert("RGB")
    def frontier(frame):
        return player.v.distance(frame,notice,[(250,441,650,533),(230,679,670,829),(310,1038,590,1106)])<18
    take("Level100-frontier",player.wait(100,"Frontier",frontier,24))
    game.adb("shell","input","keyevent","KEYCODE_BACK")
    player.wait(100,"CompletedHome",player.v.is_home,24)
    assert_paid(settled,wallet(),1)
    result=json.loads(RESULT.read_bytes())
    result["level100"]=dict(prerequisite="99 first-clear receipts from the earlier Unity playthrough",
                            seed=rec["seed"],levelHash=rec["levelHash"],androidGestures=len(rec["inputs"]),
                            clearedOnDevice=True,settled=game.wallet(settled),after=game.wallet(wallet()),
                            acknowledgedByTouch=True,frontierAfterChest=True)
    game.write(RESULT,result)

def legacy_100():
    result=json.loads(RESULT.read_bytes())
    assert result["level100"]["frontierAfterChest"] and len(chapter_rows(wallet()))==2
    stop()
    game.adb("pull",game.PROFILE,WORK/"Played100.json")
    previous=json.loads((game.WORK/"UnityFull2/NativeCheckpoint.json").read_bytes())["profile"]
    assert previous["completed"]==100 and not chapter_rows(previous)
    payload=json.dumps(previous,ensure_ascii=False,separators=(",",":"))
    fixture=WORK/"100-clears.json"
    game.write(fixture,dict(format=1,payload=payload,sha256=hashlib.sha256(payload.encode()).hexdigest()))
    game.adb("push",fixture,game.PROFILE)
    game.adb("push",fixture,game.PROFILE.replace("profile.json","profile.backup.json"))
    start()
    wait_for(lambda:len(chapter_rows(wallet()))==1)
    time.sleep(2)
    assert_paid(previous,wallet(),1)
    assert chapter_rows(wallet())[0]["key"]=="chapter-completion/1"
    game.tap(*green_button())
    wait_for(lambda:len(chapter_rows(wallet()))==2)
    time.sleep(2)
    after=wallet()
    assert_paid(previous,after,2)
    assert [(r["key"],r["chapterChestSeen"]) for r in chapter_rows(after)]==[
        ("chapter-completion/1",True),("chapter-completion/2",False)]
    take("Legacy100-second-chest")
    result["legacy100"]=dict(before=game.wallet(previous),after=game.wallet(after),
                             chaptersInOrder=[1,2],secondChestLeftOpenForReview=True)
    game.write(RESULT,result)


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("case",choices=("upgrade","prepare99","play100","legacy100"))
    args=parser.parse_args()
    game.identity()
    {"upgrade":upgrade,"prepare99":prepare_99,"play100":play_100,"legacy100":legacy_100}[args.case]()
