"""Build the level-by-level release record from the Android inputs and native playthrough."""
from pathlib import Path
import csv
import hashlib
import json
import os
import re
import shutil

from PIL import Image, ImageDraw, ImageFont
from urllib.parse import quote

CODE=int(os.environ.get("HOTR_CAMPAIGN_QA_BUILD","371"))
HERE=Path(__file__).resolve().parent.with_name(f"Release{CODE}")
WORK=Path(f"E:/HOTR_BuildTemp/CampaignRelease{CODE}")


def put(path,data):
    path.write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n",encoding="utf8")


def open_json(path):
    return json.loads(path.read_bytes())


def references(packaged):
    campaign=HERE.parent
    draft=campaign/"Chapter2Draft"
    with (campaign/"PlayerReview001_100/ReferenceOpenings.csv").open(encoding="utf-8-sig",newline="") as source:
        rows=list(csv.DictReader(source))
    evidence={}
    for row in rows:
        n=int(row["level"])
        board=packaged[n-1]
        original=HERE.parents[2]/row["reference screenshot (project relative)"]
        assert hashlib.sha256(original.read_bytes()).hexdigest()==row["screenshot SHA256"]
        assert [board[k] for k in ("columns","rows","cells","moves")]==[int(row[k]) for k in ("game columns","game rows","game active cells","game moves")]
        evidence[n]=dict(link=quote(os.path.relpath(original,HERE).replace(os.sep,"/")),
            comparison=row["comparison"],difference=row["documented difference"],goals=json.loads(row["game goals"]))
    for manifest,gallery in ((draft/"Review051_072/CaptureManifest.json","../Chapter2Draft/Review051_072/Comparison.html"),
                             (draft/"ReferenceReview073_100/SourceAudit.json","../Chapter2Draft/Comparison.html")):
        for row in open_json(manifest)["levels"]:
            n=row["level"]
            assert n not in evidence and packaged[n-1]["sha256"]==row["definitionSHA256"]
            evidence[n]=dict(link=f"{gallery}#level{n}",comparison="Owner-reviewed opening" if n<=72 else "Technical visual review")
    assert set(evidence)==set(range(1,101))
    return evidence


def gallery(first):
    # Use the full native player opening, including the HUD and any first-encounter card.
    width,height=156,290
    sheet=Image.new("RGB",(width*5,height*4),"#183348")
    pen=ImageDraw.Draw(sheet)
    font=ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf",14)
    for i in range(20):
        n=first+i
        x,y=(i%5)*width,(i//5)*height
        with Image.open(WORK/"Native"/f"L{n:03}-Opening.png") as frame:
            im=frame.convert("RGB")
            im.thumbnail((width-6,height-23),Image.Resampling.LANCZOS)
            sheet.paste(im,(x+(width-im.width)//2,y+2))
        pen.text((x+6,y+height-20),f"Level {n}",fill="#fff4d2",font=font)
    path=HERE/f"Openings-{first:03}-{first+19:03}.jpg"
    sheet.save(path,quality=90,optimize=True)
    return path.name


def main():
    finished=open_json(HERE/"Completed.json")
    assert finished["firstClears"]==100 and finished["chapterChests"]==[True,True]
    assert (finished["wallet"]["coins"],finished["wallet"]["stars"])==(8250,100)
    native=open_json(WORK/"Native/FullCampaign.json")
    assert native["status"]=="PASS" and native["frontierAt100"]
    assert [s["level"] for s in native["levels"]]==list(range(1,101))
    assert (native["coins"],native["stars"])==(8250,100)
    shutil.copyfile(WORK/"Native/FullCampaign.json",HERE/"NativeCampaign.json")
    packaged=open_json(HERE/"PackagedLevels.json")["levels"]
    reference=references(packaged)
    assessments=(HERE.parent/"PlayerReview001_100/Difficulty.md").read_text(encoding="utf8")
    ratings={int(n):rating for n,rating in re.findall(r"^\| \[(\d+)\]\([^\n]+?\) \| ([^|]+?) \|", assessments, re.M)}
    assert set(ratings)==set(range(1,101))
    rows=[]
    md=["# Levels 1–100 on the signed Android build","",
        "A fresh player cleared all 100 levels in sequence using planned moves sent through the signed app’s touch controls. Each record includes the inputs, rendered move counters and settled rewards. The opening galleries show the Unity GameplayScreen. Difficulty ratings come from the earlier player-chosen review of the same level definitions. [Final Android save totals](Completed.json) · [Player difficulty notes](../PlayerReview001_100/Difficulty.md) · [Reference and approved board differences](../PlayerReview001_100/Reference.md)",""]
    for first in range(1,101,20):
        path=gallery(first)
        md+= [f"[Unity openings {first}–{first+19}]({path})",""]
    md+=["| Level | Goals | Player difficulty | Move limit | Actions | Moves left | Android evidence | Match Villains opening |",
         "| ---: | --- | --- | ---: | ---: | ---: | --- | --- |"]
    for n,pkg,editor in zip(range(1,101),packaged,native["levels"],strict=True):
        path=HERE/"Stages"/f"L{n:03}.json"
        stage=open_json(path)
        assert stage["level"]==pkg["level"]==n and stage["status"]=="Won"
        assert stage["definitionSHA256"]==pkg["sha256"]==editor["definition"]
        assert stage["after"]["completed"]==n and (stage["rewardCoins"],stage["rewardStars"])==(50,1)
        assert (editor["coinsGranted"],editor["starsGranted"])==(50,1)
        last=stage["inputs"][-1]
        assert all(g["count"]==0 for g in last["remainingGoals"])
        assert stage["movesAvailable"]==pkg["moves"]==editor["movesAvailable"]
        assert (stage["columns"],stage["rows"])==(pkg["columns"],pkg["rows"])
        links=[(label,stage[key]) for label,key in (("Preview","preview"),("Board","opening"),("Clear","terminalScreen"))]
        assert all((HERE/p).exists() for _,p in links)
        links.append(("Touches",path.relative_to(HERE).as_posix()))
        goals=", ".join(f"{g['count']} {g['family']}" for g in stage["goals"])
        ref=reference[n]
        if n<=50:
            assert {g["family"]:g["count"] for g in stage["goals"]}==ref["goals"]
        rows.append(dict(level=n,goals=stage["goals"],difficulty=ratings[n],moves=stage["movesAvailable"],movesLeft=last["movesExpected"],
                         actions=len(stage["inputs"]),resent=sum(a.get("resends",0) for a in stage["inputs"]),
                         confirmedAfterReconnect=sum(bool(a.get("confirmedAfterReconnect")) for a in stage["inputs"]),
                         sha256=pkg["sha256"],source=links[-1][1],reference=ref))
        md.append(f"| {n} | {goals} | {ratings[n]} | {pkg['moves']} | {len(stage['inputs'])} | {last['movesExpected']} | "+
                  " · ".join(f"[{label}]({p})" for label,p in links)+f" | [{ref['comparison']}]({ref['link']}) |")
    (HERE/"Levels.md").write_text("\n".join(md)+"\n",encoding="utf8")
    put(HERE/"Levels.json",dict(levels=rows,androidWins=len(rows),completedGoals=True,
        totalActions=sum(r["actions"] for r in rows),firstClearCoins=5000,firstClearStars=100))


if __name__=="__main__":
    main()
