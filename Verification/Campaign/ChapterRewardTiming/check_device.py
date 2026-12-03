"""Play the signed chapter transition on the isolated ChapterTiming emulator."""
import argparse
import hashlib
import json
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "Integrated001_100"))
import play_device as game

WORK = Path("E:/HOTR_BuildTemp/ChapterRewardTiming367")
game.ADB[2] = "127.0.0.1:5579"
game.IDENTITIES[game.ADB[2]] = b"ChapterTiming"
game.QUEUE = WORK / "Routes"
game.IMAGES = HERE / "Device"
game.STAGES = WORK / "Stages"
REPORT = HERE / "Android.json"
START = (450,1248)


def capture(name, frame=None):
    game.IMAGES.mkdir(exist_ok=True)
    (frame if frame is not None else game.screen()).save(game.IMAGES / (name+".webp"), "WEBP", quality=94, method=3)
    return "Device/"+name+".webp"


game.capture = lambda frame,level,label: capture(f"L{level:03}-{label}",frame)


def save(key,value):
    data=json.loads(REPORT.read_bytes()) if REPORT.exists() else {}
    data[key]=value
    game.write(REPORT,data)


def player():
    return game.profile()[0]


def chest(p,chapter):
    return next((r for r in p["rewards"] if r["key"]==f"chapter-completion/{chapter}"),None)


def wait(test,seconds,description):
    limit=time.monotonic()+seconds
    while time.monotonic()<limit:
        if test():return
        time.sleep(.12)
    capture("Unexpected-"+description)
    raise AssertionError(description)


def start():
    game.adb("shell","am","start","-n",game.PACKAGE+"/com.unity3d.player.UnityPlayerActivity")


def stop():
    game.adb("shell","am","force-stop",game.PACKAGE)


def install(version,code):
    apk=HERE.parents[2]/f"Release/RuStore/Builds/GoldenHeart_{version}_{code}.apk"
    assert b"Success" in game.adb("install","-r",apk)
    assert f"versionCode={code} ".encode() in game.adb("shell","dumpsys","package",game.PACKAGE)


def verify_installed_build():
    build = json.loads((HERE/"Build.json").read_bytes())
    installed = game.adb("shell","pm","path",game.PACKAGE).decode().strip().removeprefix("package:")
    digest = game.adb("shell","sha256sum",installed).decode().split()[0]
    assert digest == build["sha256"]
    save("installed367", dict(versionCode=build["versionCode"], apkSHA256=digest,
         android=game.adb("shell","getprop","ro.build.version.release").decode().strip(),
         apiLevel=int(game.adb("shell","getprop","ro.build.version.sdk")), device="QA emulator"))


def baseline():
    stop()
    initial,digest=game.profile()
    assert initial["completed"]==51 and not chest(initial,1)
    game.adb("pull",game.PROFILE,WORK/"Original51.json")
    install("0.9.177",366)
    assert game.profile()[1]==digest
    start()
    wait(lambda:chest(player(),1),130,"baseline-credit")
    time.sleep(6)
    paid=player()
    assert not chest(paid,1)["chapterChestSeen"]
    assert paid["coins"]==initial["coins"]+1000 and paid["attempts"]==initial["attempts"]
    capture("366-still-waiting")
    save("baseline366",dict(closedAfterSixSeconds=False,level=52,coins=paid["coins"],attempts=len(paid["attempts"])))


def upgrade():
    stop()
    original,digest=game.profile()
    assert original["completed"]==51 and not chest(original,1)["chapterChestSeen"]
    install("0.9.178",367)
    assert game.profile()[1]==digest
    start()
    wait(lambda:chest(player(),1)["chapterChestSeen"],150,"upgrade-auto-finish")
    game.Play().wait(52,"RecoveredHome",game.Visuals(game.WORK).is_home,25)
    after=player()
    assert game.wallet(original)==game.wallet(after) and original["attempts"]==after["attempts"]
    capture("367-recovered-home")
    save("upgrade367",dict(alreadyPaidChestFinishedAutomatically=True,additionalCoins=0,additionalAttempts=0))
    verify_installed_build()

def prepare_boundary(level):
    stop()
    checkpoint=json.loads((game.WORK/"UnityFull2/NativeCheckpoint.json").read_bytes())["profile"]
    assert checkpoint["completed"]==100 and not checkpoint["rewards"]
    removed=[a for a in checkpoint["attempts"] if a["level"]>=level]
    assert all(not any(a["selected"]) and not a["toolCommands"] for a in removed)
    checkpoint["attempts"]=[a for a in checkpoint["attempts"] if a["level"]<level]
    assert [a["level"] for a in checkpoint["attempts"] if a["firstClear"]]==list(range(1,level))
    checkpoint.update(completed=level-1,currentLevel=level,coins=checkpoint["coins"]-sum(a["awardedCoins"] for a in removed),
                      stars=checkpoint["stars"]-sum(a["awardedStars"] for a in removed))
    payload=json.dumps(checkpoint,ensure_ascii=False,separators=(",",":"))
    path=WORK/f"Before-{level}.json"
    game.write(path,dict(format=1,payload=payload,sha256=hashlib.sha256(payload.encode()).hexdigest()))
    game.adb("push",path,game.PROFILE)
    game.adb("push",path,game.PROFILE.replace("profile.json","profile.backup.json"))
    start()
    if level==100:
        wait(lambda:(chest(player(),1) or {}).get("chapterChestSeen"),150,"prior-chapter-auto-finish")


def begin_recording(level):
    remote=f"/sdcard/ChapterTiming367-{level}.mp4"
    process=subprocess.Popen([*game.ADB,"shell","screenrecord","--size","720x1280","--bit-rate","5500000",
                              "--time-limit","165",remote],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
    return process,remote


def finish_recording(record,level):
    if not record:return
    process,remote=record
    if process.poll() is None:
        pids=subprocess.run([*game.ADB,"shell","pidof","screenrecord"],capture_output=True).stdout.split()
        for pid in pids:
            if pid.isdigit() and remote.encode() in game.adb("shell","cat","/proc/"+pid.decode()+"/cmdline"):
                game.adb("shell","kill","-2",pid.decode())
    process.wait(timeout=12)
    game.adb("pull",remote,WORK/f"Level{level}.mp4")


def foreground_activity():
    tasks = game.adb("shell", "dumpsys", "activity", "activities").decode(errors="replace")
    return next((line for line in tasks.splitlines() if "topResumedActivity=" in line), "")


def transition_frame(level):
    activity = foreground_activity()
    unity = game.PACKAGE + "/com.unity3d.player.UnityPlayerActivity" in activity
    frame = game.screen() if level == 50 or not unity else None
    return activity, unity, frame


def ad_control(frame):
    # The SDK uses both light-on-dark and dark-on-light corner controls on this device.
    gray = frame.convert("L")
    # In the white SDK strip below a video the same skip glyph can move vertically.
    strip=np.asarray(gray)[:,830:871]
    line=np.flatnonzero((strip[:,28:30]<192).all(axis=1))
    for run in np.split(line,np.flatnonzero(np.diff(line)>1)+1):
        if len(run)!=18 or run[0]<5 or run[-1]+5>=len(strip):continue
        y=int(run[0])
        if strip[y-4:y,4:37].min()<244 or strip[y+18:y+22,4:37].min()<244:continue
        ink=strip[y:y+18,12:27]<192
        if ink.sum(axis=1).tolist()==[0,3,4,6,7,9,10,12,13,13,12,10,9,7,6,4,3,0] and (strip[y:y+18,26:28]>244).all():
            return (850,y+9)
    # Some SDK creatives use a smaller grey glyph higher up in the same corner.
    for points in (
        [(844,34),(844,44),(850,39),(859,33),(859,39),(859,45)],  # skip
        [(844,34),(856,34),(850,40),(844,46),(856,46)],           # close
    ):
        ink = min(gray.crop((x-1,y-1,x+2,y+2)).getextrema()[1] for x,y in points)
        surround = max(gray.getpixel(p) for p in ((838,40),(850,27),(864,40),(850,53)))
        if ink > 100 and ink-surround > 55:
            return (850,39)
    light = np.asarray(gray.crop((812,15,884,78))) > 205
    skip = [(26,33),(32,33),(32,40),(38,33),(25,50),(39,50)]
    close = [(25,32),(25,47),(30,37),(30,42),(32,39),(40,32),(40,47)]
    if any(all(light[y,x] for y,x in points) for points in (skip,close)):
        if not any(light[y,x] for y,x in [(20,35),(20,48),(32,54),(45,39)]):
            return (852,47)
    for center_x,center_y in ((840,48),(852,47)):
        for radius in (9,7):
            diagonals = [gray.getpixel((center_x+dx,center_y+dy))
                         for dx in (-radius,0,radius) for dy in (-radius,0,radius)
                         if abs(dx)==abs(dy)]
            edges = [gray.getpixel((center_x+dx,center_y+dy))
                     for dx,dy in ((radius,0),(-radius,0),(0,radius),(0,-radius))]
            if min(diagonals)>155 and min(diagonals)-max(edges)>65:
                return (center_x,center_y)
    corner = np.asarray(gray.crop((832,22,868,58)), dtype=float)
    observed = corner < np.percentile(corner,85)-39
    for name in ("Skip","Close"):
        with Image.open(game.HERE/"Final362"/"Late"/f"Ad{name}.png") as glyph:
            reference = np.asarray(glyph.convert("L"), dtype=float)
        expected = reference < np.percentile(reference,85)-39
        overlap = (observed & expected).sum()
        if overlap >= 30 and overlap/max(1,(observed | expected).sum()) > .78:
            return (850,40)
    return None


def return_from_celebration(level):
    begun = None
    deadline = time.monotonic()+155
    ad_seen = False
    next_dismiss = time.monotonic()+10
    # An Android screenshot can take nearly two seconds to transfer. Poll the
    # durable credit independently so the opening and all early taps are observed.
    frames = ThreadPoolExecutor(max_workers=1)
    pending = frames.submit(transition_frame,level)
    try:
        while not chest(player(),level//50):
            assert time.monotonic() < deadline, "Chapter did not return Home"
            if not pending.done():
                time.sleep(.06)
                continue
            activity, unity, frame = pending.result()
            if "com.android.vending/" in activity or "com.android.chrome/" in activity:
                if foreground_activity() == activity:
                    game.adb("shell","input","keyevent","KEYCODE_BACK")
            elif not unity and game.PACKAGE+"/" in activity:
                ad_seen = True
                control = ad_control(frame)
                if control and foreground_activity() == activity:
                    game.tap(*control)
                elif time.monotonic()>next_dismiss and ("AdActivity" in activity or "Interstitial" in activity):
                    game.dismiss_terminal_ad()
                    next_dismiss=time.monotonic()+5
            elif unity and level == 50:
                pixels = np.asarray(frame,dtype=int)[1360:1550,320:580]
                green = (pixels[:,:,1]>pixels[:,:,0]*1.35) & (pixels[:,:,1]>pixels[:,:,2]*1.3)
                if green.sum()>2500:
                    if begun is None:
                        begun = time.monotonic()
                        capture("L050-Celebration",frame)
                    elif time.monotonic()-begun>6 and not chest(player(),1):
                        game.adb("shell","input","keyevent","KEYCODE_BACK")
            pending = frames.submit(transition_frame,level)
    finally:
        frames.shutdown(wait=False,cancel_futures=True)
    return ad_seen


def exercise_start(level,settled,visuals):
    chapter=level//50
    opened=time.monotonic()
    attempts=len(settled["attempts"])
    taps=[]
    captures=[]
    for offset in (0,.45,1.05,1.7,2.30):
        time.sleep(max(0,opened+offset-time.monotonic()))
        p=player()
        if chest(p,chapter)["chapterChestSeen"]:break
        assert len(p["attempts"])==attempts
        game.tap(*START)
        taps.append(round(time.monotonic()-opened,3))
        if len(taps) in (2,4):
            name = f"L{level:03}-" + ("Opening" if len(taps)==2 else "Reward")
            remote = f"/sdcard/ChapterTiming367-{name}.png"
            proc = subprocess.Popen([*game.ADB,"shell","screencap","-p",remote])
            captures.append((proc,remote,name))
    assert len(taps)>=4,"Missing taps during the opening and reading phases"
    wait(lambda:chest(player(),chapter)["chapterChestSeen"],16,"automatic-reward-finish")
    acknowledged=time.monotonic()-opened
    after=player()
    assert after["attempts"]==settled["attempts"] and after["coins"]==settled["coins"]+1000
    for name in ("starting","tools"):
        assert after[name]==[v+3 for v in settled[name]]
    for proc,remote,name in captures:
        assert proc.wait(timeout=10) == 0
        path = WORK/(name+".png")
        game.adb("pull",remote,path)
        with Image.open(path) as frame:
            capture(name,frame.convert("RGB"))
    rec=dict(earlyStartTapSeconds=taps,autoFinishSecondsAfterCreditObserved=round(acknowledged,3),
             noNewAttemptsFromEarlyTaps=True,coinsBefore=settled["coins"],coinsAfter=after["coins"])
    if level==50:
        home=game.Play().wait(51,"IdleHome",visuals.is_home,15)
        capture("L051-Start-enabled",home)
        assert not visuals.is_preview(home)
        # Give a queued early action time to arrive before sending a fresh tap.
        time.sleep(.55)
        assert visuals.is_home(game.screen()) and len(player()["attempts"])==attempts
        game.tap(*START)
        capture("L051-Fresh-tap",game.Play().wait(51,"Preview",visuals.is_preview,15))
        assert len(player()["attempts"])==attempts
        game.tap(450,1264)
        wait(lambda:player()["attempts"][-1]["level"]==51 and player()["attempts"][-1]["state"]=="Started",80,"level-51-start")
        rec["freshTapOpened51"]=True
        rec["level51Started"]=True
    else:
        template=Image.open(game.HERE/"Final362/Late/Images/L100-ReopenedFrontier.webp").convert("RGB")
        def notice(im):return visuals.distance(im,template,[(250,441,650,533),(230,679,670,829),(310,1038,590,1106)])<18
        capture("L100-Frontier",game.Play().wait(100,"FrontierAfterReward",notice,18))
        rec["frontierAfterAutoFinish"]=True
    return rec


def play(level):
    assert json.loads(REPORT.read_bytes())["upgrade367"]["alreadyPaidChestFinishedAutomatically"]
    assert b"versionCode=367 " in game.adb("shell","dumpsys","package",game.PACKAGE)
    prepare_boundary(level)
    controls=game.Play()
    rec={"level":level,"inputs":[]}
    active,before=controls.enter(level,rec)
    route=controls.route(level,active,False,rec)
    controls.wait(level,"BoardOpening",lambda f:controls.board_seen(f,route,route["openingColors"],route["budget"]),60)
    recording=None
    try:
        for step in range(len(route["moves"])):
            if step==len(route["moves"])-1:recording=begin_recording(level)
            controls.perform(level,route,step,rec)
            game.write(WORK/f"Inputs{level}.json",rec)
        settled=player()
        assert settled["completed"]==level and settled["attempts"][-1]["firstClear"] and not chest(settled,level//50)
        assert settled["coins"]==before["coins"]+50
        ad_seen=return_from_celebration(level)
        result=exercise_start(level,settled,controls.v)
        result.update(level=level,seed=active["seed"],gestures=len(route["moves"]),optionalInterstitialSeen=ad_seen)
        save(f"level{level}",result)
    finally:
        finish_recording(recording,level)


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("case",choices=("baseline","upgrade","play50","play100"))
    args=parser.parse_args()
    WORK.mkdir(exist_ok=True)
    game.identity()
    {"baseline":baseline,"upgrade":upgrade,"play50":lambda:play(50),"play100":lambda:play(100)}[args.case]()
