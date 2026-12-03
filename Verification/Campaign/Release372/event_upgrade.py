"""Upgrade the signed level-82 player, claim Chapter 1 milestones and enter level 83 from the Cup."""
import json
import os
import sys
import time
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.with_name("Release371")))
os.environ["HOTR_CAMPAIGN_QA_BUILD"]="372"
import play_release as release

game = release.game
OUT = HERE / "Events"
game.IMAGES, game.STAGES = OUT / "Images", OUT / "Stages"


def count_glyphs(frame):
    # Both sides of the fraction use the same font. Compare each glyph with the goal's visible “50”.
    rgb=np.asarray(frame.convert("RGB"),dtype=int)[405:490,420:790]
    mask=(rgb[:,:,0]<75)&(rgb[:,:,1]<105)&(rgb[:,:,2]>rgb[:,:,0]+20)
    xs=np.flatnonzero(mask.sum(0)>4)
    groups=np.split(xs,np.flatnonzero(np.diff(xs)>1)+1)
    assert len(groups)==5, "Missing digits or slash on the Wellworks counter"
    def glyph(columns):
        ink=mask[:,columns]
        ys=np.flatnonzero(ink.any(1))
        return np.asarray(Image.fromarray(ink[ys[0]:ys[-1]+1]).resize((40,60)))
    return [round(float((glyph(groups[i])==glyph(groups[i+3])).mean()),3) for i in range(2)]


def wait_for_home(controls):
    return controls.wait(82,"EventHome",controls.v.is_home,160)


def upgrade():
    release.WORK.mkdir(parents=True,exist_ok=True)
    OUT.mkdir(parents=True,exist_ok=True)
    game.identity()
    build=json.loads(release.BUILD.read_bytes())
    assert build["versionCode"]==372
    old=release.WORK/"ChapterTwoBeforeUpdate.json"
    info=game.adb("shell","dumpsys","package",game.PACKAGE)
    if not old.exists():
        assert b"versionCode=371 " in info
        game.adb("shell","am","force-stop",game.PACKAGE)
        game.adb("pull",game.PROFILE,old)
        profile,digest=game.profile()
        assert profile["completed"]==82 and profile["rainCups"][-1]["state"]=="Active"
        apk=HERE.parents[2]/f"Release/RuStore/Builds/GoldenHeart_{build['version']}_372.apk"
        assert b"Success" in game.adb("install","-r",apk)
        assert game.profile()[1]==digest
        game.write(OUT/"Upgrade.json",dict(fromBuild=371,toBuild=372,completed=82,unchangedSaveSHA256=digest,
            installedSHA256=release.installed_hash(),wallet=game.wallet(profile)))
    assert release.installed_hash()==build["sha256"] and (OUT/"Upgrade.json").is_file()
    return json.loads(json.loads(old.read_bytes())["payload"])


def claim_milestones(before,controls):
    report=OUT/"Wellworks.json"
    if report.is_file():
        return
    prior=Image.open(HERE.with_name("Release371")/"Features/WellworksEligible.webp")
    def panel(frame):
        if controls.v.distance(frame,prior,[(166,120,725,226),(105,290,366,579)])>=14:
            return False
        try:
            count_glyphs(frame)
            return True
        except AssertionError:
            return False
    first=game.screen()
    if not panel(first):
        wait_for_home(controls)
        game.tap(95,660)
        first=controls.wait(82,"WellworksCounter",panel,25)
    ratios=count_glyphs(first)
    assert min(ratios)>.94 and min(count_glyphs(prior))<.86
    first.save(OUT/"WellworksAt82.webp",quality=93)
    def receipts(p):
        return [r for r in p["rewards"] if r["source"]=="wellworks"]
    assert not receipts(before)
    for _ in range(22):
        p,_=game.profile()
        if len(receipts(p))==5:
            break
        frame=np.asarray(game.screen(),dtype=int)
        column=frame[690:1344,667]
        green=(column[:,1]>95)&(column[:,1]>column[:,0]*1.65)&(column[:,1]>column[:,2]*1.65)
        ys=np.flatnonzero(green)+690
        runs=[] if not len(ys) else [b for b in np.split(ys,np.flatnonzero(np.diff(ys)>1)+1) if len(b)>19]
        if runs:
            game.tap(707,int(np.median(runs[0])))
        else:
            game.adb("shell","input","swipe",460,1240,460,720,410)
        time.sleep(.85)
    p,_=game.profile()
    assert sorted(int(r["key"].rsplit("/",1)[-1]) for r in receipts(p))==[10,20,30,40,50]
    assert p["coins"]==before["coins"]+500 and p["stars"]==before["stars"]
    assert p["starting"]==[n+1 for n in before["starting"]]
    assert p["tools"]==[before["tools"][0]+1,*before["tools"][1:]]
    game.screen().save(OUT/"WellworksClaimed.webp",quality=93)
    game.tap(800,76)
    wait_for_home(controls)
    game.write(report,dict(campaignClears=p["completed"],shown="50 / 50",winningGlyphScores=ratios,
        priorGlyphScores=count_glyphs(prior),claimKeys=[r["key"] for r in receipts(p)],before=game.wallet(before),after=game.wallet(p)))


def play_from_cup(controls):
    out=game.STAGES/"L083.json"
    if not out.is_file():
        wait_for_home(controls)
        before,_=game.profile()
        assert before["completed"]==82 and before["rainCups"][-1]["points"]==0
        game.tap(795,399)
        time.sleep(1.3)
        cup=game.screen()
        cup.save(OUT/"RainCupPlayAt82.webp",quality=93)
        game.tap(448,1327)
        preview=controls.wait(83,"CupLevelPreview",controls.v.is_preview,25)
        rec=dict(level=83,inputs=[],before=game.wallet(before),preview=game.capture(preview,83,"CupPreview"))
        game.tap(450,1264)
        attempt,_=controls.wait_for_attempt(83,before)
        rec["seed"]=attempt["seed"]
        game.write(out,rec)
    if json.loads(out.read_bytes()).get("status")!="Won":
        controls.play_range(83,83,allow_stop=False)
    p,_=game.profile()
    assert p["rainCups"][-1]["points"]==1 and p["attempts"][-1]["rainCupPoint"]==1
    game.adb("shell","am","force-stop",game.PACKAGE)
    release.start()
    wait_for_home(controls)
    cold,_=game.profile()
    assert game.wallet(cold)==game.wallet(p) and cold["attempts"]==p["attempts"] and cold["rewards"]==p["rewards"]
    game.write(OUT/"RainCup.json",dict(openedFromCup=83,cupPoints=cold["rainCups"][-1]["points"],
        survivedColdLaunch=True,completed=cold["completed"],firstClearCoins=50,wellworksReceipts=5))


if __name__=="__main__":
    saved=upgrade()
    release.start()
    controls=release.ReleasePlay()
    claim_milestones(saved,controls)
    play_from_cup(controls)
