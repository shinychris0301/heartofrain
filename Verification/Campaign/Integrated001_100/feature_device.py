"""Exercise Home navigation and a fresh failure of the first booster-free tutorial on a separate install."""
import argparse
import json
import time
import numpy as np
import play_device as game
from tutorial_loss import run as lose


def run(final=False,root=None,device="127.0.0.1:5563"):
    root=root or game.HERE/("Final362/Features" if final else "Features")
    root.mkdir(exist_ok=True,parents=True)
    game.ADB[2]=device
    game.IMAGES=root/"Images"
    game.STAGES=root/"Stages"
    game.identity()
    if final:
        saved,_=game.profile()
        assert saved["completed"]==2
        game.adb("shell","am","start","-n",game.PACKAGE+"/com.unity3d.player.UnityPlayerActivity")
    player=game.Play()
    state_path=root/"Pages.json"
    state=json.loads(state_path.read_bytes()) if state_path.exists() else {}
    def home(im):
        return player.v.is_home(im) and player.v.distance(im,player.v.home,[(238,1220,280,1270),(620,1220,657,1270)])<29
    if "home" not in state:
        if final:
            im=player.wait(3,"FinalFeatureHome",home,200)
        else:
            time.sleep(2)
            im=game.screen()
        if not home(im):
            state["firstLaunch"]=game.capture(im,1,"FirstLaunch")
            for _ in range(3):
                game.tap(785,74);time.sleep(1.25)
                im=game.screen()
                if home(im):break
        im=player.wait(1,"FeatureHome",home,45)
        state["home"]=game.capture(im,1,"Home")
        game.write(state_path,state)
    if final:
        player.wait(3,"RestoredFeatureHome",home,200)
        before,_=game.profile()
        assert saved["attempts"]==before["attempts"]
        assert all(game.wallet(saved)[k]==v for k,v in game.wallet(before).items() if k!="lives")
        assert saved["lives"]<=before["lives"]<=before["maxLives"]
        state["walletOnHome"]=game.wallet(before)
        game.write(state_path,state)
    for name,x,y in [("Journey",85,1500),("Leaderboard",274,1500),("Teams",630,1500),
                     ("Shop",805,1500),("Settings",815,100),("DailyGift",95,405),
                     ("Wellworks",95,660),("PrizeWheel",95,900),("RainCup",798,405),("Quests",798,660)]:
        if name in state:continue
        start=player.wait(1,"HomeFor"+name,home,35)
        game.tap(x,y);time.sleep(1.5)
        shot=game.screen()
        diff=float(np.abs(np.asarray(start.resize((90,160)),dtype=float)-np.asarray(shot.resize((90,160)),dtype=float)).mean())
        if diff<3:
            time.sleep(1.2);shot=game.screen()
            diff=float(np.abs(np.asarray(start.resize((90,160)),dtype=float)-np.asarray(shot.resize((90,160)),dtype=float)).mean())
        if diff<3:raise RuntimeError(f"{name} did not visibly open")
        state[name]={"screen":game.capture(shot,1,name),"tap":[x,y],"meanPixelDifference":round(diff,2)}
        game.write(state_path,state)
        game.adb("shell","input","keyevent","KEYCODE_BACK");time.sleep(.6)
        if not home(game.screen()):
            game.tap(450,1500);time.sleep(.7)
        if not home(game.screen()):
            p,_=game.profile()
            assert not any(a["state"] in ("Started","Reserved") for a in p["attempts"])
            game.adb("shell","am","force-stop",game.PACKAGE)
            game.adb("shell","am","start","-n",game.PACKAGE+"/com.unity3d.player.UnityPlayerActivity")
            player.wait(1,"ReturnFrom"+name,home,45)
    if final:
        after,_=game.profile()
        assert game.wallet(before)==game.wallet(after) and before["attempts"]==after["attempts"]
        return
    lose(1,root)
    player.level(1)
    lost=json.loads((root/"TutorialLoss001.json").read_bytes())
    retry=json.loads((game.STAGES/"L001.json").read_bytes())
    assert retry["retry"] and retry["status"]=="Won" and retry["seed"]!=lost["seed"]
    assert retry["after"]["lives"]==lost["after"]["lives"]
    state["failedTutorial"]={"status":"Won on a new attempt","previousSeed":lost["seed"],"retrySeed":retry["seed"]}
    game.write(state_path,state)


if __name__=="__main__":
    parser=argparse.ArgumentParser();parser.add_argument("--final",action="store_true")
    run(parser.parse_args().final)
