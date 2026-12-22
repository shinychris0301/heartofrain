"""Publish the release 421 player attempts and winning replay receipts."""

import argparse
from concurrent.futures import ThreadPoolExecutor
import csv
import hashlib
import json
from pathlib import Path
import re
import zipfile

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
MODEL = Path("E:/HOTR_BuildTemp/CampaignPlayerPass300")
RUNS = Path("E:/HOTR_BuildTemp/PlayerPass151_300")


def load(p):
    return json.loads(p.read_bytes())


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def write(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")


def pack_routes():
    base = MODEL/"Routes001_150"
    archive_path = HERE/"WinningRoutes001_150.zip"
    with zipfile.ZipFile(archive_path, "w", zipfile.ZIP_DEFLATED) as archive:
        for n in range(1,151):
            name = f"Level{n:03d}.json"
            row = load(base/"Verified"/name)
            choices = load(base/"Inputs"/name)["routes"]
            repair = base/"Recovered"/name
            if repair.exists():
                choices.append(load(repair))
            choice = next(c for c in choices if c["source"] == row["source"] and c["seed"] == row["seed"] and len(c["actions"]) == row["actions"])
            archive.writestr(name,json.dumps(choice,separators=(",",":")))


def publish_routes():
    base, checked = MODEL/"Routes001_150", MODEL/"Replay001_150"
    later = MODEL/"Routes151_300"
    older, final = [], []
    assert "inputs=150 errors=0" in (checked/"Unity-0.log").read_text(encoding="utf-8",errors="replace")
    late_log = next(later.glob("verify-*.log"))
    assert "routes=452 faults=0" in late_log.read_text(encoding="utf-8",errors="replace")
    for n in range(1,151):
        name=f"Level{n:03d}.json"
        row,independent=load(base/"Verified"/name),load(checked/"Verified"/name)
        assert all(row[k]==independent[k] for k in ("actions","seed","budget","movesLeft","terminalFingerprint","checkpointChecks"))
        row["originalStoredFingerprintsAvailable"]=any(m.get("before") or m.get("after") for m in load(base/"Inputs"/name)["routes"][0]["actions"])
        older.append(row)
    for name in sorted((later/"Verified").glob("*.json")):
        final.append(dict(inputName=name.name, **load(name)))
    assert len(final)==452 and {r["level"] for r in final}==set(range(151,301))
    result={"engine":"2022.3.62f3","earlyUnityLogSHA256":sha(checked/"Unity-0.log"),
            "laterUnityLogSHA256":sha(late_log),"earlyInputArchiveSHA256":sha(HERE/"WinningRoutes001_150.zip"),
            "earlyLevels":older,"laterArchivedInputs":final}
    write(HERE/"WinningRouteChecks.json",result)


def checked_image(path):
    with Image.open(path) as src:
        assert src.size==(720,1600),path
        image=src.convert("RGB")
    a=np.asarray(image)
    mask=(a[:,:,0]>245)&(a[:,:,1]<12)&(a[:,:,2]>245)
    if mask.any():
        horizontal=mask[:,:-4]&mask[:,1:-3]&mask[:,2:-2]&mask[:,3:-1]&mask[:,4:]
        assert not (horizontal[:-4]&horizontal[1:-3]&horizontal[2:-2]&horizontal[3:-1]&horizontal[4:]).any(),path
    return image


def build_level(item):
    folder,n,row=item
    actions=row["inputs"]
    assert not row["error"] and not row["errors"] and row["terminalCallbacks"]==1,n
    free=row["freeTutorialActions"]
    assert len(actions)==row["accepted"]==row["settled"]==row["budget"]-row["movesLeft"]+free,n
    assert [a["movesLeft"] for a in actions]==[row["budget"]]*free+list(range(row["budget"]-1,row["movesLeft"]-1,-1)),n
    assert row["hudChecks"]==len(actions)+1 and row["rendererChecks"]>len(actions) and row["minimumSprites"]>0,n
    assert row["artworkChecks"]==row["goalLabelChecks"]==row["hudChecks"]*len(row["remaining"]),n
    assert row["definitionSHA256"]==sha(ROOT/f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C{(n-1)//50+1:02d}_L{n:03d}.json"),n
    assert row["status"] in ("Won","Out of moves","No legal moves"),n
    assert (row["status"]=="Won")==all(g["count"]==0 for g in row["remaining"]),n
    for a in actions:
        distance=abs(a["ax"]-a["bx"])+abs(a["ay"]-a["by"])
        assert (a["kind"],distance) in (("tap",0),("swap",1),("atlas",0)),(n,a)
    plate=Image.new("RGB",(810,600))
    frames={}
    for index,name in enumerate(("Opening","Terminal","Result")):
        raw=folder/f"{name}{n}.png"
        frames[name]=sha(raw)
        image=checked_image(raw)
        plate.paste(image.resize((270,600),Image.Resampling.LANCZOS),(270*index,0))
    output=HERE/"Screens"/f"Level{n:03d}.webp"
    plate.save(output,"WEBP",quality=81,method=4)
    timed = row["normalSpeedPhase"]
    if timed:
        raw=folder/f"Motion{n}.png"
        image=checked_image(raw)
        name=HERE/"Screens"/f"Level{n:03d}-Motion.webp"
        image.save(name,"WEBP",quality=81,method=4)
        frames["Motion"]=sha(raw)
    return dict(level=n,outcome=row["status"],budget=row["budget"],movesLeft=row["movesLeft"],
                accepted=row["accepted"],freeTutorialActions=free,minimumSprites=row["minimumSprites"],hudChecks=row["hudChecks"],
                rendererChecks=row["rendererChecks"],goalLabelChecks=row["goalLabelChecks"],terminalFingerprint=row["terminalFingerprint"],
                normalSpeedFirstTurnSeconds=row["normalSpeedFirstTurnSeconds"],normalSpeedPhase=timed,rawPngSHA256=frames,plateSHA256=sha(output))


def publish_screens(paths,parity):
    sources={}
    granted={}
    for folder in paths:
        content=(folder/"Unity.log").read_text(encoding="utf-8",errors="replace")
        observed={int(n) for n in re.findall(r"^LIVE_PLAYER_LEVEL (\d+) .* errors=0\s*$",content,re.M)}
        sources[folder.name]={"logSHA256":sha(folder/"Unity.log"),"sourceHashes":load(folder/"SourceInputs.json")}
        for path in folder.glob("Level*.json"):
            result=load(path)
            n=result["level"]
            if n in observed and not result["error"] and not result["errors"]:
                granted[n]=(folder,n,result)
    assert sorted(granted)==list(range(1,151)),sorted(set(range(1,151))-granted.keys())
    (HERE/"Screens").mkdir(exist_ok=True)
    with ThreadPoolExecutor(max_workers=3) as executor:
        rows=list(executor.map(build_level,[granted[n] for n in sorted(granted)]))
    with zipfile.ZipFile(HERE/"PlayerAttempts001_150.zip","w",zipfile.ZIP_DEFLATED) as archive:
        for n,(folder,_,result) in sorted(granted.items()):
            archive.write(folder/f"Level{n}.json",f"Level{n:03d}.json")
    verified=load(parity)
    assert verified["levels"]==150 and verified["actions"]==sum(r["accepted"] for r in rows)
    assert verified["terminalFingerprints"]==[r["terminalFingerprint"] for r in rows]
    with (HERE/"PlayerResults.csv").open("w",encoding="utf-8",newline="") as stream:
        keys=list(rows[0])[:-2]
        writer=csv.DictWriter(stream,fieldnames=keys,extrasaction="ignore")
        writer.writeheader()
        writer.writerows(rows)
    write(HERE/"GameplayScreenChecks.json",dict(engine="2022.3.62f3",runs=sources,
          modelParitySHA256=sha(parity),attemptsSHA256=sha(HERE/"PlayerAttempts001_150.zip"),levels=rows))
    cards=[]
    for r in rows:
        n=r["level"];name=f"Screens/Level{n:03d}.webp"
        cards.append(f"<figure><a href='{name}'><img loading='lazy' src='{name}' alt='Level {n} opening, terminal board and result'></a><figcaption>Level {n} · {r['outcome']} · {r['movesLeft']} moves left</figcaption></figure>")
    (HERE/"Gallery.html").write_text("<!doctype html><meta charset=utf-8><title>Campaign player attempts 1–150</title>"
       "<style>body{font:16px system-ui;margin:2em;background:#faf9f5;color:#282828}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,360px),1fr));gap:18px}figure{margin:0}img{width:100%;height:auto}figcaption{padding:5px 0}</style>"
       "<h1>Campaign player attempts 1–150</h1><p>Each image shows the real Unity opening, settled board and result, from left to right. Select an image to enlarge it.</p><main>"
       +"".join(cards)+"</main>",encoding="utf-8")


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode",choices=("pack","routes","screens"))
    parser.add_argument("--runs",nargs="+",type=Path,default=[RUNS/f"Release421{i}" for i in ("A","B","C","Lessons","Locker")])
    parser.add_argument("--parity",type=Path,default=RUNS/"Release421FirstParity/ModelParity.json")
    args=parser.parse_args()
    if args.mode=="pack":
        pack_routes()
    elif args.mode=="routes":
        publish_routes()
    else:
        publish_screens(args.runs,args.parity)
