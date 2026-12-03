"""Verify Chapter 2's story and artwork through the signed Android app on the dedicated QA emulator."""
import argparse
import hashlib
import json
import re
import sys
import time
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "ChapterRewardTiming"))
import check_device as timing

game = timing.game
game.ADB[2] = "127.0.0.1:5581"
game.IDENTITIES[game.ADB[2]] = b"ChapterFinale"
WORK = Path("E:/HOTR_BuildTemp/ChapterTwoFinale368")
timing.HERE = HERE
timing.REPORT = HERE / "Android.json"
timing.WORK = WORK
game.QUEUE = WORK / "Routes"
game.STAGES = WORK / "Stages"
game.IMAGES = HERE / "Device"
ASSETS = HERE.parents[2] / "Unity/Assets/HeartOfTheRain"
PAINTINGS = {
    "courtyard": ASSETS / "App/Journey/Art/Chapter02_GoldenHeart.png",
    "canal": ASSETS / "Resources/GoldenHeart/ChapterIllustrations/Chapter003.jpg",
}


def sample(frame):
    # Clear of Home controls, the finale plaque and its dialogue panel on a 900 × 1600 display.
    small = frame.convert("RGB").resize((180,320), Image.Resampling.LANCZOS)
    return np.asarray(small.crop((40,70,140,195))).ravel()


def art_scores(frame):
    pixels = sample(frame)
    result = {}
    for name, path in PAINTINGS.items():
        with Image.open(path) as source:
            result[name] = round(float(np.corrcoef(pixels,sample(source))[0,1]),4)
    return result


def home_art(name):
    controls = game.Play()
    frame = controls.wait(100, name, controls.v.is_home, 140)
    timing.capture(name, frame)
    return art_scores(frame)


def baseline(fixture=None):
    if fixture:
        saved = json.loads(fixture.read_bytes())
        assert hashlib.sha256(saved["payload"].encode()).hexdigest() == saved["sha256"]
        profile = json.loads(saved["payload"])
        assert profile["completed"] == 100 and all(timing.chest(profile,c)["chapterChestSeen"] for c in (1,2))
        timing.stop()
        game.adb("pull",game.PROFILE,WORK/"OriginalCloneProfile.json")
        timing.install("0.9.178",367)
        game.adb("push",fixture,game.PROFILE)
        game.adb("push",fixture,game.PROFILE.replace("profile.json","profile.backup.json"))
        assert game.profile()[0] == profile
    assert b"versionCode=367 " in game.adb("shell","dumpsys","package",game.PACKAGE)
    timing.stop()
    before = timing.player()
    assert before["completed"] == 100 and timing.chest(before,2)["chapterChestSeen"]
    timing.start()
    scores = home_art("367-Home")
    assert scores["courtyard"] > .95
    timing.save("previousBuild", dict(versionCode=367, completed=100, homeArt=scores))


def upgrade():
    package = game.adb("shell","dumpsys","package",game.PACKAGE)
    previous_code = int(re.search(rb"versionCode=(\d+)",package).group(1))
    assert previous_code in (367,369)
    timing.stop()
    before, checksum = game.profile()
    assert before["completed"] == 100 and len(before["rewards"]) == 2
    timing.install("0.9.181",370)
    assert game.profile()[1] == checksum
    timing.start()
    scores = home_art("370-HomeAfterUpgrade")
    assert scores["canal"] > .95
    after = timing.player()
    assert game.wallet(before) == game.wallet(after)
    assert before["rewards"] == after["rewards"] and before["attempts"] == after["attempts"]
    build = json.loads((HERE/"Build.json").read_bytes())
    installed = game.adb("shell","pm","path",game.PACKAGE).decode().strip().removeprefix("package:")
    assert game.adb("shell","sha256sum",installed).decode().split()[0] == build["sha256"]
    timing.save("upgrade", dict(previousVersionCode=previous_code, versionCode=370, installedSHA256=build["sha256"], completed=100,
        homeArt=scores, coins=after["coins"], preservedRewards=len(after["rewards"]),
        preservedAttempts=len(after["attempts"]), android=game.adb("shell","getprop","ro.build.version.release").decode().strip()))


def title_pixels(frame):
    # Central part of the title row inside the blue plaque, clear of its gold rim and subtitle.
    region = np.asarray(frame.convert("RGB"))[72:121,230:670]
    return int((region.min(axis=2)>185).sum())


def watch_story(settled):
    deadline = time.monotonic()+65
    first = None
    while time.monotonic()<deadline:
        frame = game.screen()
        scores = art_scores(frame)
        if first is None and scores["courtyard"]>.78:
            assert title_pixels(frame)>300, "The Chapter 2 completion heading did not render"
            first = scores
            timing.capture("L100-Courtyard", frame)
        if scores["canal"]>.78:
            timing.capture("L100-CanalStory", frame)
            assert not timing.chest(timing.player(),2)
            break
    else:
        raise AssertionError("The Chapter 3 canal was not revealed during the finale")
    assert first is not None, "The Chapter 2 courtyard did not appear before the canal"
    time.sleep(5)
    frame = game.screen()
    final = art_scores(frame)
    assert final["canal"]>.78 and timing.player()["attempts"] == settled["attempts"]
    assert title_pixels(frame)>300, "The chapter completion heading disappeared on the canal scene"
    # The finale holds on Continue. Tap its painted green button inside the dialogue card.
    pixels = np.asarray(frame.convert("RGB"),dtype=int)[1360:1580,425:475]
    green = (pixels[:,:,1] > pixels[:,:,0]*1.35) & (pixels[:,:,1] > pixels[:,:,2]*1.3)
    rows = np.flatnonzero(green.sum(axis=1)>25)
    assert len(rows)>20, "Missing Continue button on the completed finale"
    game.tap(450,1360+int(np.median(rows)))
    return dict(opening=first, chapter3=final, visibleHeadingPixels=title_pixels(frame))


def play():
    assert b"versionCode=370 " in game.adb("shell","dumpsys","package",game.PACKAGE)
    timing.prepare_boundary(100)
    controls = game.Play()
    evidence = {"level":100, "inputs":[]}
    active,before = controls.enter(100,evidence)
    route = controls.route(100,active,False,evidence)
    controls.wait(100,"Board",lambda frame:controls.board_seen(frame,route,route["openingColors"],route["budget"]),60)
    recording = None
    try:
        for step in range(len(route["moves"])):
            if step == len(route["moves"])-1:
                recording = timing.begin_recording(100)
            controls.perform(100,route,step,evidence)
            game.write(WORK/"Level100Inputs.json",evidence)
        settled = timing.player()
        assert settled["attempts"][-1]["firstClear"] and settled["completed"]==100
        assert settled["coins"]==before["coins"]+50 and not timing.chest(settled,2)
        story = watch_story(settled)
        ad_seen = timing.return_from_celebration(100)
        reward = timing.exercise_start(100,settled,controls.v)
        game.adb("shell","input","keyevent","KEYCODE_BACK")
        home = home_art("L100-Chapter3Home")
        assert home["canal"]>.95
        game.tap(*timing.START)
        template = Image.open(game.IMAGES/"L100-Frontier.webp").convert("RGB")
        controls.wait(101,"Gated",lambda f:controls.v.distance(f,template,[(250,441,650,533),(230,679,670,829)])<15,15)
        assert len(timing.player()["attempts"]) == len(settled["attempts"])
        timing.save("firstClear", dict(seed=active["seed"], gestures=len(route["moves"]), story=story,
            homeArt=home, interstitialShown=ad_seen, level101Gated=True, reward=reward))
    finally:
        timing.finish_recording(recording,100)


def reader_score(frame, painting):
    # The full-screen reader crops the painting vertically as its text panel changes height.
    image = np.asarray(frame.convert("RGB").resize((180,320)))
    detail = image[14:70:2,26:148:2].ravel()
    with Image.open(PAINTINGS[painting]) as source:
        reference = np.asarray(source.convert("RGB").resize((180,320)))
    return max(float(np.corrcoef(detail,reference[y:y+56:2,26:148:2].ravel())[0,1]) for y in range(260))


def read_button_y(frame, estimate):
    # Sample both sides of the word Read so the white lettering cannot split one button into two bands.
    pixels = np.asarray(frame.convert("RGB"),dtype=int)[240:1350,np.r_[310:340,560:590]]
    green = (pixels[:,:,1]>pixels[:,:,0]*1.4) & (pixels[:,:,1]>pixels[:,:,2]*1.35) & (pixels[:,:,1]>60)
    rows = np.flatnonzero(green.sum(axis=1)>50)+240
    bands = [band for band in np.split(rows,np.flatnonzero(np.diff(rows)>1)+1) if len(band)>28]
    return int(np.median(min(bands,key=lambda band:abs(np.median(band)-estimate))))


def journey(version="0.9.181", code=370, report=None):
    timing.stop()
    before,checksum = game.profile()
    assert before["completed"]==100 and timing.chest(before,2)["chapterChestSeen"]
    if f"versionCode={code} ".encode() not in game.adb("shell","dumpsys","package",game.PACKAGE):
        timing.install(version,code)
        assert game.profile()[1]==checksum
    timing.start()
    assert home_art("Journey-Home")["canal"]>.95
    controls = game.Play()

    def screen_after_tap(x,y):
        game.tap(x,y)
        time.sleep(1.1)
        return game.screen()

    def read(frame, painting, label):
        score = reader_score(frame,painting)
        assert score>.85, label+" must display the correct painting"
        timing.capture(label,frame)
        return round(score,4)

    archive = screen_after_tap(77,1490)
    timing.capture("Journey-Archive",archive)
    opening = read(screen_after_tap(450,read_button_y(archive,980)), "canal","Journey-Chapter3")
    ending = read(screen_after_tap(635,1493), "canal","Journey-Chapter3Ending")
    game.adb("shell","input","keyevent","KEYCODE_BACK")
    time.sleep(.65)
    game.adb("shell","input","swipe",450,1260,450,520,580)
    time.sleep(1)
    # Wait for inertial scrolling to finish before touching the Chapter 2 card.
    last_y = None
    for _ in range(12):
        button_y = read_button_y(game.screen(),790)
        if last_y is not None and abs(button_y-last_y)<=3:
            break
        last_y = button_y
        time.sleep(.25)
    else:
        raise AssertionError("The Journey archive did not settle after scrolling")
    read(screen_after_tap(450,button_y), "courtyard","Journey-Chapter2")
    page = screen_after_tap(635,1493)
    read(page,"courtyard","Journey-ReplayButton")
    game.tap(450,1365)
    time.sleep(6.5)
    replay = controls.wait(100,"Replay",lambda f:art_scores(f)["canal"]>.78 and title_pixels(f)>300,20)
    timing.capture("Journey-ReplayingFinale",replay)
    game.adb("shell","input","keyevent","KEYCODE_BACK")
    read(controls.wait(100,"BackToReader",lambda f:reader_score(f,"courtyard")>.85,20),
         "courtyard","Journey-AfterReplay")
    game.adb("shell","input","keyevent","KEYCODE_BACK")
    time.sleep(.7)
    game.adb("shell","input","keyevent","KEYCODE_BACK")
    assert home_art("Journey-HomeAfterReplay")["canal"]>.95
    after = timing.player()
    assert game.wallet(before)==game.wallet(after) and before["attempts"]==after["attempts"] and before["rewards"]==after["rewards"]
    # This run can share wall-clock time with the fresh level 100 playtest on a second emulator.
    game.write(report or HERE/"JourneyAndroid.json",dict(versionCode=code, chapter3Opening=opening, chapter3Ending=ending,
        replayTitlePixels=title_pixels(replay), coins=after["coins"], unchangedRewards=len(after["rewards"]),
        unchangedAttempts=len(after["attempts"])))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("case", choices=("baseline","upgrade","play","journey"))
    parser.add_argument("--completed-save",type=Path)
    args = parser.parse_args()
    WORK.mkdir(parents=True,exist_ok=True)
    if args.case=="journey":
        game.ADB[2]="127.0.0.1:5579"
    game.identity()
    if args.case=="baseline":
        baseline(args.completed_save)
    else:
        {"upgrade":upgrade,"play":play,"journey":journey}[args.case]()
