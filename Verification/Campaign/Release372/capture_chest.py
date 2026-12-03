"""Observe the progress-bar chest on the signed player without sending touches."""
import argparse
import io
import json
import os
import subprocess
import sys
import time
from pathlib import Path

from PIL import Image

os.environ["HOTR_CAMPAIGN_QA_BUILD"]="372"
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/"Release371"))
import play_release as release

game=release.game


def record_final_transition():
    game.identity()
    assert release.installed_hash()==json.loads(release.BUILD.read_bytes())["sha256"]
    stage=release.HERE/"Stages/L100.json"
    while not stage.is_file():
        time.sleep(2)
    while True:
        row=json.loads(stage.read_bytes())
        route=game.QUEUE/f"L100-{row['seed']}.result"
        if route.is_file() and len(row["inputs"])>=len(json.loads(route.read_bytes())["moves"])-3:
            break
        time.sleep(.5)
    assert not release.finale.timing.chest(game.profile()[0],2)
    remote="/sdcard/GoldenHeart372-Chapter2-Finale.mp4"
    process=subprocess.Popen([*game.ADB,"shell","screenrecord","--size","720x1280","--bit-rate","3200000","--time-limit","175",remote],stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
    begun=time.monotonic()
    credit=None
    while process.poll() is None:
        reward=release.finale.timing.chest(game.profile()[0],2)
        if reward and credit is None:
            credit=round(time.monotonic()-begun,3)
        if reward and reward["chapterChestSeen"]:
            time.sleep(2)
            break
        time.sleep(.22)
    release.finale.timing.WORK=release.WORK
    release.finale.timing.finish_recording((process,remote),100)
    assert credit is not None,"No chest observed inside the recording"
    game.write(release.WORK/"ChestRecordingClock.json",dict(elapsedAtFirstCredit=credit,rawRecording="Level100.mp4"))


def record(device,chapter,folder):
    game.ADB[2]=device
    game.IDENTITIES[device]={"emulator-5584":b"ReleaseFeatures371","emulator-5586":b"ReleaseTools371"}[device]
    game.identity()
    assert release.installed_hash()==json.loads(release.BUILD.read_bytes())["sha256"]
    out=release.HERE/folder
    out.mkdir(parents=True,exist_ok=True)
    required_clears=chapter*50
    # Wait for the specific save before watching its grant. The observer also
    # runs beside the level 51 catch-up case on the separate completed player.
    while True:
        p,_=game.profile()
        if required_clears-1<=p["completed"]<=required_clears and not release.finale.timing.chest(p,chapter):
            break
        time.sleep(1)
    while True:
        p,_=game.profile()
        receipt=release.finale.timing.chest(p,chapter)
        if receipt:
            assert not receipt["chapterChestSeen"] and p["completed"]==required_clears
            break
        time.sleep(.13 if p["completed"]==required_clears else .6)
    started=time.monotonic()
    captures=[]
    for i,offset in enumerate((.1,.65,1.15,1.75,2.35,3.05)):
        time.sleep(max(0,started+offset-time.monotonic()))
        delay=round(time.monotonic()-started,3)
        remote=f"/sdcard/GoldenHeart372-Chest{chapter}-{i}.png"
        process=subprocess.Popen([*game.ADB,"shell","screencap","-p",remote],stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
        captures.append((process,remote,delay))
    report=[]
    for i,(process,remote,delay) in enumerate(captures):
        _,errors=process.communicate(timeout=20)
        assert process.returncode==0,errors
        image=Image.open(io.BytesIO(game.adb("exec-out","cat",remote))).convert("RGB")
        assert image.size==(900,1600)
        path=out/f"Frame-{i}.webp"
        image.save(path,quality=94)
        report.append(dict(secondsAfterCreditObserved=delay,frame=path.name))
    after,_=game.profile()
    game.write(out/"Timing.json",dict(chapter=chapter,device=device,completed=required_clears,coinsAtCredit=p["coins"],
        coinsAfterFrames=after["coins"],frames=report))


if __name__=="__main__":
    args=argparse.ArgumentParser()
    args.add_argument("device",choices=("emulator-5584","emulator-5586"))
    args.add_argument("chapter",type=int,choices=(1,2))
    args.add_argument("folder")
    args.add_argument("--record-final",action="store_true")
    cfg=args.parse_args()
    if cfg.record_final:
        assert cfg.device==release.DEVICE and cfg.chapter==2
        record_final_transition()
    else:
        record(cfg.device,cfg.chapter,cfg.folder)
