"""Join the signed APK, real Android clears, Unity playthrough and earlier personal difficulty judgments."""
import csv
import hashlib
import json
import re
import shutil
from pathlib import Path

import numpy as np
from PIL import Image,ImageDraw,ImageFont

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
WORK=Path("E:/HOTR_BuildTemp/IntegratedCampaign361")


def digest(path):
    with path.open("rb") as stream:return hashlib.file_digest(stream,"sha256").hexdigest()


def load(path):return json.loads(path.read_bytes())


def make_gallery(levels,screen="opening"):
    canvas=Image.new("RGB",(1000,774),(247,247,244))
    draw=ImageDraw.Draw(canvas)
    font=ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf",17)
    for offset,row in enumerate(levels):
        path=row[screen] if screen in row else row["images"][screen]["path"]
        image=Image.open(HERE/path).convert("RGB")
        image.thumbnail((195,347),Image.Resampling.LANCZOS)
        x=offset%5*200+(200-image.width)//2
        y=offset//5*387
        canvas.paste(image,(x,y+31))
        draw.text((offset%5*200+6,y+3),f"Level {row['level']}  ·  {row['columns']} × {row['rows']}",font=font,fill=(31,47,49))
    label={"opening":"Levels","preview":"Previews","terminalScreen":"Clears","nativeOpening":"Boards"}[screen]
    path=HERE/"Gallery"/f"{label}{levels[0]['level']:03}-{levels[-1]['level']:03}.jpg"
    path.parent.mkdir(exist_ok=True)
    canvas.save(path,quality=89,optimize=True)
    return path


def report():
    build=load(HERE/"Build.json")
    pkg=load(HERE/"PackagedLevels.json")
    upgrade=load(HERE/"Upgrade.json")
    assert build["versionCode"]==362 and pkg["apkSHA256"]==build["sha256"]
    assert upgrade["apkSHA256"]==load(HERE/"Candidate361/Build.json")["sha256"]
    for branch in ("Fresh","Returning","Late"):
        transition=load(HERE/"Final362"/branch/"Upgrade.json")
        assert transition["apkSHA256"]==build["sha256"] and transition["saveBeforeInstall"]==transition["saveAfterInstall"]
    direct=load(HERE/"Final362/DirectUpgrade/Upgrade.json")
    assert direct["installedVersionCode"]==build["versionCode"] and direct["apkSHA256"]==build["sha256"]
    assert direct["saveBeforeInstall"]==direct["saveAfterInstall"] and direct["afterLaunch"]["completed"]==50
    boundary = load(HERE / "Final362/Fresh/ChapterBoundary.json")
    assert boundary["completed"] == 50 and boundary["nextLevel"] == 51
    assert (HERE / boundary["preview"]).is_file() and boundary["attemptHistoryUnchanged"]
    chapter_ad = load(HERE / "Final362/Fresh/ChapterInterstitial.json")
    assert chapter_ad["walletAfter"] == boundary["wallet"] and chapter_ad["openedNextPreview"] == boundary["preview"]
    end=load(HERE/"Final362/Late/Stages/L100.json")
    assert end["status"]=="Won" and end["frontierRepeatedWithoutGrant"]
    ending_ad = load(HERE / "Final362/Late/FinalInterstitial.json")
    assert ending_ad["foregroundAfterClose"] == "UnityPlayerActivity" and ending_ad["reopenedWithoutGrant"]
    assert ending_ad["level"] == 100 and ending_ad["automaticNotice"] == end["automaticFrontier"]
    chapter_ad_levels = {chapter_ad["level"], ending_ad["level"]}
    assert chapter_ad_levels == {50, 100}
    native=load(HERE/"NativeCampaign.json")
    assert native["status"]=="PASS" and native["completed"]==100 and native["frontierAt100"]
    personal=(HERE.parent/"PlayerReview001_100/Difficulty.md").read_text(encoding="utf-8-sig")
    ratings=dict((int(n),difficulty.strip()) for n,difficulty in re.findall(r"^\| \[(\d+)\]\([^\n]+?\) \| ([^|]+?) \|",personal,re.M))
    assert len(ratings)==100
    personal_files=[HERE.parent/"PlayerReview001_100/ManualResults.json",
                    HERE.parent/"Chapter2Draft/PlayerReview051_100/ManualBoards/ManualResults.json"]
    personal_boards={item["level"]:item for file in personal_files for item in load(file)["levels"]}
    previews=load(HERE/"NativeGoalArt.json")
    goals=previews["artwork"]
    assert previews["levels"]==100 and len(goals)==259
    unobstructed=load(HERE/"NativeOpenings.json")["levels"]
    source_refs=HERE.parent/"PlayerReview001_100/ReferenceOpenings.csv"
    first=list(csv.DictReader(source_refs.open(encoding="utf-8-sig")))
    assert len(first)==50 and all(digest(ROOT/r["reference screenshot (project relative)"])==r["screenshot SHA256"] for r in first)
    late=load(HERE.parent/"Chapter2Draft/ReferenceReview073_100/SourceAudit.json")["levels"]
    prev=load(HERE.parent/"Chapter2Draft/Review051_072/CaptureReport.json")["levels"]
    approved_sha={r["level"]:r["definitionSHA256"] for r in prev+late}
    records=[]
    total_inputs=total_resends=0
    text=["# Signed Android campaign playthrough","",
        "Each row links the preview, the player-facing opening and the frame sampled when the signed app recorded the first clear. Board links show the authored opening in Unity’s GameplayScreen with teaching panels hidden. During a cascade the visible HUD can still show the preceding count. The saved receipt and the settled model record completion. The difficulty column comes from the player-chosen attempt on the same definition. The integration runs used the Unity model to select routes and sent them through the game controls. [Player notes and outcomes](../PlayerReview001_100/Difficulty.md)","",
        "The fresh Android profile played levels 1–50. A returning profile with its first chapter complete played 51–81. A third profile entered 81 from the native level-80 checkpoint and supplied the 82–100 clears. Every Android result below required a new first-clear receipt on the signed APK. [Level 80 checkpoint](LateChapter/Checkpoint.json) · [Hands-on level 81](Final362/Late/ManualLevel081.md)","",
        "| Level | Board | Objectives | Budget | Android inputs | Moves left | Personal difficulty | Screens |",
        "| ---: | --- | --- | ---: | ---: | ---: | --- | --- |"]
    for n,(asset,v) in enumerate(zip(pkg["levels"],native["levels"],strict=True),1):
        filename=f"L{n:03}.json"
        candidates=[HERE/"Final362"/branch/"Stages"/filename for branch in ("Fresh","Returning","Late")]
        completed=[(path,load(path)) for path in candidates if path.is_file()]
        stage,r=next((path,row) for path,row in completed if row.get("status")=="Won")
        assert r["level"]==asset["level"]==v["level"]==n and r["status"]=="Won"
        assert r["definitionSHA256"]==asset["sha256"]==v["definition"] and r["before"]["completed"]==n-1 and r["after"]["completed"]==n
        assert personal_boards[n]["sourceSHA256"]==asset["sha256"]
        if n>50:assert approved_sha[n]==asset["sha256"]
        assert r["rewardCoins"]==v["coinsGranted"]==50 and r["rewardStars"]==v["starsGranted"]==1
        assert r["before"]["starting"]==r["after"]["starting"] and r["before"]["tools"]==r["after"]["tools"]
        assert r["after"]["lives"]>=r["before"]["lives"]
        assert r["movesAvailable"]==v["movesAvailable"]==asset["moves"] and len(r["inputs"]) and r["inputs"][-1]["remainingGoals"]
        assert all(g["count"]==0 for g in r["inputs"][-1]["remainingGoals"])
        objective_map=lambda items:{i["family"]:i["count"] for i in items}
        assert objective_map(r["goals"])==objective_map([g for g in goals if g["level"]==n])
        images={}
        for key in ("opening","preview","terminalScreen"):
            p=HERE/r[key]
            with Image.open(p) as im:
                assert im.size==(900,1600)
                rgb=np.asarray(im.convert("RGB"))
                missing=int(((rgb[:,:,0]>245)&(rgb[:,:,1]<10)&(rgb[:,:,2]>245)).sum())
                if key!="terminalScreen":assert missing<150,f"Possible missing material on L{n} {key}: {missing} pixels"
                images[key]=dict(path=r[key],sha256=digest(p),saturatedMagentaPixels=missing)
        inputs=len(r["inputs"]);resends=sum(a["resends"] for a in r["inputs"]);total_inputs+=inputs;total_resends+=resends
        spare=r["inputs"][-1]["movesExpected"]
        items=", ".join(f"{g['count']} {g['family']}" for g in r["goals"])
        clean=unobstructed[n-1]
        assert clean["level"]==n and clean["config"]==asset["sha256"]
        assert (clean["seed"],clean["fingerprint"])==(personal_boards[n]["seed"],personal_boards[n]["openingFingerprint"])
        text.append(f"| [{n}]({r['opening']}) | {asset['columns']} × {asset['rows']} | {items} | {asset['moves']} | {inputs} | {spare} | {ratings[n]} | [Preview]({r['preview']}) · [Board]({clean['image']}) · [Clear]({r['terminalScreen']}) |")
        records.append(dict(level=n,opening=r["opening"],nativeOpening=clean["image"],columns=asset["columns"],rows=asset["rows"],images=images,
                            receipt=stage.relative_to(HERE).as_posix(),
                            definitionSHA256=asset["sha256"],androidSeed=r["seed"],unitySeed=v["seed"],androidInputs=inputs,
                            androidSpare=spare,unitySpare=v["movesLeft"],repeatGestures=resends,difficulty=ratings[n],
                            rewardCoins=r["rewardCoins"],rewardStars=r["rewardStars"],
                            loadingRetries=len(r.get("loadingRetries",[])),
                            interstitial=bool(r.get("interstitialSeen")) or n in chapter_ad_levels))
    assert len(records)==100
    gallery=["# Campaign screenshots","","Each group shows ten consecutive levels. The Android screens show the player-facing preview, opening and first clear. Some last-move captures show a cascade still animating. The Unity board captures show every authored opening with the tutorial panel hidden. [Individual screenshots](../Levels.md)","","| Levels | Android preview | Android opening | Unity board | Android first clear |","| --- | --- | --- | --- | --- |"]
    for index in range(0,len(records),10):
        group=records[index:index+10]
        preview,opening,board,terminal=[make_gallery(group,screen).name for screen in ("preview","opening","nativeOpening","terminalScreen")]
        gallery.append(f"| {group[0]['level']}–{group[-1]['level']} | [Previews]({preview}) | [Openings]({opening}) | [Boards]({board}) | [Clears]({terminal}) |")
    (HERE/"Gallery/README.md").write_text("\n".join(gallery)+"\n",encoding="utf8")
    (HERE/"Levels.md").write_text("\n".join(text)+"\n",encoding="utf8")
    (HERE/"DeviceResults.json").write_text(json.dumps(dict(status="PASS",apkSHA256=build["sha256"],completed=100,
        routeActions=total_inputs,repeatedGestures=total_resends,objectivesVerified=len(goals),
        firstClearCoins=sum(r["rewardCoins"] for r in records),firstClearStars=sum(r["rewardStars"] for r in records),
        loadingRetries=sum(r["loadingRetries"] for r in records),interstitialReturns=sum(r["interstitial"] for r in records),
        levels=records),indent=2)+"\n",encoding="utf8")


def native_results():
    suites={}
    for run in ("Integrated361Transactions","Integrated361Features","Integrated361Corrections","Integrated361FinalValidation","Final362Artwork"):
        folder=ROOT/".runtime/Release359"/run
        for suite in load(folder/"NativeProcesses.json"):
            suites[suite["suite"]]={**suite,"run":run}
    assert len(suites)==35 and all(s["exitCode"]==0 and not s["timedOut"] for s in suites.values())
    validation=load(WORK/"Validation277/Campaign277.json")
    assert validation["status"]=="PASS_CAMPAIGN_LOGIC" and len(validation["levels"])==100 and not validation["errors"]
    checks=load(ROOT/".runtime/Release359/Integrated361FinalValidation/General/Native_Checks.json")
    chat=load(ROOT/".runtime/Release359/Integrated361FinalValidation/TeamsChatHelp/Native/TeamsChatHelp110.json")
    assert checks["passed"]==536 and checks["failed"]==0 and chat["status"].startswith("PASS")
    backend=(WORK/"BackendTests/PackageResults.log").read_text(encoding="utf-8-sig",errors="replace")
    if "Ran 1162 tests" not in backend:backend=(WORK/"BackendTests/PackageResults.log").read_text(encoding="utf-16",errors="replace")
    assert "Ran 1162 tests" in backend and "OK (skipped=1)" in backend
    evidence={"unity":"2022.3.62f3","suites":list(suites.values()),"importedCampaignLevels":len(validation["levels"]),
              "generalPassed":checks["passed"],"generalFailed":checks["failed"],
              "teamsAndChat":{k:chat[k] for k in ("checks","cases","layouts","status")},
              "backendLocalTests":{"run":1162,"skipped":1,"failed":0}}
    (HERE/"NativeSuites.json").write_text(json.dumps(evidence,indent=2)+"\n",encoding="utf8")
    shutil.copyfile(ROOT/".runtime/Release359/Final362Artwork/ObjectiveArtwork/PreviewGoalSprites.json",HERE/"NativeGoalArt.json")


def release_delta():
    before=load(HERE/"Candidate361/PackagedLevels.json");after=load(HERE/"PackagedLevels.json")
    assert [(x["level"],x["sha256"]) for x in before["levels"]]==[(x["level"],x["sha256"]) for x in after["levels"]]
    old_art=load(HERE/"Candidate361/PackagedArtwork.json")["resources"]
    new_art=load(HERE/"PackagedArtwork.json")["resources"]
    assert len(old_art)==len(new_art)==453
    def artwork(items):return {r["assetGUID"]:(r["sourceSHA256"],r["packagedAssetSHA256"]) for r in items}
    assert artwork(old_art)==artwork(new_art)
    builds={}
    for f in WORK.glob("Build-*/Native.json"):
        receipt=load(f)
        if receipt.get("status")=="PASS_DIRECT_LIVE293":builds[receipt["apkSha256"]]=f.parent/"Inputs.json"
    old=load(builds[before["apkSHA256"]]);new=load(builds[after["apkSHA256"]]);changed=sorted(k for k in old.keys()|new.keys() if old.get(k)!=new.get(k))
    runtime=[k for k in changed if "/Editor/" not in k]
    assert runtime==["HeartOfTheRain/App/PreLevel/Runtime/PreLevelAssets.cs"]
    (HERE/"ReleaseDelta.json").write_text(json.dumps(dict(candidateSHA256=before["apkSHA256"],correctedSHA256=after["apkSHA256"],
        identicalPackagedBoards=len(after["levels"]),identicalPackagedArt=len(new_art),stagedInputs=len(new),changedInputs=changed,changedRuntime=runtime),indent=2)+"\n",encoding="utf8")


def native_openings():
    source=WORK/"CleanOpenings362"
    rendering=load(source/"CleanBoards.json")
    assets=load(HERE/"PackagedLevels.json")["levels"]
    assert rendering["status"]=="PASS" and rendering["graphics"]!="Null" and len(rendering["levels"])==len(assets)==100
    target=HERE/"NativeOpenings";target.mkdir(exist_ok=True)
    for row,asset in zip(rendering["levels"],assets,strict=True):
        frame=source/row["image"]
        assert row["level"]==asset["level"] and row["config"]==asset["sha256"] and row["sha256"]==digest(frame)
        with Image.open(frame) as im:
            assert im.size==(720,1600)
            pixels=np.asarray(im.convert("RGB"))
            count=int(((pixels[:,:,0]>245)&(pixels[:,:,1]<10)&(pixels[:,:,2]>245)).sum())
            assert count<150 and float(np.std(pixels))>20,(frame,count)
        dest=target/frame.name
        if not dest.exists() or digest(dest)!=row["sha256"]:shutil.copyfile(frame,dest)
        row.update(image=dest.relative_to(HERE).as_posix(),saturatedMagentaPixels=count)
    (HERE/"NativeOpenings.json").write_text(json.dumps(rendering,indent=2)+"\n",encoding="utf8")


def turtle_previews():
    old=load(HERE/"Candidate361/NativeGoalArt.json")["artwork"];new=load(HERE/"NativeGoalArt.json")["artwork"]
    changes=[b["level"] for a,b in zip(old,new,strict=True) if (a["sprite"],a["variant"])!=(b["sprite"],b["variant"])]
    assert changes==[51,52,53,54,55,59,60] and sum(b["variant"]=="Turtle" for b in new)==15
    out=Image.new("RGB",(660,685),(244,245,242));draw=ImageDraw.Draw(out)
    font=ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf",16)
    draw.text((12,5),"Levels",font=font,fill="#253e45");draw.text((150,5),"Build 361",font=font,fill="#253e45");draw.text((440,5),"Build 362",font=font,fill="#253e45")
    rows=[]
    for i,n in enumerate(changes):
        a=load(HERE/"UpgradeChapterTwo/Stages"/f"L{n:03}.json");b=load(HERE/"Final362/Returning/Stages"/f"L{n:03}.json")
        area=(70,420,832,762)
        before=Image.open(HERE/a["preview"]).convert("RGB").crop(area);after=Image.open(HERE/b["preview"]).convert("RGB").crop(area)
        delta=np.max(np.abs(np.asarray(before,dtype=int)-np.asarray(after,dtype=int)),axis=-1)>35
        y,x=np.where(delta);assert len(x)>450
        rect=(max(0,int(x.min())-12),max(0,int(y.min())-12),min(before.width,int(x.max())+44),min(before.height,int(y.max())+48))
        for frame,left in ((before,145),(after,435)):
            tile=frame.crop(rect);tile.thumbnail((190,88),Image.Resampling.LANCZOS);out.paste(tile,(left,30+i*93))
        draw.text((17,60+i*93),f"Level {n}",font=font,fill="#253e45")
        rows.append(dict(level=n,before=a["preview"],after=b["preview"],changedPixels=len(x)))
    out.save(HERE/"TurtlePreviewComparison.jpg",quality=93)
    (HERE/"TurtleCorrection.json").write_text(json.dumps(dict(corrected=changes,allTurtlePreviews=15,screens=rows),indent=2)+"\n",encoding="utf8")


def signed_tutorials():
    native=load(HERE/"NativeTutorialRetries.json")["levels"]
    assert len(native)==26 and all(r["newAttempt"] and not r["retryCards"] for r in native)
    cases=[]
    for n,component,version,required in ((1,"Features",361,0),(12,"Final362/Fresh",362,1),(30,"Final362/Fresh",362,2),
                                         (52,"Final362/DirectUpgrade",362,1),(70,"Final362/Camera",362,0)):
        root=HERE/component
        loss=load(root/f"TutorialLoss{n:03}.json");win=load(root/"Stages"/f"L{n:03}.json")
        assert loss["status"]=="Lost" and win["status"]=="Won" and win["retry"] and win["seed"]!=loss["seed"]
        assert loss["inputs"][-1]["movesExpected"]==0 and win["definitionSHA256"]==loss["definitionSHA256"]
        assert loss["before"]["lives"]-1==loss["after"]["lives"]
        assert all(loss["after"][k]==loss["before"][k] for k in ("coins","stars","completed","tools","starting"))
        assert win["after"]["tools"]==loss["before"]["tools"] and win["rewardCoins"]==50 and win["rewardStars"]==1
        if required:
            for first,again in zip(loss["inputs"][:required],win["inputs"][:required],strict=True):
                assert (first["kind"],first["movesExpected"])==(again["kind"],again["movesExpected"])
                if n==52:
                    pair=lambda action:sorted((action["cells"][:2],action["cells"][2:]))
                    assert pair(first)==pair(again)
                else:assert first["cells"]==again["cells"]
        if n==12:assert win["inputs"][0]["kind"]=="hammer" and win["inputs"][0]["movesRead"]==loss["movesAvailable"]
        lesson=next(r for r in native if r["level"]==n)
        cases.append(dict(level=n,versionCode=version,openingLesson=lesson["firstGuide"],retryLesson=lesson["retryGuide"],
                          movesAvailable=loss["movesAvailable"],repeatedRequiredActions=required,
                          initialSeed=loss["seed"],retrySeed=win["seed"],livesAtStart=loss["before"]["lives"],
                          livesAfterLoss=loss["after"]["lives"],initialOpening=loss["opening"],failureOffer=loss["offer"],
                          retryOpening=win["opening"],retryWin=win["terminalScreen"]))
    (HERE/"SignedTutorials.json").write_text(json.dumps({"nativeCases":len(native),"signedCases":cases},indent=2)+"\n",encoding="utf8")


def feature_gallery():
    root=HERE/"Final362/Features"
    pages=load(root/"Pages.json");prefs=load(root/"Settings.json")
    assert set(prefs["languages"])=={"Russian","English","Spanish","French","German"}
    assert len(prefs["savedAcrossColdLaunch"])==4 and len(prefs["restored"])==4
    screens=[("Home",pages["home"])]
    for key,label in (("Journey","Journey"),("Leaderboard","Leaderboard"),("Teams","Teams"),("Shop","Shop"),
                      ("Settings","Settings"),("DailyGift","Daily Gift"),("Wellworks","Wellworks"),
                      ("PrizeWheel","Prize Wheel"),("RainCup","Rain Cup"),("Quests","Team Quest")):
        assert pages[key]["meanPixelDifference"]>3
        screens.append((label,pages[key]["screen"]))
    settings=list(prefs["languages"].items())+[(label,prefs[key]) for label,key in (
        ("Preferences on","settingsOn"),("Preferences off","settingsOff"),("After cold launch","afterColdLaunch"),
        ("Inventory","inventory"),("Help","help"))]
    font=ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf",16)
    for name,items in (("HomePages",screens),("SettingsPages",settings)):
        frames=Image.new("RGB",(800,((len(items)+3)//4)*383),(247,247,244));draw=ImageDraw.Draw(frames)
        for i,(label,path) in enumerate(items):
            with Image.open(HERE/path) as frame:
                assert frame.size==(900,1600)
                frame.thumbnail((196,346),Image.Resampling.LANCZOS)
                x=(i%4)*200;y=(i//4)*383
                frames.paste(frame,(x+2,y+28));draw.text((x+4,y+4),label,font=font,fill=(31,47,49))
        frames.save(root/f"{name}.jpg",quality=90,optimize=True)


if __name__=="__main__":
    native_results()
    release_delta()
    native_openings()
    turtle_previews()
    signed_tutorials()
    feature_gallery()
    report()
