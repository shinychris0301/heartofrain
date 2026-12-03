"""Exercise the signed Shop's video and offer controls on the isolated feature player."""
import os
import json
import sys
import time
from pathlib import Path

import numpy as np
from PIL import Image

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.with_name("Release371")))
os.environ["HOTR_CAMPAIGN_QA_BUILD"]="372"
os.environ["HOTR_BOOSTER_QA_DEVICE"]="emulator-5584"
import tools_playtest as target

game=target.game
OUT=HERE/"Features"
controls=game.Play()
references=HERE.with_name("Release371")/"Features"


def matches(frame,name,boxes,limit):
    with Image.open(references/(name+".webp")) as ref:
        return controls.v.distance(frame,ref.convert("RGB"),boxes)<limit


def is_shop(frame):
    return matches(frame,"ShopBeforeVideo",[(298,56,648,170),(401,350,746,431)],16)


def retry_message(frame):
    return is_shop(frame) and matches(frame,"ShopVideoUnavailable",[(80,464,821,521)],12)


def video_control(frame):
    control=target.release.finale.timing.ad_control(frame)
    if control:
        return control
    path=OUT/"RewardedAdSkip.png"
    if path.is_file():
        with Image.open(path) as reference:
            expected=np.asarray(reference.convert("L"))>230
        current=np.asarray(frame.convert("L").crop((815,24,881,78)))>230
        overlap=(current & expected).sum()
        if overlap>100 and overlap/max(1,(current | expected).sum())>.92:
            return (843,48)


def open_shop():
    frame=game.screen()
    if is_shop(frame):
        return frame
    controls.wait(4,"ShopHome",controls.v.is_home,100)
    game.tap(795,1480)
    return controls.wait(4,"ShopVideoPanel",is_shop,35)


def video():
    before,_=game.profile()
    since=game.adb("shell","date","+%s").decode().strip()
    assert since.isdigit()
    game.tap(582,381)
    started=time.monotonic()
    saw_ad=False
    while time.monotonic()-started<170:
        frame=game.screen()
        state,_=game.profile()
        if state["coins"]==before["coins"]+50 and is_shop(frame):
            result="Rewarded"
            break
        foreground=target.release.finale.timing.foreground_activity()
        if "AdActivity" in foreground or "RewardedActivity" in foreground:
            saw_ad=True
            if time.monotonic()-started>50:
                close=video_control(frame)
                if close and target.release.finale.timing.foreground_activity()==foreground:
                    game.tap(*close)
        elif retry_message(frame):
            # The retry line can briefly survive from a previous request.
            if time.monotonic()-started>3:
                result="Retry message"
                break
        time.sleep(.5)
    else:
        raise RuntimeError("The Shop video did not reach an identifiable result")
    assert state["attempts"]==before["attempts"]
    if result=="Retry message":
        assert game.wallet(state)==game.wallet(before) and state["rewards"]==before["rewards"]
    else:
        expected=game.wallet(before)
        expected["coins"]+=50
        assert game.wallet(state)==expected
    logs=game.adb("logcat","-d","-T",since+".000","-v","brief")
    return dict(result=result,adActivity=saw_ad,providerNoFill=logs.lower().count(b"no ads available"),
                beforeCoins=before["coins"],afterCoins=state["coins"]),frame


def first_price(frame):
    # The rotating Shop cards place their blue price button on the right under the items.
    rgb=np.asarray(frame,dtype=int)
    column=rgb[884:1190,576]
    blue=(column[:,2]>column[:,0]+45)&(column[:,1]>column[:,0]+20)&(column[:,0]<90)
    ys=np.flatnonzero(blue)+884
    bands=[part for part in np.split(ys,np.flatnonzero(np.diff(ys)>1)+1) if len(part)>=35]
    assert bands,"Missing first Shop card price"
    return int(np.median(bands[0]))


def offer():
    before,_=game.profile()
    frame=open_shop()
    frame.save(OUT/"ShopOfferCard.webp",quality=93)
    game.tap(605,first_price(frame))
    # Each local offer has the same sign-in and retry controls on this test device.
    def signed_out(frame):
        return matches(frame,"ShopOfferSignIn",[(251,997,650,1105),(129,1120,765,1200)],14)
    panel=controls.wait(4,"OfferDetails",signed_out,35)
    panel.save(OUT/"ShopOfferSignIn.webp",quality=93)
    game.tap(796,419)
    controls.wait(4,"ShopAfterDetails",is_shop,30)
    after,_=game.profile()
    assert game.wallet(before)==game.wallet(after) and before["attempts"]==after["attempts"]
    game.write(OUT/"ShopOffer.json",dict(signInRequired=True,openedOfferDetails=True,closedOffer=True,
                                        before=game.wallet(before),after=game.wallet(after)))


def cold_wallet():
    target.installed()
    requests=json.loads((OUT/"RewardedVideo.json").read_bytes())["requests"]
    details=json.loads((OUT/"ShopOffer.json").read_bytes())
    before,_=game.profile()
    assert before["coins"]==requests[-1]["afterCoins"]==details["after"]["coins"]
    game.adb("shell","am","force-stop",game.PACKAGE)
    target.release.start()
    frame=controls.wait(4,"AfterShopRestart",controls.v.is_home,150)
    after,_=game.profile()
    assert game.wallet(after)==game.wallet(before) and before["attempts"]==after["attempts"]
    assert before["rewards"]==after["rewards"] and before["directPurchaseReceipts"]==after["directPurchaseReceipts"]
    frame.save(OUT/"AfterShopRestart.webp",quality=93)
    game.write(OUT/"ShopColdWallet.json",dict(coinsBeforeVideo=requests[0]["beforeCoins"],
        coinsAfterRestart=after["coins"],unchangedOnRestart=True,rewardReceipts=len(after["rewards"]),
        purchaseReceipts=len(after["directPurchaseReceipts"])))


if __name__=="__main__":
    target.installed()
    assert (OUT/"HomeRewards.json").exists()
    report=OUT/"RewardedVideo.json"
    if not report.exists():
        open_shop().save(OUT/"ShopBeforeVideo.webp",quality=93)
        tries=[]
        for i in range(2):
            result,captured=video()
            tries.append(result)
            captured.save(OUT/f"ShopVideoResult{i+1}.webp",quality=93)
            if result["result"]=="Rewarded":
                break
        game.write(report,dict(requests=tries))
    if not (OUT/"ShopOffer.json").exists():
        offer()
    if not (OUT/"ShopColdWallet.json").exists():
        cold_wallet()
