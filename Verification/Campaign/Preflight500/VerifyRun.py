"""Cross-check both ordered runs against the Android build outputs and the persisted profile.
Only aggregates and public test hashes are exported. No saved player contents leave staging.
"""
from collections import Counter
import csv
import hashlib
import json
import re
from Report import D, O, P, R, A, load, require, sha, save_csv

def check():
    build=load(P/"Checks/Build.json")
    binary=P/f'GoldenHeart_{build["version"]}_{build["versionCode"]}.apk'
    require(sha(binary)==build["sha256"]==load(P/"Checks/Player.json")["apkSHA256"]==
        load(P/"LDPlayer/Install.json")["installedBaseApkSHA256"],'installed package')
    require(sha(P/'Game/Library/Bee/PlayerScriptAssemblies/Assembly-CSharp.dll')==
        sha(P/'Seq425/Assembly-CSharp.dll')==sha(P/'Live425/Assembly-CSharp.dll'),"Android build input")
    first=load(P/"Seq/Clears.json")
    second=load(P/"Seq425/Clears.json")
    live=load(P/"Live425/Clears.json")
    require(second["runtime"]==live["runtime"]==sha(P/'Live425/Assembly-CSharp.dll'),"Assembly")
    for field in ("routeHash","inputs","pairs","frontier","last","summary"):
        require(first[field]==second[field],"QA and release differ on "+field)
    safe=load(R/"TestProfile/profile.json")
    require(hashlib.sha256(safe['payload'].encode()).hexdigest()==safe['sha256'],"Profile hash")
    p=json.loads(safe["payload"])
    final=load(R/"Final.json")
    require(len(p["attempts"])==500==p["completed"]==p["currentLevel"]==p["stars"] and
        final["status"]=="PASS" and final["coins"]==p["coins"],"Profile totals")
    rewards=p["rewards"]
    require(len(rewards)==10 and {r["key"] for r in rewards if r['chapterChestConfirmed']}==
        {f"chapter-completion/{i}" for i in range(1,11)},"Chest records")
    logs="\n".join(f.read_text(encoding="utf-8",errors="replace") for f in sorted(P.glob("UnityGameplay-*.log")))
    events=re.findall(r"^P500_(OPEN|WON) (\d+) ",logs,re.M)
    require(events==[(verb,str(i)) for i in range(1,501) for verb in ("OPEN","WON")],"Screen order")
    all_hits=Counter()
    events=[]
    families=set()
    last="start"
    levels=Counter()
    playback=load(P/'Playback425/Phases.json')
    require(len(playback)==500,'Playback probes')
    for n,attempt in enumerate(p["attempts"],1):
        figure=load(R/f"Receipts/L{n:03d}.json")
        row=live['summary'][n-1]
        run=P/f"Live425/Chain/Win{n:03d}.json"
        recorded=load(run)
        require(recorded["result"]==row and row['previous']==last,n)
        last=sha(run)
        require(n==row["level"]==figure["level"]==attempt["level"]==attempt["completedAfter"]
            ==attempt["completedBefore"]+1 and attempt["state"]==figure["status"]==row["status"]=="Won",n)
        require(attempt["firstClear"] and not any(attempt["selected"]) and not attempt["toolCommands"] and
            not attempt["continuation"]["count"] and not attempt["continuation"]["receipts"],n)
        require(attempt['awardedStars']==1 and attempt["awardedCoins"]==50+row["reward"] and attempt["livesAfter"]==5,n)
        require(attempt['seed']==row['seed']==figure["seed"] and attempt["config"]==row["definition"]==first["summary"][n-1]["definition"],n)
        require(all(figure[key]==row[key] for key in ("remaining","inputs","charged","terminal"))
                and row["combos"]==figure["pairs"],n)
        # A model step is not a screen phase. GameplayScreen uses the worker only for pure swaps.
        timing=playback[n-1]
        require(timing["raw"]==sum(m["steps"] for m in recorded["actions"]) and
            timing["level"]==n and timing["worker"]==timing["observed"]==figure["steps"],n)
        require(timing["restored"]==timing["phases"] and timing["cart"]==timing["controlCart"],n)
        require((timing["cart"]!=timing["workerCart"])==(timing["observed"]!=timing["phases"]),n)
        families.update(z['family'] for z in load(A/f"C{(n-1)//50+1:02d}_L{n:03d}.json")['obstacles'])
        all_hits.update(row['hits'])
        levels.update(row['hits'].keys())
        events.extend(dict(level=n,event=a,count=b) for a,b in row['hits'].items())
    require(live['last']==last and len(live['summary'])==500,"chain")
    require(sum(v for key,v in all_hits.items() if key.startswith("pair/"))==live['pairs'],"pairs")
    save_csv('PlayerEvents.csv',events)
    save_csv('Playback.csv',playback)
    allissues=load(P/"Playback425/Issues.json")
    require(sum(s["changed"] for s in playback)==len(allissues) and all(not e["repaired"] for e in allissues),"Remaining timing mismatch")
    for filename in ("Phases.json","Issues.json"):
        require(sha(P/'GeometryProposal'/filename)==sha(P/'Playback425'/filename),filename)
    save_csv("PlaybackDifferences.csv",allissues)
    prior=O.parent/'SeekerReview/Coverage'
    seeker=load(P/'Survey425/Updated/Summary.json')
    require(seeker["levels"]==500 and seeker["cases"]==13340 and not seeker["unserved"] and not seeker["faults"],"Seeker probes")
    require(seeker['assembly']==live['runtime'] and sha(P/'Survey425/Updated/Survey.zip')==
        sha(P/'Obstacles/Updated/Survey.zip')==sha(prior/'Updated.zip'),"Seeker control data")
    require(sha(P/'ReleaseChecks/Obstacles/Contacts.json')==sha(P/'Obstacles/Contacts.json'),"Blueprint probes")
    for key,path in [('Row','Row455'),('Payload','Payload')]:
        report=load(P/f'ReleaseChecks/{key}/{path}.json')
        require(report['assemblySha256']==live['runtime'] and report['levelSha256']==live['summary'][454]['definition'],key)
        qa=load(P/f'Obstacles/{path}/{path}.json')
        require(report.get('cases',report.get('samples'))==qa.get('cases',qa.get('samples')),key)
    sites={row["site"]:row for row in csv.DictReader((prior/'Families.csv').open(encoding="utf-8-sig"))}
    proof=[]
    for family in sorted(families):
        key={'millcart':'step/cartTravel','coop':'step/coopShift'}.get(family,'damage/'+family)
        s=sites[family]
        require(levels[key]>0 and s["after_responses"]==s["after_landings"],family)
        proof.append(dict(family=family,openingLevels=s["authored_levels"],event=key,eventLevels=levels[key],
            totalEvents=all_hits[key],seekerLandings=s["after_landings"],respondingLandings=s["after_responses"]))
    save_csv('Families.csv',proof)
    overview=dict(build=build['versionCode'],version=build['version'],apkSHA256=build['sha256'],qaAssembly=first["runtime"],
        androidPlayerAssemblyBeforeLink=live["runtime"],knownChain=first["last"],liveChain=last,
        victoryCount=len(p['attempts']),confirmedChests=len(rewards),openingFamilies=len(families),turnInputs=live['inputs'],
        powerPairs=live["pairs"],typesOfPair=sum(k.startswith("pair/") for k in all_hits),
        screeningCases=seeker['cases'],screeningFlights=seeker['flights'],offLaneRecording="L455 A1 move 5",
        rewardRoundCoins=live['summary'][-1]['reward'],rawModelSteps=sum(v for k,v in all_hits.items() if k.startswith('step/')),
        playedPhases=sum(x['observed'] for x in playback),swapsCompared=sum(x['swaps'] for x in playback),
        playbackDifferences=len(allissues),levelsWithDifferences=sum(bool(x['changed']) for x in playback),
        remainingInIsolatedProposal=sum(x["remaining"] for x in playback),turtleDifferences=[x['level'] for x in playback if x['phases']!=x['observed']])
    (O/"BuildEvidence.json").write_text(json.dumps(overview,indent=2)+"\n",encoding="utf-8")
    print("Release comparisons verified",overview['victoryCount'],"wins,",overview["playedPhases"],"phases",len(overview["turtleDifferences"]),"Turtle differences")
if __name__=="__main__":
    check()
