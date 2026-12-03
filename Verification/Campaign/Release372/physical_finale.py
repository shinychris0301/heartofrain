"""Play the last level by touchscreen on the realme, then restore its purchased profile."""
import json
import statistics
import time
from pathlib import Path

import numpy as np
import physical_player as phone

QUEUE=Path("E:/HOTR_BuildTemp/CampaignRelease371/Routes")
OUT=phone.OUT/"Level100"


def board_color(rgb):
    r,g,b=map(int,rgb[:3])
    if max(r,g,b)-min(r,g,b)<20:
        return -1
    if b>1.1*r and b>g:return 5
    if g>1.12*r and g>b:return 1
    if r>1.5*g and r>1.5*b:return 2
    if r>=g*.96 and g>b*1.35:return 4
    return -1


def point(grid,x,y):
    cx,cy,size=grid
    return round(cx+(x-4)*size),round(cy+(5-y)*size)


def observed(frame,grid):
    pixels=frame.load()
    cells=[]
    for i in range(99):
        x,y=point(grid,i%9,i//9)
        cells.append(board_color(pixels[x+3,y+4]))
    return cells


def agreement(actual,expected,indices):
    return sum(actual[i]==expected[i] for i in indices)/max(1,len(indices))


def calibrate(frame,expected):
    indices=[i for i,c in enumerate(expected) if c>=0]
    assert len(indices)>=25
    choices=[]
    for cell in (74,75,75.111,76):
        for cy in range(740,911,3):
            grid=(360,cy,cell)
            choices.append((agreement(observed(frame,grid),expected,indices),grid))
    maximum=max(score for score,_ in choices)
    assert maximum>.88,f"Physical board geometry not established ({maximum:.3f})"
    best=[grid for score,grid in choices if score>=maximum-.01]
    return 360,statistics.median(x[1] for x in best),statistics.median(x[2] for x in best)


def route_for(a):
    prefix=QUEUE/f"L100-{a['seed']}"
    request=prefix.with_suffix(".request")
    if not request.exists():
        pending=prefix.with_suffix(".physical-tmp")
        pending.write_text(json.dumps(dict(level=100,seed=a["seed"],config=a["config"],retry=False,lose=False)),encoding="utf8")
        pending.replace(request)
    result=prefix.with_suffix(".result")
    limit=time.monotonic()+385
    while not result.exists():
        assert time.monotonic()<limit,"Unity did not return a handset route"
        time.sleep(.3)
    path=json.loads(result.read_bytes())
    assert path["status"]=="Won" and path["budget"]==24 and (path["columns"],path["rows"])==(9,11)
    return path


def play_board(home,preview):
    phone.wait_view(home,phone.HOME_BOXES)
    phone.adb("shell","input","tap",360,1315)
    phone.wait_view(preview,phone.PREVIEW_BOXES).save(OUT/"Preview.webp",quality=93)
    phone.adb("shell","input","tap",360,1210)
    deadline=time.monotonic()+70
    while True:
        p=phone.profile()
        attempt=p["attempts"][-1]
        if attempt["level"]==100 and attempt["state"]=="Started":break
        assert time.monotonic()<deadline,"Handset did not start level 100"
        time.sleep(.35)
    route=route_for(attempt)
    opening=phone.image()
    opening.save(OUT/"Opening.webp",quality=94)
    old=route["openingColors"]
    grid=calibrate(opening,old)
    record=dict(level=100,seed=attempt["seed"],definitionSHA256=attempt["config"],before=phone.wallet(p),grid=grid,inputs=[])
    for ix,move in enumerate(route["moves"]):
        assert move["kind"] in ("tap","swap") and phone.game_visible()
        last=ix==len(route["moves"])-1
        ax,ay=point(grid,move["ax"],move["ay"])
        command=["tap",ax,ay] if move["kind"]=="tap" else ["swipe",ax,ay,*point(grid,move["bx"],move["by"]),140]
        expected=move["colors"]
        indices=[i for i,c in enumerate(expected) if c>=0]
        changed=[i for i in indices if old[i]!=expected[i]]
        assert last or changed
        phone.adb("shell","input",*command)
        limit=time.monotonic()+40
        consecutive=0
        while time.monotonic()<limit:
            time.sleep(.45)
            frame=phone.image()
            if last and phone.profile()["completed"]==100:break
            if last:continue
            actual=observed(frame,grid)
            score=agreement(actual,expected,indices)
            difference=agreement(actual,expected,changed)
            consecutive=consecutive+1 if score>=.87 and difference>=.7 else 0
            if consecutive>=2:break
        else:
            frame.save(OUT/f"Unconfirmed-{ix+1}.webp",quality=94)
            raise RuntimeError(f"Handset gesture {ix+1} did not reach its expected board")
        record["inputs"].append(dict(touch=command,plannedMovesLeft=move["moves"],settledByFirstClear=last,
            observedColorAgreement=None if last else round(score,3),changedCellAgreement=None if last else round(difference,3)))
        if ix in (0,len(route["moves"])//2) or last:
            frame.save(OUT/f"After-{ix+1:02}.webp",quality=92)
        phone.save("Level100/Play.json",record)
        old=expected
    settled=phone.profile()
    win=settled["attempts"][-1]
    assert (win["state"],win["seed"],win["firstClear"],win["awardedCoins"],win["awardedStars"])==("Won",attempt["seed"],True,50,1)
    assert settled["coins"]==p["coins"]+50 and settled["stars"]==100
    record["firstClear"]=True
    record["walletAfterBoard"]=phone.wallet(settled)
    phone.save("Level100/Play.json",record)
    return record


def finale(record):
    deadline=time.monotonic()+155
    next_press=time.monotonic()+11
    time.sleep(2)
    if phone.game_visible():phone.image().save(OUT/"Celebration.webp",quality=93)
    while time.monotonic()<deadline:
        p=phone.profile()
        chest=next((r for r in p["rewards"] if r["key"]=="chapter-completion/2"),None)
        if chest and chest["chapterChestSeen"]:break
        if chest:
            if not (OUT/"Chest.webp").exists():phone.image().save(OUT/"Chest.webp",quality=93)
            time.sleep(.2)
            continue
        if time.monotonic()>=next_press:
            if phone.game_visible():
                frame=phone.image()
                area=np.asarray(frame,dtype=int)[1330:1570,225:495]
                green=(area[:,:,1]>area[:,:,0]*1.35)&(area[:,:,1]>area[:,:,2]*1.30)
                if int(green.sum())>1800:
                    if not (OUT/"ContinueStory.webp").exists():frame.save(OUT/"ContinueStory.webp",quality=93)
                    yy,xx=np.where(green)
                    phone.adb("shell","input","tap",225+int(np.median(xx)),1330+int(np.median(yy)))
            elif "AdActivity" in phone.activity() or "Interstitial" in phone.activity():
                phone.adb("shell","input","keyevent","KEYCODE_BACK")
            next_press=time.monotonic()+3
        time.sleep(.3)
    else:raise RuntimeError("Handset chapter reward did not finish")
    assert p["coins"]==record["before"]["coins"]+1050 and p["stars"]==100
    assert all(p[k]==[v+3 for v in record["before"][k]] for k in ("starting","tools"))
    time.sleep(1.2)
    if phone.game_visible():phone.image().save(OUT/"CampaignNotice.webp",quality=93)
    phone.adb("shell","input","keyevent","KEYCODE_BACK")
    phone.wait_view(phone.Image.open(phone.OUT/"AfterUpgradeHome.webp").convert("RGB"),phone.HOME_BOXES,20).save(OUT/"Chapter3Home.webp",quality=93)
    record.update(chapter2RewardAcknowledged=True,finalWallet=phone.wallet(p))
    phone.save("Level100/Play.json",record)


def run():
    phone.device()
    assert phone.installed()==(372,phone.BUILD["sha256"])
    owner=phone.profile()
    assert owner["completed"]==50 and owner["coins"]==json.loads((phone.OUT/"TestBank.json").read_bytes())["afterColdRestart"]
    home=phone.Image.open(phone.OUT/"AfterUpgradeHome.webp").convert("RGB")
    preview=phone.Image.open(phone.OUT/"ActualPlayerLevel51Preview.webp").convert("RGB")
    source=Path("E:/HOTR_BuildTemp/ChapterTwoFinale368/Before-100.json").read_bytes()
    assert phone.checksum(source)==json.loads((phone.OUT/"Cold99.json").read_bytes())["inputSaveSHA256"]
    OUT.mkdir(exist_ok=True)
    phone.adb("shell","am","force-stop",phone.PACKAGE)
    original=phone.backup("OwnerAfterPurchase372")
    try:
        for name in phone.NAMES:phone.write_file(name,source)
        phone.start()
        end=time.monotonic()+90
        while not phone.chapter_one(phone.profile()).get("chapterChestSeen"):
            assert time.monotonic()<end
            time.sleep(.25)
        record=play_board(home,preview)
        finale(record)
    finally:
        assert phone.restore("OwnerAfterPurchase372")==original and phone.profile()==owner
        phone.start()
        phone.wait_view(home,phone.HOME_BOXES,90)
        after=phone.profile()
        assert after["attempts"]==owner["attempts"] and after["directPurchaseReceipts"]==owner["directPurchaseReceipts"] and phone.wallet(after)==phone.wallet(owner)
        phone.save("Level100/Restored.json",dict(bothSaveFilesMatch=True,attempts=len(after["attempts"]),wallet=phone.wallet(after),acknowledgedPurchases=len(after["directPurchaseReceipts"])))


if __name__=="__main__":
    run()
