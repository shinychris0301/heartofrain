"""Use the daily gift and free wheel from Home, and verify the receipts after a cold launch."""
import json
import time

import numpy as np
from PIL import Image
import tools_playtest as target

game=target.game
release=target.release
OUT=release.FEATURES


def green_button(frame):
    pixels=np.asarray(frame.convert("RGB"),dtype=int)[1050:1450,np.r_[300:330,570:600]]
    green=(pixels[:,:,1]>pixels[:,:,0]*1.45)&(pixels[:,:,1]>pixels[:,:,2]*1.25)&(pixels[:,:,1]>70)
    rows=np.flatnonzero(green.sum(1)>45)+1050
    bands=[b for b in np.split(rows,np.flatnonzero(np.diff(rows)>1)+1) if len(b)>20]
    assert bands,"No green reward button"
    return int(np.median(max(bands,key=len)))


def check():
    target.installed()
    assert json.loads((release.HERE/"Manual/Level003.json").read_bytes())["state"]=="Won"
    player=game.Play()
    def home():
        return player.wait(4,"LocalRewardHome",player.v.is_home,100)
    def open_panel(name,y):
        home()
        with Image.open(OUT/f"Images/L001-{name}.webp") as img:
            reference=img.convert("RGB")
        end=time.monotonic()+45
        while time.monotonic()<end:
            frame=game.screen()
            if player.v.distance(frame,reference,[(145,294,740,415),(154,1202,746,1351)])<20:
                return frame
            if player.v.is_home(frame):
                game.tap(95,y)
            time.sleep(.6)
        raise RuntimeError("Missing "+name)
    def wait_profile(check):
        end=time.monotonic()+25
        while time.monotonic()<end:
            p,_=game.profile()
            if check(p):return p
            time.sleep(.2)
        raise RuntimeError("Reward did not settle")
    def back_home():
        game.adb("shell","input","keyevent","KEYCODE_BACK")
        time.sleep(1)
        if not player.v.is_home(game.screen()):
            game.adb("shell","am","force-stop",game.PACKAGE)
            release.start()
        home()
    raw=release.WORK/"ManualGiftsBase.json"
    if not raw.exists():
        start,_=game.profile()
        assert start["completed"]==3 and start["giftClaims"]==0 and not start["prizeWheelSpins"]
        game.write(raw,start)
    start=json.loads(raw.read_bytes())
    state,_=game.profile()
    record_file=OUT/"HomeRewards.json"
    rec=json.loads(record_file.read_bytes()) if record_file.exists() else {}
    if not state["giftClaims"]:
        frame=open_panel("DailyGift",405)
        game.tap(450,green_button(frame))
        state=wait_profile(lambda p:p["giftClaims"]==1)
        time.sleep(2)
        game.screen().save(OUT/"DailyGiftClaimed.webp",quality=93)
    assert state["giftClaims"]==1 and state["attempts"]==start["attempts"]
    if not state["prizeWheelSpins"]:
        assert state["coins"]==start["coins"]+50
        rec["dailyGift"]=dict(before=start["coins"],after=state["coins"],claims=1)
        game.write(record_file,rec)
        back_home()
        frame=open_panel("PrizeWheel",900)
        game.tap(450,green_button(frame))
        state=wait_profile(lambda p:len(p["prizeWheelSpins"])==1)
        time.sleep(6)
        game.screen().save(OUT/"FreeWheelResult.webp",quality=93)
    spin=state["prizeWheelSpins"][0]
    assert spin["Cost"]==0 and spin["Amount"]>0
    kinds={0:("coins",None),1:("tools",0),2:("starting",0),3:("lives",None),4:("tools",1),5:("starting",1),6:("starting",3),7:("tools",2),8:("starting",2)}
    want=game.wallet(start)
    want["coins"]+=50
    field,slot=kinds[spin["Kind"]]
    if slot is None:want[field]+=spin["Amount"]
    else:want[field][slot]+=spin["Amount"]
    assert game.wallet(state)==want
    game.adb("shell","am","force-stop",game.PACKAGE)
    release.start()
    home()
    restored,_=game.profile()
    assert restored["giftClaims"]==1 and restored["prizeWheelSpins"]==state["prizeWheelSpins"]
    assert restored["attempts"]==start["attempts"] and game.wallet(restored)==want
    rec["freeSpin"]=dict(cost=spin["Cost"],kind=spin["Kind"],amount=spin["Amount"],persisted=True)
    game.write(record_file,rec)


if __name__=="__main__":
    check()
