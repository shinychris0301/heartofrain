"""Capture player-selected moves on the tools clone after its Settings checks."""
import argparse
import hashlib
import json
import time
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont, ImageStat
import tools_playtest as target

release=target.release
game=target.game


def run(level,action,cells,save=None,use_current=False):
    if action=="open":
        target.installed()
    else:
        game.identity()
    assert (release.FEATURES/"Settings.json").exists()
    output=release.HERE/"Manual"
    if level!=3:
        output=output/f"Level{level:03}"
    output.mkdir(parents=True,exist_ok=True)
    path=output/f"Level{level:03}.json"
    rec=json.loads(path.read_bytes()) if path.exists() else {"level":level,"moves":[]}
    player=game.Play()
    rows=11 if level==100 else 9
    if action=="open" and "seed" not in rec:
        if use_current:
            assert level==100 and save is None
            assert (release.finale.timing.chest(game.profile()[0],1) or {}).get("chapterChestSeen")
        elif level in (51,81,100):
            source=Path(save) if save else release.WORK/f"Manual-Chapter2-{level-1}.json"
            envelope=json.loads(source.read_bytes())
            prior=json.loads(envelope["payload"])
            assert prior["completed"]==level-1 and hashlib.sha256(envelope["payload"].encode()).hexdigest()==envelope["sha256"]
            assert not any(a["state"] in ("Reserved","Started") for a in prior["attempts"])
            game.adb("shell","am","force-stop",game.PACKAGE)
            backup=release.WORK/f"Manual-Before-L{level:03}.json"
            if not backup.exists():
                game.adb("pull",game.PROFILE,backup)
            for dest in (game.PROFILE,game.PROFILE.replace("profile.json","profile.backup.json")):
                game.adb("push",source,dest)
            assert game.profile()[0]==prior
            release.start()
            if not (release.finale.timing.chest(prior,1) or {}).get("chapterChestSeen"):
                until=time.monotonic()+140
                while not (release.finale.timing.chest(game.profile()[0],1) or {}).get("chapterChestSeen"):
                    assert time.monotonic()<until,"Chapter 1 chest did not finish on this saved player"
                    time.sleep(.3)
        before,_=game.profile()
        assert before["completed"]==level-1 and not any(a["state"] in ("Reserved","Started") for a in before["attempts"])
        player.wait(level,"ManualHome",player.v.is_home,120)
        limit=time.monotonic()+40
        next_home_tap=time.monotonic()+1
        while time.monotonic()<limit:
            preview=game.screen()
            if player.v.is_preview(preview):
                break
            # Home and the preview have overlapping Play buttons. Give Home time
            # to finish its transition before deciding that its first press was ignored.
            if time.monotonic()>=next_home_tap and player.v.is_home(preview):
                game.tap(450,1248)
                next_home_tap=time.monotonic()+6
            time.sleep(.6)
        else:
            raise RuntimeError("Prelevel did not open")
        preview.save(output/"Preview.webp",quality=92)
        if level in (81,100):
            for x in (188,361,533,708):
                game.tap(x,970)
                time.sleep(.3)
            game.screen().save(output/"FourStartersSelected.webp",quality=92)
            assert game.wallet(game.profile()[0])==game.wallet(before)
        time.sleep(.5)
        game.tap(450,1264)
        active,_=player.wait_for_attempt(level,before)
        rec.update(seed=active["seed"],before=game.wallet(before))
        game.write(path,rec)
        budget={3:30,51:23,81:20,100:24}[level]
        initial=player.wait(level,"ManualBoard",lambda f:player.v.moves(f)==budget,90)
        if level==51:
            initial.save(output/"TurtleIntroduction.webp",quality=93)
        if level in (81,100):
            if level==81:
                initial.save(output/"KnightIntroduction.webp",quality=92)
            limit=time.monotonic()+40
            while time.monotonic()<limit:
                started,_=game.profile()
                if started["attempts"][-1]["state"]=="Started":
                    break
                time.sleep(.4)
            assert started["starting"]==[v-1 for v in before["starting"]]
            rec["startingDebits"]=[1,1,1,1]
    data,_=game.profile()
    if action=="finale":
        assert level==100 and rec["state"]=="Won"
        rec["toolDebits"]=[sum(m["stockBefore"]-m["stockAfter"] for m in rec["moves"] if m["action"]==tool)
                           for tool in ("hammer","axe","ram","atlas")]
        game.IMAGES=output
        release.ReleasePlay().finish(level,rec)
        game.write(path,rec)
        return
    if action=="finish":
        assert level<100 and rec["state"]=="Won" and not rec.get("continues")
        game.IMAGES=output
        release.ReleasePlay().finish(level,rec)
        game.write(path,rec)
        return
    if action=="continue":
        active=data["attempts"][-1]
        assert active["seed"]==rec["seed"] and active["state"]=="Started"
        reference=Image.open(release.HERE.parent/"Integrated001_100/Images/L030-ContinueOffer.webp").convert("RGB")
        offer=player.wait(level,"ManualContinue",lambda f:player.v.distance(f,reference,[(165,917,740,1031),(301,354,672,435)])<25,35)
        count=len(rec.get("continues",[]))+1
        offer.save(output/f"ContinueOffer-{count}.webp",quality=93)
        game.tap(450,981)
        extra=player.wait(level,"FiveExtraMoves",lambda f:player.v.moves(f)==5,45)
        after,_=game.profile()
        assert after["attempts"][-1]["id"]==active["id"] and after["attempts"][-1]["state"]=="Started"
        assert len(after["attempts"])==len(data["attempts"]) and data["coins"]-after["coins"]==900
        assert all(game.wallet(data)[k]==game.wallet(after)[k] for k in game.wallet(data) if k!="coins")
        extra.save(output/f"FiveExtraMoves-{count}.webp",quality=93)
        rec.setdefault("continues",[]).append(dict(coinsBefore=data["coins"],coinsAfter=after["coins"],addedMoves=5,sameAttempt=True))
        rec["continueCoinsSpent"]=sum(c["coinsBefore"]-c["coinsAfter"] for c in rec["continues"])
    if action=="pause":
        assert len(cells)==4 and abs(cells[2]-cells[0])+abs(cells[3]-cells[1])==1
        assert all(1<=value<=(9 if i%2==0 else rows) for i,value in enumerate(cells))
        assert data["attempts"][-1]["seed"]==rec["seed"] and data["attempts"][-1]["state"]=="Started"
        initial=game.screen()
        moves=player.v.moves(initial)
        assert moves is not None
        def brightness(frame):
            return ImageStat.Stat(frame.crop((70,390,790,1240)).convert("L")).mean[0]
        normal=brightness(initial)
        initial.save(output/"BeforeBackground.webp",quality=93)
        game.adb("shell","input","keyevent","KEYCODE_HOME")
        time.sleep(1.7)
        assert not game.in_game()
        release.start()
        paused=player.wait(level,"PauseAfterResume",lambda f:player.v.moves(f)==moves and brightness(f)<.7*normal,65)
        paused.save(output/"PauseAfterResume.webp",quality=93)
        a=game.point(9,rows,cells[0]-1,rows-cells[1]);b=game.point(9,rows,cells[2]-1,rows-cells[3])
        game.adb("shell","input","swipe",*a,*b,140)
        time.sleep(.8)
        blocked=game.screen()
        assert player.v.moves(blocked)==moves and brightness(blocked)<.7*normal
        game.tap(800,1475)
        unpaused=player.wait(level,"Unpaused",lambda f:player.v.moves(f)==moves and brightness(f)>.9*normal,20)
        assert player.v.distance(initial,unpaused,[(50,710,845,1160)])<15
        unpaused.save(output/"Unpaused.webp",quality=93)
        restored,_=game.profile()
        assert game.wallet(restored)==game.wallet(data) and restored["attempts"]==data["attempts"]
        rec["pause"]=dict(movesPreserved=moves,blockedSwipe=cells,sameAttempt=True)
    if action in ("tap","swap"):
        needed=2 if action=="tap" else 4
        assert len(cells)==needed and all(1<=value<=(9 if i%2==0 else rows) for i,value in enumerate(cells))
        assert any(a["seed"]==rec["seed"] and a["state"]=="Started" for a in data["attempts"])
        start=player.v.moves(game.screen())
        assert start is not None
        a=game.point(9,rows,cells[0]-1,rows-cells[1])
        if action=="tap":
            game.tap(*a)
        else:
            b=game.point(9,rows,cells[2]-1,rows-cells[3])
            assert abs(cells[2]-cells[0])+abs(cells[3]-cells[1])==1
            game.adb("shell","input","swipe",*a,*b,140)
        time.sleep(3)
        rec["moves"].append(dict(action=action,cells=cells,before=start))
    tools={"hammer":0,"axe":1,"ram":2,"atlas":3}
    if action in tools:
        if action=="atlas":
            assert not cells
        else:
            assert len(cells)==2 and 1<=cells[0]<=9 and 1<=cells[1]<=rows
        assert data["attempts"][-1]["seed"]==rec["seed"] and data["attempts"][-1]["state"]=="Started"
        slot=tools[action]
        assert data["tools"][slot]>0
        start=player.v.moves(game.screen())
        assert start is not None
        target.review.panel(slot)
        game.screen().save(output/f"Tool-{len(rec['moves'])+1:02}-{action}.webp",quality=93)
        if cells:
            game.tap(*game.point(9,rows,cells[0]-1,rows-cells[1]))
        until=time.monotonic()+18
        while time.monotonic()<until:
            stock=game.profile()[0]["tools"]
            if stock[slot]==data["tools"][slot]-1:
                break
            time.sleep(.3)
        else:
            raise RuntimeError("The stocked tool did not settle on the selected target")
        assert all(stock[i]==data["tools"][i] for i in range(4) if i!=slot)
        time.sleep(2.5)
        rec["moves"].append(dict(action=action,cells=cells,before=start,stockBefore=data["tools"][slot],stockAfter=stock[slot]))
    frame=game.screen()
    data,_=game.profile()
    left=player.v.moves(frame)
    if action in ("swap","tap") or action in tools:
        rec["moves"][-1]["after"]=left
        if action in tools and data["attempts"][-1]["state"]=="Started":
            assert left==start
    name=f"Frame-{len(rec['moves']):02}.webp"
    frame.save(output/name,quality=93)
    receipt=next(a for a in data["attempts"] if a["seed"]==rec["seed"])
    rec["state"]=receipt["state"]
    if receipt["state"]=="Won":
        assert receipt["firstClear"] and (receipt["awardedCoins"],receipt["awardedStars"])==(50,1)
        rec["after"]=game.wallet(data)
    game.write(path,rec)
    print(rec["state"],"moves left",left,"actions",len(rec["moves"]))
    frame=frame.resize((450,800))
    pen=ImageDraw.Draw(frame)
    font=ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf",13)
    for i in range(9):
        x,first_y=game.point(9,rows,i,rows-1)
        pen.text((x/2-5,first_y/2-42),str(i+1),fill="white",font=font,stroke_width=2,stroke_fill="black")
    for i in range(rows):
        _,y=game.point(9,rows,0,rows-1-i)
        pen.text((5,y/2-7),str(i+1),fill="white",font=font,stroke_width=2,stroke_fill="black")
    frame.save(release.WORK/"ManualBoard.jpg",quality=91)


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("action",choices=("open","look","tap","swap","hammer","axe","ram","atlas","pause","continue","finish","finale"))
    parser.add_argument("cells",nargs="*",type=int)
    parser.add_argument("--level",choices=(3,51,81,100),type=int,default=3)
    parser.add_argument("--save",help="Completed QA save to open for the late-level player session")
    parser.add_argument("--use-current-save",action="store_true",help="Continue the 99-clear QA player already on Home")
    args=parser.parse_args()
    run(args.level,args.action,args.cells,args.save,args.use_current_save)
