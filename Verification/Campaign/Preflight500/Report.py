"""Assemble the level ledger from retained evidence. Never generate a result for a missing win."""
import csv
import hashlib
import json
from pathlib import Path
from statistics import median
from collections import Counter
import sys
from PIL import Image, ImageStat

O = Path(__file__).resolve().parent
D = O.parents[2]
A = D/"Unity/Assets/HeartOfTheRain/M47/Data/Levels"
P = Path("F:/HOTR_BuildTemp/Preflight500Release")
R = P/"ScreenRun"
def load(path):
    return json.loads(path.read_bytes())
def sha(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()
def save_csv(name, rows):
    with (O/name).open("w",encoding='utf-8-sig',newline="") as f:
        w=csv.DictWriter(f, fieldnames=rows[0],lineterminator="\n")
        w.writeheader()
        w.writerows(rows)
def require(cond, detail):
    if not cond: raise ValueError(detail)
def rate(n,k):
    if n==500:return "Reward"
    return next(label for limit,label in [(0,"Search required"),(5,"Very hard"),(14,"Hard"),(29,"Challenging"),(44,"Moderate"),(60,"Accessible")] if k<=limit)

def contacts():
    contact=load(P/"Obstacles/Contacts.json")
    out=[]
    for n in sorted({r["level"] for r in contact["trials"]}):
        rows=[e for e in contact["records"] if e["level"]==n]
        trials=[e for e in contact["trials"] if e["level"]==n]
        require(len(trials)==60 and sum(e["lost"] for e in trials)==len(rows),n)
        line=[e for e in rows if e["power"] in (4,5)]
        match=[e for e in rows if e['kind']=='match' and e["gap"] is not None]
        far=[e for e in line if e['gap']>0]
        distant=[e for e in match if e["gap"]>0]
        out.append(dict(level=n,trials=len(trials),allPinsReleased=sum(e['left']==0 for e in trials),
            firstPins=trials[0]['start'],wins=sum(e['Status']=='Won' for e in trials),totalEjections=len(rows),
            straightRocketPins=len(line),offLane=len(far),attemptsOffLane=len({e['runIndex'] for e in far}),
            furthestRocketGap=max((e['gap'] for e in far),default=0),
            matchPins=len(match),beyondAdjacent=len(distant),attemptsDistantMatch=len({e['runIndex'] for e in distant}),
            reference="Confirmed row-5 control" if n==455 else "Geometry flag only"))
    return out

def report(check_only=False):
    first=load(P/"Seq/Clears.json")
    pkg=load(P/"Checks/Player.json")
    build=load(P/"Checks/Build.json")
    require(pkg['apkSHA256']==build['sha256']==sha(P/"GoldenHeart_0.9.236_425.apk"),'APK changed')
    require(len(first['summary'])==len(pkg['levels'])==first["frontier"]==500,'catalog')
    timing=load(P/"Playback425/Phases.json")
    require(len(timing)==500,"missing timing checks")
    previous="start"
    rows=[];hitlist=[];captures=[];chapters=[]
    bp=contacts()
    require(len(bp)==14,'Blueprint levels')
    screens=sorted((R/"Receipts").glob("L???.json"))
    if not check_only:
        require(len(screens)==500 and load(R/"Final.json")["status"]=="PASS", "Unity incomplete")
    for n in range(1,501):
        k=(n-1)//50+1
        key=f"L{n:03d}"
        if n%50==1:survey=load(P/f"Survey{k}.json")
        ref=survey[(n-1)%50]
        definition=A/f"C{k:02d}_{key}.json"
        data=load(definition)
        chain=P/f"Seq/Chain/Win{n:03d}.json"
        result=load(chain)
        known=first['summary'][n-1]
        sample=load(P/f"Difficulty/Trials-0-30/Level{n}.json")
        ticket=load(P/f"Inputs500/Level{n:03d}.json")
        budget=data["movesProposal"]
        require(result['result']==known and known['previous']==previous and known["status"]=="Won",key+" chain")
        previous=sha(chain)
        require(len(result['actions'])==known["inputs"] and known['charged']+known['remaining']==budget,key+" costs")
        require(n==data['globalLevel']==known['level']==ref['level']==sample['level']==ticket["level"]==pkg["levels"][n-1]["level"],key+" level")
        require(sha(definition)==known["definition"]==sample["definition"]==pkg["levels"][n-1]["sha256"]==ref['definition'],key+" source")
        require(first['runtime']==sample["runtime"] and budget==ticket["budget"]==ref["moves"],key+" runtime")
        ts=sample["trials"]
        bystyle=[[t for t in ts if t["combo"]==v] for v in [False,True]]
        require(len(ts)==60 and all(len(g)==30 for g in bystyle) and len({t['seed'] for t in ts})==30,key+" trial pairing")
        require(sorted(t["seed"] for t in bystyle[0])==sorted(t["seed"] for t in bystyle[1]),key+" trial seeds")
        require(all(not t["error"] and t["status"] in ("Won","Out of moves") for t in ts),key+" failed trial")
        successes=[t for t in ts if t["status"]=="Won"]
        lost=[t for t in ts if t["status"]!="Won"]
        wins=[sum(t['status']=='Won' for t in g) for g in bystyle]
        pairs=[sum(len(t['pairs']) for t in g) for g in bystyle]
        common=Counter(goal for t in lost for goal in t['objectives'] if t['objectives'][goal]>0)
        obstacle,count=common.most_common(1)[0] if common else ("",0)
        shortfall=[t["objectives"][obstacle] for t in lost if t["objectives"].get(obstacle,0)>0]
        hits=known['hits']
        hitlist.extend(dict(level=n,event=a,count=b) for a,b in hits.items())
        families=sorted({p["family"] for p in data["obstacles"]})
        for item,field in [('floor','floor/cover'),('petal','petal/change'),('snow','winter/snow'),('snowman','winter/snowman'),('blueprint','winter/pin'),('diamondkey','damage/diamondkey'),('spiketrap','damage/spiketrap'),('fishcapsule','damage/fishcapsule'),('riverfish','damage/riverfish'),('volt','collected/volt'),('cameraBinding','damage/cameraBinding')]:
            if hits.get(field,0) and item not in families:families.append(item)
        stats=dict(level=n,chapter=k,rating=rate(n,len(successes)),authored=data.get("difficulty",""),moves=budget,
            winsOf60=len(successes),objectiveWinsOf30=wins[0],comboWinsOf30=wins[1],
            objectivePairs=pairs[0],comboPairs=pairs[1],medianMovesLeftOnWin=median(t["movesLeft"] for t in successes) if successes else "",
            losses=len(lost),commonUnfinished=obstacle,lossesWithThisGoal=count,
            medianUnfinishedIfPresent=median(shortfall) if shortfall else "",
            goals=" / ".join(f"{key} {v}" if v else key for key,v in known["goals"].items()),families=" / ".join(families),
            cells=ref["cells"],reference=ref["scope"],knownCharged=known["charged"],knownPairs=known["combos"],
            knownCoins=known['reward'],route=ticket['source'])
        require((len(successes)==0)==(ticket['source']=="search"),key+" win source")
        pins=next((x for x in bp if x["level"]==n),None)
        stats["offLaneRocketPins"]=pins["offLane"] if pins else 0
        phase=timing[n-1]
        require(phase['level']==n,key+" timing")
        stats["swapsWithPlaybackDifferences"]=phase['changed']
        stats["turtleTimingLost"]=int(phase["cart"] and not phase["workerCart"])
        stats["referenceFrame"]=""
        if n>400:
            frame=load(D/f"Verification/Evidence/MatchVillains237/Derived/Campaign401_500/Layouts/Level{n}.json")["reviewed_source"]
            require(frame["file"].startswith('Verification/Evidence/') and sha(D/frame["file"])==frame['sha256'].lower(),key+" original")
            stats["referenceFrame"]="../../"+frame["file"].removeprefix('Verification/')
        if n<=len(screens):
            f=screens[n-1]
            screen=load(f)
            require(f.stem==key and screen['level']==screen['completed']==n and screen['status']=='Won',key+" Unity victory")
            require(screen["seed"]==ticket["seed"]%(2**32) and screen["terminal"]==ticket["actions"][-1]["after"] and
                screen["source"]==ticket["source"] and screen["inputs"]==len(ticket["actions"])==screen["settled"],key+" replay")
            require(screen['charged']+screen["remaining"]==budget and screen["remaining"]==ticket['remaining'] and
                screen["inputs"]-screen["charged"]==int(n in (12,17,22,29)),key+" cost")
            stats.update(unityStatus=screen["status"],unityCharged=screen['charged'],unityLeft=screen["remaining"],
                unityInputs=screen["inputs"],unityPairs=screen["pairs"],guided=screen["guided"],unitySteps=screen["steps"],
                unitySeed=screen["seed"],unityEnd=screen["terminal"])
            picture=R/f"Openings/{key}.png"
            if not check_only:
                with Image.open(picture) as im:
                    require(im.size==(720,1600) and max(ImageStat.Stat(im).stddev)>10,key+" screenshot")
                    im.load()
            captures.append(dict(level=n,receipt=sha(f),image=sha(picture),route=sha(P/f"Inputs500/Level{n:03d}.json"),definition=known["definition"],knownChain=previous))
        rows.append(stats)
    require(previous==first['last'] and first["inputs"]==sum(s["inputs"] for s in first['summary']),"final chain")
    for k in range(1,11):
        sub=rows[(k-1)*50:k*50]
        chapters.append(dict(chapter=k,first=sub[0]["level"],last=sub[-1]["level"],
            visibleWins=sum(x["winsOf60"] for x in sub),noWins=sum(x['winsOf60']==0 for x in sub),
            oneToFive=sum(0<x['winsOf60']<=5 for x in sub),pairs=sum(x.get('unityPairs',0) for x in sub)))
    print("Validated",len(screens),"Unity wins,",len(rows),"ordered model wins,",sum(r["winsOf60"] for r in rows),"trial wins")
    print(Counter(r['rating'] for r in rows))
    print("Chapters",[(r["visibleWins"],r['noWins']) for r in chapters])
    print("Unity totals",{x:sum(r.get(x,0) for r in rows) for x in ['unityCharged','unityInputs','unityPairs','guided','unitySteps']})
    if check_only:return
    save_csv('Levels.csv',rows)
    save_csv('Chapters.csv',chapters)
    save_csv('BlueprintContacts.csv',bp)
    save_csv('Evidence.csv',captures)
    save_csv('Events.csv',hitlist)
    (O/"levels.js").write_text("const levels="+json.dumps(rows,ensure_ascii=False,separators=(',',':'))+";\n",encoding="utf-8")
if __name__=="__main__":
    report("--partial-check" in sys.argv)
