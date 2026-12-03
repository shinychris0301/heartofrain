"""Play the signed release through Android touch input on the dedicated campaign clone."""
import argparse
import json
import os
import re
import sys
import time
from pathlib import Path

from PIL import Image

CODE = int(os.environ.get("HOTR_CAMPAIGN_QA_BUILD", "371"))
if CODE not in (371,372):
    raise ValueError("Expected the baseline or corrected campaign build")
HERE = Path(__file__).resolve().parent.with_name(f"Release{CODE}")
os.environ["ANDROID_ADB_SERVER_PORT"]="5037"
sys.path.insert(0, str(HERE.parent/"Integrated001_100"))
import play_device as game
import feature_device
import settings_device
import tutorial_loss

sys.path.insert(0, str(HERE.parent/"ChapterTwoFinale"))
import play_finale as finale

WORK = Path(f"E:/HOTR_BuildTemp/CampaignRelease{CODE}")
DEVICE = "emulator-5586" if CODE==372 else "emulator-5582"
BUILD = HERE/"Build.json"
FEATURES = HERE/"Features"
game.QUEUE = Path("E:/HOTR_BuildTemp/CampaignRelease371/Routes")
game.ADB[2] = DEVICE
game.IDENTITIES[DEVICE] = b"ReleaseTools371" if CODE==372 else b"CampaignRelease371"


def capture(frame, number, label):
    game.IMAGES.mkdir(parents=True, exist_ok=True)
    file = game.IMAGES/f"L{number:03}-{label}.webp"
    frame.save(file, "WEBP", quality=92, method=2)
    return file.relative_to(HERE).as_posix()


game.capture = capture


def set_campaign_output():
    game.IMAGES = HERE/"Images"
    game.STAGES = HERE/"Stages"


def start():
    game.adb("shell","am","start","-n",game.PACKAGE+"/com.unity3d.player.UnityPlayerActivity")


def installed_hash():
    path = game.adb("shell","pm","path",game.PACKAGE).decode().strip().removeprefix("package:")
    return game.adb("shell","sha256sum",path).decode().split()[0]


def install_and_prepare():
    game.identity()
    build = json.loads(BUILD.read_bytes())
    assert build["versionCode"]==CODE
    WORK.mkdir(parents=True,exist_ok=True)
    install = HERE/"Install.json"
    if not install.exists():
        info = game.adb("shell","dumpsys","package",game.PACKAGE)
        previous = int(re.search(rb"versionCode=(\d+)",info)[1])
        before,digest = game.profile()
        game.adb("shell","am","force-stop",game.PACKAGE)
        game.adb("pull",game.PROFILE,WORK/"CloneOriginalProfile.json")
        apk = HERE.parents[2]/f"Release/RuStore/Builds/GoldenHeart_{build['version']}_{build['versionCode']}.apk"
        assert b"Success" in game.adb("install","-r",apk)
        assert game.profile()[1]==digest and installed_hash()==build["sha256"]
        game.write(install,dict(previousVersion=previous,versionCode=CODE,android=game.adb("shell","getprop","ro.build.version.release").decode().strip(),
                                installedSHA256=build["sha256"],unchangedProfileSHA256=digest,priorCompleted=before["completed"]))
    else:
        assert installed_hash()==build["sha256"]
    if (HERE/"Fresh.json").exists():
        return
    # This emulator was copied for this release. Preserve the template and source save.
    marker = WORK/"ClearedDedicatedClone"
    if not marker.exists():
        assert game.adb("shell","getprop","ro.product.model").strip()==game.IDENTITIES[DEVICE]
        assert (WORK/"CloneOriginalProfile.json").is_file()
        assert b"Success" in game.adb("shell","pm","clear",game.PACKAGE)
        marker.touch()
    start()
    player = game.Play()
    deadline = time.monotonic()+160
    skip_again = time.monotonic()+13
    while time.monotonic()<deadline:
        frame=game.screen()
        if player.v.is_home(frame):
            break
        if time.monotonic()>skip_again:
            # The prologue has a teal Skip button, the startup logo has no control here.
            r,g,b=frame.getpixel((752,70))[:3]
            if b>r and g>r+10:
                capture(frame,1,"Prologue")
            game.tap(785,74)
            skip_again=time.monotonic()+3
        time.sleep(.3)
    else:
        capture(frame,1,"UnexpectedFirstLaunch")
        raise RuntimeError("Fresh install did not reach Home")
    p,_=game.profile()
    assert p["completed"]==0 and not p["attempts"] and not p["rewards"]
    game.write(HERE/"Fresh.json",dict(wallet=game.wallet(p),home=capture(frame,1,"FreshHome")))


class ReleasePlay(game.Play):
    def finish(self,n,rec):
        if n not in (50,100):
            return super().finish(n,rec)
        p,_=game.profile()
        attempt=next(a for a in reversed(p["attempts"]) if a["level"]==n and a["state"]=="Won")
        assert attempt["seed"]==rec["seed"] and attempt["firstClear"] and p["completed"]==n
        assert (attempt["awardedCoins"],attempt["awardedStars"])==(50,1)
        assert rec["before"]["stars"]+1==p["stars"]
        rec.update(rewardCoins=50,rewardStars=1)
        for key,label in (("celebration","ChapterCelebration"),("storyEnd","StoryEnd")):
            saved=game.IMAGES/f"L{n:03}-{label}.webp"
            if saved.is_file():
                rec[key]=saved.relative_to(HERE).as_posix()
        def chest():
            return finale.timing.chest(game.profile()[0],n//50)
        # Wait for the chapter story, then choose Continue as a player would.
        if not chest() and game.in_game():
            until=time.monotonic()+100
            while time.monotonic()<until and not chest():
                frame=game.screen()
                if finale.title_pixels(frame)>300 and self.v.moves(frame) is None and not self.v.is_home(frame):
                    if n==50 or max(finale.art_scores(frame).values())>.7:
                        rec["celebration"]=capture(frame,n,"ChapterCelebration")
                        time.sleep(9.8)
                        frame=game.screen()
                        rec["storyEnd"]=capture(frame,n,"StoryEnd")
                        game.tap(450,1477)
                        break
                time.sleep(.15)
        if not chest():
            rec["interstitialShown"]=finale.timing.return_from_celebration(n)
        deadline=time.monotonic()+40
        while not (chest() or {}).get("chapterChestSeen"):
            assert time.monotonic()<deadline,"Chapter chest did not finish"
            if "chest" not in rec:
                frame=game.screen()
                if self.v.is_home(frame) and self.v.moves(frame) is None:
                    rec["chest"]=capture(frame,n,"ChapterChest")
                elif "beforeHome" not in rec:
                    rec["beforeHome"]=capture(frame,n,"HomeHandoff")
            time.sleep(.1)
        after,_=game.profile()
        assert after["coins"]==rec["before"]["coins"]-rec.get("continueCoinsSpent",0)+1050
        for inventory,debit_key in (("tools","toolDebits"),("starting","startingDebits")):
            debits=rec.get(debit_key,[0]*4)
            assert len(debits)==4 and all(d>=0 for d in debits)
            assert after[inventory]==[quantity-debit+3 for quantity,debit in zip(rec["before"][inventory],debits)]
        rec.update(after=game.wallet(after),chapterChestCoins=1000,chapterChestAcknowledged=True)
        if n==100:
            self.check_ending(rec)
            frame=game.screen()
            assert finale.art_scores(frame)["canal"]>.95
            rec["chapterThreeHome"]=capture(frame,n,"ChapterThreeHome")
        else:
            frame=self.wait(n,"Chapter2Home",self.v.is_home,30)
            assert finale.art_scores(frame)["courtyard"]>.95
            rec["returnHome"]=capture(frame,n,"ChapterTwoHome")
        rec["status"]="Won"


def play(last, separate_settings=False):
    set_campaign_output()
    install_and_prepare()
    player=ReleasePlay()
    for level in range(1,last+1):
        stage=game.STAGES/f"L{level:03}.json"
        if not stage.exists() or json.loads(stage.read_bytes()).get("status")!="Won":
            if level in (12,17,22,29):
                tutorial_loss.run(level,HERE,HERE)
            player.play_range(level,level,allow_stop=False)
        if CODE==372 and level==2 and not (WORK/"LevelTwoFeatureSave.json").exists():
            assert game.profile()[0]["completed"]==2
            game.adb("pull",game.PROFILE,WORK/"LevelTwoFeatureSave.json")
        if level==2 and not (FEATURES/"Settings.json").exists() and not separate_settings:
            game.adb("shell","am","force-stop",game.PACKAGE)
            start()
            feature_device.run(final=True,root=FEATURES,device=DEVICE)
            settings_device.run(final=True,root=FEATURES,device=DEVICE)
            set_campaign_output()
    if last==100:
        after,_=game.profile()
        clears=[a for a in after["attempts"] if a["firstClear"]]
        assert [a["level"] for a in clears]==list(range(1,101))
        assert [r["key"] for r in after["rewards"]]==["chapter-completion/1","chapter-completion/2"]
        game.write(HERE/"Completed.json",dict(wallet=game.wallet(after),firstClears=len(clears),
                  attempts=len(after["attempts"]),chapterChests=[r["chapterChestSeen"] for r in after["rewards"]]))


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("--end",type=int,default=100)
    parser.add_argument("--separate-settings",action="store_true",help="Exercise Settings on the features clone using the two-clear campaign save.")
    args=parser.parse_args()
    assert 1<=args.end<=100
    play(args.end,args.separate_settings)
