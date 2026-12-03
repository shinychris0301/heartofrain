"""Play the signed app with Android touches. Read its durable receipts for independent verification."""
import argparse
import hashlib
import json
import re
import struct
import subprocess
import time
import xml.etree.ElementTree as ET
from pathlib import Path

import numpy as np
from PIL import Image
from device_visuals import HERE,Visuals,matching_colors,point

WORK=Path("E:/HOTR_BuildTemp/IntegratedCampaign361")
QUEUE=WORK/"Routes"
PACKAGE="com.heartoftherain.game"
PROFILE=f"/sdcard/Android/data/{PACKAGE}/files/Profiles/Direct132-v1/profile.json"
ADB=["E:/AndroidDev/Sdk/platform-tools/adb.exe","-s","127.0.0.1:5559"]
IDENTITIES={"127.0.0.1:5559":b"Campaign361","127.0.0.1:5563":b"Features361","127.0.0.1:5565":b"Upgrade361","127.0.0.1:5567":b"Direct362"}
IMAGES=HERE/"Images"
STAGES=HERE/"Stages"
INFO_CARDS={4,7,10,11,13,14,15,16,21,30,31,41,51,52,61,70,71,81,91}


def adb(*args):
    # Unity can briefly restart the Android bridge during a build. Only repeat reads.
    read_only=args[0]=="exec-out" or args[:2] in (("shell","getprop"),("shell","dumpsys"),("shell","sha256sum")) or args[:3]==("shell","pm","path")
    trials=5 if read_only else 1
    for trial in range(trials):
        try:
            return subprocess.check_output([*ADB,*map(str,args)],timeout=480 if args[0]=="install" else 100)
        except (subprocess.CalledProcessError,subprocess.TimeoutExpired):
            if trial+1==trials:raise
            time.sleep(1)


def identity():
    if not re.fullmatch(r"emulator-\d+",ADB[2]):
        subprocess.run([ADB[0],"connect",ADB[2]],check=True,capture_output=True,timeout=15)
    if adb("shell","getprop","ro.product.model").strip()!=IDENTITIES[ADB[2]]:
        raise RuntimeError("The dedicated campaign device is required")


def profile():
    for trial in range(5):
        try:
            blob=adb("exec-out","cat",PROFILE)
            wrap=json.loads(blob)
            assert hashlib.sha256(wrap["payload"].encode()).hexdigest()==wrap["sha256"]
            return json.loads(wrap["payload"]),hashlib.sha256(blob).hexdigest()
        except (ValueError,KeyError,AssertionError):
            if trial==4:raise
            time.sleep(.3)


def wallet(p):
    return {key:p[key] for key in ("coins","stars","lives","completed","currentLevel","tools","starting")}


def write(path,data):
    path.parent.mkdir(parents=True,exist_ok=True)
    temp=path.with_suffix(".part")
    temp.write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n",encoding="utf8")
    temp.replace(path)


def screen():
    for _ in range(5):
        data=adb("exec-out","screencap")
        if len(data)>=12:
            width,height,fmt=struct.unpack_from("<III",data)
            if (width,height,fmt)!=(900,1600,1):raise RuntimeError(f"Unexpected screen {width} x {height}, format {fmt}")
            if len(data)>=12+width*height*4:
                return Image.frombytes("RGBA",(width,height),data[-width*height*4:]).convert("RGB")
        time.sleep(.4)
    raise RuntimeError("Android repeatedly returned an incomplete screenshot")


def capture(frame,n,label):
    IMAGES.mkdir(parents=True,exist_ok=True)
    path=IMAGES/f"L{n:03}-{label}.webp"
    frame.save(path,"WEBP",lossless=True,method=1)
    return str(path.relative_to(HERE)).replace("\\","/")


def tap(x,y):
    adb("shell","input","tap",x,y)


def in_game():
    tasks=adb("shell","dumpsys","activity","activities").decode(errors="replace")
    return any((PACKAGE+"/com.unity3d.player.UnityPlayerActivity") in line
               for line in tasks.splitlines() if "topResumedActivity=" in line)


def relaunch_from_settled(n,rec):
    p,_=profile()
    assert p["completed"]==n and not any(a["state"] in ("Reserved","Started") for a in p["attempts"])
    rec["interstitialSeen"]=True
    adb("shell","input","keyevent","KEYCODE_BACK")
    time.sleep(1)
    if not in_game():
        # Return to the existing player Activity after the ordinary Back gesture.
        adb("shell","am","start","--activity-clear-top","--activity-single-top","-n",PACKAGE+"/com.unity3d.player.UnityPlayerActivity")
        for _ in range(6):
            time.sleep(.6)
            if in_game():
                rec["returnedToExistingActivity"]=True
                return
        # A killed player must also recover from its durable first-clear receipt.
        adb("shell","am","force-stop",PACKAGE)
        adb("shell","am","start","-n",PACKAGE+"/com.unity3d.player.UnityPlayerActivity")
        rec["coldRecovery"]=True


def dismiss_terminal_ad():
    tasks=adb("shell","dumpsys","activity","activities").decode(errors="replace")
    foreground=next((line for line in tasks.splitlines() if "topResumedActivity=" in line),"")
    if "com.android.chrome/" in foreground:
        adb("shell","input","keyevent","KEYCODE_BACK")
        return "Back from browser"
    if PACKAGE+"/" not in foreground or ("AdActivity" not in foreground and "Interstitial" not in foreground):return
    def mask(frame):
        gray=np.asarray(frame.convert("L"),dtype=float)
        return gray<np.percentile(gray,85)-39
    corner=mask(screen().crop((832,22,868,58)))
    for name in ("Skip","Close"):
        glyph=HERE/"Final362/Late"/f"Ad{name}.png"
        if not glyph.exists():continue
        with Image.open(glyph) as frame:expected=mask(frame)
        overlap=np.logical_and(corner,expected).sum()
        if int(overlap)>=30 and overlap/max(1,np.logical_or(corner,expected).sum())>.78:
            tap(850,40);return name
    raw=adb("exec-out","uiautomator","dump","/dev/tty").decode(errors="replace")
    document=re.search(r"<hierarchy\b.*?</hierarchy>",raw,re.S)
    if document:
        for node in ET.fromstring(document.group()).iter("node"):
            attrs=node.attrib
            label=(attrs.get("text","")+" "+attrs.get("content-desc","")).strip().casefold()
            ident=attrs.get("resource-id","").rsplit("/",1)[-1].casefold()
            if label not in {"close","close ad","skip","skip ad","закрыть","пропустить"} and not re.search(r"(?:^|_)(?:close|skip|dismiss)(?:_|$)",ident):continue
            bounds=list(map(int,re.findall(r"\d+",attrs.get("bounds",""))))
            if len(bounds)==4 and attrs.get("clickable")=="true":
                x1,y1,x2,y2=bounds;tap((x1+x2)//2,(y1+y2)//2);return "Accessibility close"
    adb("shell","input","keyevent","KEYCODE_BACK")
    return "System Back"


def upgrade():
    identity()
    build=json.loads((HERE/"Build.json").read_bytes())
    apk=HERE.parents[2]/f"Release/RuStore/Builds/GoldenHeart_{build['version']}_{build['versionCode']}.apk"
    adb("shell","am","force-stop",PACKAGE)
    old_info=adb("shell","dumpsys","package",PACKAGE)
    before,old_hash=profile()
    old_wallet=WORK/"OldProgress.json";old_digest=WORK/"OldProfileDigest.txt"
    if b"versionCode=360 " in old_info:
        write(old_wallet,wallet(before));old_digest.write_text(old_hash,encoding="ascii")
    assert wallet(before)==json.loads(old_wallet.read_bytes()) and old_hash==old_digest.read_text().strip()
    if b"versionCode=360 " in old_info:
        result=adb("install","-r",apk)
        assert b"Success" in result,result
    else:
        assert b"versionCode=361 " in old_info
    after,after_hash=profile()
    assert after_hash==old_hash and wallet(after)==wallet(before)
    info=adb("shell","dumpsys","package",PACKAGE)
    assert b"versionCode=361 " in info and b"versionName=0.9.172" in info
    remote=adb("shell","pm","path",PACKAGE).decode().strip().removeprefix("package:")
    digest=adb("shell","sha256sum",remote).decode().split()[0]
    assert digest==build["sha256"]
    component=adb("shell","cmd","package","resolve-activity","--brief","-a","android.intent.action.MAIN",
                  "-c","android.intent.category.LAUNCHER",PACKAGE).decode().strip().splitlines()[-1]
    assert component.startswith(PACKAGE+"/")
    adb("shell","am","start","-a","android.intent.action.MAIN","-c","android.intent.category.LAUNCHER","-n",component)
    until=time.monotonic()+90
    reference=Visuals(WORK).home
    while time.monotonic()<until:
        image=screen()
        if Visuals.distance(image,reference,[(16,1400,82,1504),(821,1399,884,1497),(30,61,93,104)])<25:break
        time.sleep(.6)
    else:
        capture(image,1,"UpgradeUnrecognized")
        raise RuntimeError("Upgraded app did not return to Home")
    actual,_=profile()
    assert wallet(actual)==wallet(before)
    write(HERE/"Upgrade.json",dict(previousVersionCode=360,installedVersionCode=361,apkSHA256=digest,
          saveSHA256BeforeInstall=old_hash,saveSHA256AfterInstall=after_hash,before=wallet(before),
          afterLaunch=wallet(actual),home=capture(image,1,"UpgradedHome")))


class Play:
    def __init__(self):
        identity()
        self.v=Visuals(WORK)
        reference=json.loads((HERE.parent/"PlayerReview001_100/Android/TouchConfirmations.json").read_bytes())
        self.free={s["level"]:s["inputs"][0]["osInput"] for s in reference["stages"] if s["level"] in (12,17,22,29)}

    def wait(self,n,name,test,seconds=24):
        until=time.monotonic()+seconds
        next_activity=time.monotonic()+3
        while time.monotonic()<until:
            im=screen()
            if test(im):return im
            if name=="Home" and time.monotonic()>next_activity:
                if not in_game():
                    p,_=profile()
                    if p["completed"]==n-1:relaunch_from_settled(n-1,{})
                next_activity=time.monotonic()+12
            time.sleep(.25)
        capture(im,n,"Unexpected"+name)
        raise RuntimeError(f"Level {n} timed out waiting for {name}")

    def score(self,im,route,colors):
        return matching_colors(im,route["columns"],route["rows"],colors)

    def board_seen(self,im,route,colors,moves):
        actual=self.v.moves(im)
        right,sampled=self.score(im,route,colors)
        if actual!=moves:return False
        expected=sum(c>=0 for c in colors)
        return expected<5 or (sampled>=min(7,expected*.6) and right>=sampled*.74)

    def do(self,n,route,m):
        kind=m["kind"]
        if kind in ("hammer","axe","ram","atlas"):
            taps=self.free[n]
            for command in taps:
                adb("shell",*command.split())
                time.sleep(.60)
            return taps
        a=point(route["columns"],route["rows"],m["ax"],m["ay"])
        if kind=="tap":
            tap(*a)
            return ["tap",*a]
        b=point(route["columns"],route["rows"],m["bx"],m["by"])
        adb("shell","input","swipe",*a,*b,140)
        return ["swipe",*a,*b,140]

    def enter(self,n,rec):
        p,_=profile()
        active=next((a for a in reversed(p["attempts"]) if a["level"]==n and a["state"] in ("Reserved","Started")),None)
        if active:return active,p
        if p["completed"]!=n-1:raise RuntimeError(f"Home frontier {p['completed']} cannot launch {n}")
        cancelled=next((a for a in reversed(p["attempts"]) if a["level"]==n and a["state"]=="Cancelled"),None)
        if cancelled and rec.get("seed")==cancelled["seed"] and not rec["inputs"]:
            reference=HERE/"UpgradeChapterTwo/Images/L055-LoadingRetryPrompt.webp"
            im=screen()
            if reference.is_file() and self.v.distance(im,Image.open(reference).convert("RGB"),[(148,1085,747,1239),(159,1278,744,1493)])<18:
                assert wallet(p)==rec["before"] and cancelled["awardedCoins"]==cancelled["awardedStars"]==0
                rec.setdefault("loadingRetries",[]).append({"cancelledSeed":cancelled["seed"],"prompt":capture(im,n,"LoadingRetryPrompt"),"unchangedWallet":wallet(p)})
                write(STAGES/f"L{n:03}.json",rec)
                tap(450,1330)
                return self.wait_for_attempt(n,p)
        if not in_game():relaunch_from_settled(n-1,rec)
        retry_open=any(a["level"]==n and a["state"]=="Lost" for a in p["attempts"]) and self.v.is_preview(screen())
        if not retry_open:
            im=self.wait(n,"Home",self.v.is_home,135)
            if n in (1,50,51,72,73,99,100):rec["home"]=capture(im,n,"Home")
            tap(450,1248)
        preview=self.wait(n,"Preview",self.v.is_preview)
        rec["preview"]=capture(preview,n,"RetryPreview" if retry_open else "Preview")
        time.sleep(.25)
        tap(450,1264)
        return self.wait_for_attempt(n,p)

    def wait_for_attempt(self,n,before):
        for _ in range(90):
            current,_=profile()
            active=next((a for a in reversed(current["attempts"]) if a["level"]==n and a["state"] in ("Started","Reserved")),None)
            if active:return active,before
            time.sleep(.27)
        capture(screen(),n,"NoAttempt")
        raise RuntimeError(f"Level {n} did not start")

    def route(self,n,active,retry,rec,lose=False):
        prefix=f"L{n:03}-{active['seed']}"+("-loss" if lose else "")
        request=QUEUE/(prefix+".request")
        if not request.exists():
            write(request,dict(level=n,seed=active["seed"],config=active["config"],retry=retry,lose=lose))
        if n in INFO_CARDS and not retry and "informationCard" not in rec:
            card_until=time.monotonic()+12
            while time.monotonic()<card_until:
                p,_=profile()
                a=next(a for a in reversed(p["attempts"]) if a["seed"]==active["seed"])
                if a["state"]!="Reserved":break
                im=screen()
                if self.v.moves(im) is not None:
                    rec["informationCard"]=capture(im,n,"InformationCard")
                    break
                time.sleep(.1)
        result=QUEUE/(prefix+".result")
        until=time.monotonic()+385
        while not result.exists():
            if time.monotonic()>until:raise RuntimeError(f"Route planner timed out on {n}")
            time.sleep(.15)
        r=json.loads(result.read_bytes())
        if r["status"]!=("OutOfMoves" if lose else "Won"):raise RuntimeError(r["error"])
        return r

    def perform(self,n,route,step,rec):
        m=route["moves"][step]
        last=step+1==len(route["moves"])
        prev=route["moves"][step-1] if step else {"moves":route["budget"],"colors":route["openingColors"]}
        sent=self.do(n,route,m)
        start=time.monotonic()
        retries=0
        last_resend=start
        while time.monotonic()-start<52:
            time.sleep(.27)
            im=screen()
            t=time.monotonic()
            if last:
                p,_=profile()
                if route["status"]=="Won" and p["completed"]==n:break
                if route["status"]=="OutOfMoves":
                    a=next(a for a in reversed(p["attempts"]) if a["seed"]==route["seed"])
                    if a.get("continuation",{}).get("phase")=="Awaiting":break
            if self.board_seen(im,route,m["colors"],m["moves"]):
                if m["moves"]!=prev["moves"] or t-start>1.2:
                    if not last:break
            if (m["kind"] in ("swap","tap") and t-last_resend>1.9 and retries<15
                    and self.board_seen(im,route,prev["colors"],prev["moves"])):
                self.do(n,route,m)
                retries+=1
                last_resend=time.monotonic()
        else:
            capture(im,n,f"Unconfirmed-{step+1:02}")
            r,s=self.score(im,route,m["colors"])
            raise RuntimeError(f"Level {n} action {step+1}/{len(route['moves'])} {m['kind']}: expected {m['moves']}, rendered {self.v.moves(im)}, color agreement {r}/{s}, retries {retries}")
        right,sampled=self.score(im,route,m["colors"])
        rec["inputs"].append(dict(kind=m["kind"],android=sent,movesExpected=m["moves"],movesRead=self.v.moves(im),
                                 colorsMatching=right,colorsRead=sampled,resends=retries,
                                 cells=[m["ax"],m["ay"],m["bx"],m["by"]],remainingGoals=m["goals"]))
        if last:
            label="Clear" if route["status"]=="Won" else "OutOfMoves"
            rec["terminalScreen"]=capture(im,n,label)

    def finish(self,n,rec):
        p,_=profile()
        a=next(a for a in reversed(p["attempts"]) if a["level"]==n and a["state"]=="Won")
        assert a["seed"]==rec["seed"] and p["completed"]==n and a["firstClear"]
        assert a["completedBefore"]==n-1 and a["completedAfter"]==n
        assert a["awardedCoins"]==a["coins"] and a["awardedStars"]==a["stars"]
        before=rec["before"]
        assert p["coins"]==before["coins"]+a["awardedCoins"] and p["stars"]==before["stars"]+a["awardedStars"]
        rec.update(status="Won",after=wallet(p),rewardCoins=a["awardedCoins"],rewardStars=a["awardedStars"])
        if n==100:
            self.check_ending(rec)
            return
        until=time.monotonic()+155
        next_tap=time.monotonic()+4
        while time.monotonic()<until:
            im=screen()
            if self.v.is_home(im):
                if n in (1,50,51,100):rec["returnHome"]=capture(im,n,"ReturnHome")
                return
            if time.monotonic()>next_tap:
                if not in_game():
                    rec["externalScreen"]=capture(im,n,"ExternalActivity")
                    relaunch_from_settled(n,rec)
                    until=max(until,time.monotonic()+135)
                    next_tap=time.monotonic()+12
                    continue
                if "celebration" not in rec:rec["celebration"]=capture(im,n,"Celebration")
                if n%50==0:tap(450,1460)
                next_tap=time.monotonic()+3
            time.sleep(.35)
        capture(im,n,"AfterWinUnknown")
        raise RuntimeError(f"Level {n} won but Home has not returned")

    def check_ending(self,rec):
        previous=HERE/"UpgradeChapterTwo/Images/L051-PreviousReleaseFrontier.webp"
        with Image.open(previous) as template:
            reference=template.convert("RGB")
        def notice(frame):
            return self.v.distance(frame,reference,[(250,441,650,533),(230,679,670,829),(310,1038,590,1106)])<18
        until=time.monotonic()+155
        next_tap=time.monotonic()+5
        while time.monotonic()<until:
            im=screen()
            if notice(im):break
            if time.monotonic()>next_tap:
                if not in_game():
                    if "externalScreen" not in rec:rec["externalScreen"]=capture(im,100,"FinalInterstitial")
                    action=dismiss_terminal_ad()
                    if action:rec.setdefault("adDismissals",[]).append(action)
                elif not self.v.is_home(im):
                    if "celebration" not in rec:rec["celebration"]=capture(im,100,"Celebration")
                    button=np.asarray(im.crop((320,1390,580,1510)),dtype=int)
                    green=(button[:,:,1]>button[:,:,0]*1.35)&(button[:,:,1]>button[:,:,2]*1.3)
                    if self.v.moves(im) is None and int(green.sum())>2000 and in_game():
                        adb("shell","input","keyevent","KEYCODE_BACK")
                next_tap=time.monotonic()+4
            time.sleep(.35)
        else:
            capture(im,100,"ExpectedFinalNotice")
            raise RuntimeError("The automatic chapter-complete notice did not appear")
        rec["automaticFrontier"]=capture(im,100,"CompletedCampaign")
        before,_=profile()
        tap(450,1068)
        im=self.wait(100,"CompletedHome",self.v.is_home,25)
        rec["returnHome"]=capture(im,100,"ReturnHome")
        tap(450,1248)
        im=self.wait(100,"ReopenedFrontier",notice,20)
        rec["reopenedFrontier"]=capture(im,100,"ReopenedFrontier")
        adb("shell","input","keyevent","KEYCODE_BACK")
        self.wait(100,"ReturnFromFrontier",self.v.is_home,20)
        after,_=profile()
        assert wallet(before)==wallet(after) and before["attempts"]==after["attempts"]
        rec["frontierRepeatedWithoutGrant"]=True

    def level(self,n):
        path=STAGES/f"L{n:03}.json"
        rec=json.loads(path.read_bytes()) if path.exists() else {"level":n,"inputs":[]}
        p,_=profile()
        if p["completed"]==n:
            if rec.get("status")!="Won":
                self.finish(n,rec)
                write(path,rec)
            return
        resuming=any(a["seed"]==rec.get("seed") and a["state"]=="Started" for a in p["attempts"])
        a,before=self.enter(n,rec)
        retry=any(b["level"]==n and b["state"] in ("Lost","Abandoned") for b in before["attempts"])
        rec.setdefault("before",wallet(before))
        rec.update(seed=a["seed"],definitionSHA256=a["config"],retry=retry)
        write(path,rec)
        route=self.route(n,a,retry,rec)
        if not rec["inputs"]:
            im=self.wait(n,"Opening",lambda f:self.board_seen(f,route,route["openingColors"],route["budget"]),40)
            rec.update(opening=capture(im,n,"Opening"),columns=route["columns"],rows=route["rows"],
                       movesAvailable=route["budget"],goals=route["openingGoals"])
            write(path,rec)
        print(f"L{n:03} {len(rec['inputs'])}/{len(route['moves'])} live actions",flush=True)
        ix=len(rec["inputs"])
        if resuming and ix<len(route["moves"])-1:
            move=route["moves"][ix]
            previous=route["moves"][ix-1]["moves"] if ix else route["budget"]
            observed=screen()
            if move["moves"]<previous and self.board_seen(observed,route,move["colors"],move["moves"]):
                # The prior OS input reached the game before the bridge lost its frame.
                right,sampled=self.score(observed,route,move["colors"])
                rec["inputs"].append(dict(kind=move["kind"],confirmedAfterReconnect=True,
                    movesExpected=move["moves"],movesRead=self.v.moves(observed),colorsMatching=right,
                    colorsRead=sampled,cells=[move["ax"],move["ay"],move["bx"],move["by"]],remainingGoals=move["goals"]))
                write(path,rec)
        for ix in range(len(rec["inputs"]),len(route["moves"])):
            self.perform(n,route,ix,rec)
            write(path,rec)
        self.finish(n,rec)
        write(path,rec)
        print(f"L{n:03} won, {rec['after']['completed']} settled",flush=True)

    def play_range(self,first,last,allow_stop=True):
        stop=QUEUE/(IDENTITIES[ADB[2]].decode()+"-stop-after-level")
        for number in range(first,last+1):
            try:self.level(number)
            except RuntimeError:
                receipt=STAGES/f"L{number:03}.json"
                if not receipt.is_file():raise
                record=json.loads(receipt.read_bytes());current,_=profile()
                cancelled=any(a["seed"]==record.get("seed") and a["state"]=="Cancelled" for a in current["attempts"])
                if not cancelled or record["inputs"] or record.get("loadingRetries"):raise
                self.level(number)
            if allow_stop and stop.is_file():break


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("--upgrade",action="store_true")
    parser.add_argument("--start",type=int,default=1)
    parser.add_argument("--end",type=int,default=100)
    args=parser.parse_args()
    if args.upgrade:upgrade()
    else:
        player=Play()
        player.play_range(args.start,args.end)
