"""Exhaust the normal move allowance, decline Continue, and check the signed app's new attempt."""
import time
import play_device as game
from play_device import HERE,Play,adb,profile,screen,tap,wallet,write
import json


def run(level=30,output=HERE,evidence_base=HERE):
    capture=game.capture
    play=Play()
    path=output/f"TutorialLoss{level:03}.json"
    rec=json.loads(path.read_bytes()) if path.exists() else {"level":level,"inputs":[]}
    if rec.get("status")=="Lost":return
    p,_=profile()
    already_lost=next((a for a in reversed(p["attempts"]) if a["level"]==level and a["state"]=="Lost"),None)
    if not already_lost:
        active,before=play.enter(level,rec)
        rec.setdefault("before",wallet(before))
        rec.update(seed=active["seed"],definitionSHA256=active["config"])
        write(path,rec)
        route=play.route(level,active,False,rec,lose=True)
        if not rec["inputs"]:
            opened=play.wait(level,"LossTestOpening",lambda f:play.board_seen(f,route,route["openingColors"],route["budget"]),45)
            rec["opening"]=capture(opened,level,"LossAttemptOpening")
            rec["movesAvailable"]=route["budget"]
            write(path,rec)
        for ix in range(len(rec["inputs"]),len(route["moves"])):
            play.perform(level,route,ix,rec)
            write(path,rec)
        p,_=profile()
        assert p["completed"]==level-1 and p["lives"]==rec["before"]["lives"]
        time.sleep(4)
        rec["offer"]=capture(screen(),level,"ContinueOffer")
        adb("shell","input","keyevent","KEYCODE_BACK")
        time.sleep(1)
        rec["confirm"]=capture(screen(),level,"ConfirmLoss")
        write(path,rec)
        tap(450,1060)
        for _ in range(40):
            p,_=profile()
            already_lost=next((a for a in reversed(p["attempts"]) if a["level"]==level and a["state"]=="Lost"),None)
            if already_lost:break
            time.sleep(.25)
        if not already_lost:
            capture(screen(),level,"UnconfirmedLoss")
            raise RuntimeError("The decline has not settled a loss")
    assert already_lost["seed"]==rec["seed"] and already_lost["awardedCoins"]==0 and already_lost["awardedStars"]==0
    assert p["lives"]==rec["before"]["lives"]-1 and p["coins"]==rec["before"]["coins"] and p["completed"]==level-1
    for key,label in (("offer","ContinueOffer"),("confirm","ConfirmLoss")):
        evidence=output/"Images"/f"L{level:03}-{label}.webp"
        if evidence.is_file():rec[key]=evidence.relative_to(evidence_base).as_posix()
    im=play.wait(level,"TryAgain",play.v.is_preview)
    rec["tryAgain"]=capture(im,level,"TryAgain");rec["after"]=wallet(p);rec["status"]="Lost"
    write(path,rec)


if __name__=="__main__":run()
