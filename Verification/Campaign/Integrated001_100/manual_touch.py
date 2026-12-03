"""Record player-chosen touches on the signed feature device. Coordinates are one-based from the top left."""
import argparse
import json
import time
from PIL import Image
import play_device as game


def main():
    parser=argparse.ArgumentParser()
    slots={"hammer":0,"axe":1,"ram":2,"atlas":3}
    parser.add_argument("action",choices=["start","tap","swap","look","continue","finish",*slots])
    parser.add_argument("cells",nargs="*",type=int)
    parser.add_argument("--level",type=int,default=2)
    parser.add_argument("--final",action="store_true")
    args=parser.parse_args()
    game.ADB[2]="127.0.0.1:5563"
    game.identity()
    n=args.level
    root=game.HERE/"Final362/Late" if args.final else game.HERE/("Features" if n==2 else "LateChapter")
    board=json.loads((game.HERE/"PackagedLevels.json").read_bytes())["levels"][n-1]
    assert board["level"]==n
    cols,rows=board["columns"],board["rows"]
    game.IMAGES=root/f"ManualLevel{n:03}"
    record=root/f"ManualLevel{n:03}.json"
    row=json.loads(record.read_bytes()) if record.exists() else {"level":n,"inputs":[]}
    if args.action=="start":
        player=game.Play()
        active,before=player.enter(n,row)
        row.update(seed=active["seed"],definitionSHA256=active["config"],before=game.wallet(before))
        image=player.wait(n,"ManualOpening",lambda im:player.v.moves(im)==board["moves"],55)
        row["opening"]=game.capture(image,n,"Opening")
    elif args.action=="finish":
        assert row["state"]=="Won"
        balance=row["continues"][-1]["after"] if row.get("continues") else row["before"]
        settled={"seed":row["seed"],"before":balance}
        game.Play().finish(n,settled)
        row["settlement"]={k:v for k,v in settled.items() if k not in ("before","seed")}
        image=game.screen()
    elif args.action=="continue":
        play=game.Play();before,_=game.profile()
        active=next(a for a in before["attempts"] if a["seed"]==row["seed"] and a["state"]=="Started")
        reference=Image.open(game.HERE/"Images/L030-ContinueOffer.webp").convert("RGB")
        offer=play.wait(n,"ManualContinue",lambda im:play.v.distance(im,reference,[(165,917,740,1031),(301,354,672,435)])<25,30)
        rec={"before":game.wallet(before),"offer":game.capture(offer,n,"ContinueOffer")}
        game.tap(450,981)
        image=play.wait(n,"FiveExtraMoves",lambda im:play.v.moves(im)==5,45)
        after,_=game.profile()
        same=next(a for a in after["attempts"] if a["id"]==active["id"])
        assert same["state"]=="Started" and same["seed"]==active["seed"] and len(after["attempts"])==len(before["attempts"])
        assert before["coins"]-after["coins"]==900 and all(game.wallet(before)[k]==game.wallet(after)[k] for k in game.wallet(before) if k!="coins")
        rec.update(after=game.wallet(after),addedMoves=5,sameAttempt=True,board=game.capture(image,n,"FiveExtraMoves"))
        row.setdefault("continues",[]).append(rec)
    elif args.action in slots:
        play=game.Play();before,_=game.profile()
        slot=slots[args.action];key=args.action+"s" if args.action!="atlas" else "atlasUses"
        assert before["tools"][slot]>0
        if args.action=="atlas":assert not args.cells
        else:assert len(args.cells)==2 and 1<=args.cells[0]<=cols and 1<=args.cells[1]<=rows
        assert any(a["seed"]==row["seed"] and a["state"]=="Started" for a in before["attempts"])
        remaining=play.v.moves(game.screen())
        game.tap((113,282,453,625)[slot],1463);time.sleep(.9)
        rec={"cells":args.cells,"movesBefore":remaining,"stockBefore":before["tools"][slot]}
        if args.cells:
            target=game.point(cols,rows,args.cells[0]-1,rows-args.cells[1])
            game.tap(*target)
        time.sleep(4)
        after,_=game.profile();image=game.screen()
        rec.update(stockAfter=after["tools"][slot],screen=game.capture(image,n,args.action.title()+str(len(row.get(key,[]))+1)))
        assert rec["stockAfter"]==rec["stockBefore"]-1
        assert all(i==slot or a==b for i,(a,b) in enumerate(zip(before["tools"],after["tools"])))
        receipt=next(a for a in after["attempts"] if a["seed"]==row["seed"])
        row["state"]=receipt["state"]
        if row["state"]=="Won":
            assert receipt["awardedStars"]==1 and receipt["awardedCoins"]==50
            row["after"]=game.wallet(after)
        else:
            assert remaining==play.v.moves(image)
        row.setdefault(key,[]).append(rec)
    else:
        profile,_=game.profile()
        if args.action!="look":
            assert game.in_game() and any(a["seed"]==row["seed"] and a["state"]=="Started" for a in profile["attempts"])
            assert all(1<=value<=maximum for value,maximum in zip(args.cells,[cols,rows,cols,rows]))
            points=[game.point(cols,rows,args.cells[i]-1,rows-args.cells[i+1]) for i in range(0,len(args.cells),2)]
            if args.action=="swap":
                assert len(points)==2 and abs(args.cells[2]-args.cells[0])+abs(args.cells[3]-args.cells[1])==1
                game.adb("shell","input","swipe",*points[0],*points[1],145)
            else:
                assert len(points)==1
                game.tap(*points[0])
            time.sleep(4.5)
            row["inputs"].append(dict(action=args.action,cells=args.cells,pixels=points))
        image=game.screen()
        if args.action!="look":
            row["inputs"][-1]["screen"]=game.capture(image,n,"Move"+str(len(row["inputs"])).zfill(2))
        profile,_=game.profile()
        receipt=next(a for a in reversed(profile["attempts"]) if a["seed"]==row["seed"])
        row["state"]=receipt["state"]
        if receipt["state"]=="Won":
            assert profile["completed"]==n and receipt["awardedCoins"]==50 and receipt["awardedStars"]==1
            row["after"]=game.wallet(profile)
    game.write(record,row)
    image.thumbnail((388,690))
    image.save(game.WORK/"ManualPlayer.png")
    print(row.get("state","Started"),len(row["inputs"]),flush=True)


if __name__=="__main__":main()
