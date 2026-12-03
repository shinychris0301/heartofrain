"""Replay the Camera introduction and retry on a verified level-69 Android save."""
import argparse
import hashlib
import json
import time
from pathlib import PurePosixPath

import numpy as np
from PIL import Image,ImageDraw,ImageFont
import play_device as game
from tutorial_loss import run as lose


ROOT=game.HERE/"Final362/Camera"
CHECKPOINT=game.WORK/"CameraCheckpoint69"
SAVE=PurePosixPath(game.PROFILE).parent
ORIGINAL=SAVE.parent/"Direct362-before-camera"
FINISHED=SAVE.parent/"Direct362-finished-camera"


def capture_snapshot():
    game.ADB[2]="127.0.0.1:5565";game.identity()
    CHECKPOINT.mkdir(exist_ok=True)
    if (CHECKPOINT/"Snapshot.json").is_file():
        saved=json.loads((CHECKPOINT/"Snapshot.json").read_bytes())
        assert hashlib.sha256((CHECKPOINT/"profile.json").read_bytes()).hexdigest()==saved["saveSHA256"]
        return
    while True:
        data=game.adb("exec-out","cat",game.PROFILE)
        envelope=json.loads(data)
        assert hashlib.sha256(envelope["payload"].encode()).hexdigest()==envelope["sha256"]
        p=json.loads(envelope["payload"])
        if p["completed"]==69 and all(a["state"] not in ("Reserved","Started") for a in p["attempts"]):
            assert {a["level"] for a in p["attempts"] if a["state"]=="Won"}==set(range(1,70))
            (CHECKPOINT/"profile.json").write_bytes(data)
            game.write(CHECKPOINT/"Snapshot.json",dict(source="Build 362 returning Android player after first clear 69",
                       wallet=game.wallet(p),saveSHA256=hashlib.sha256(data).hexdigest(),wonLevels=69))
            return
        if p["completed"]>=70:raise RuntimeError("The level 69 snapshot window has closed")
        time.sleep(.7)


def start():
    game.adb("shell","am","start","-n",game.PACKAGE+"/com.unity3d.player.UnityPlayerActivity")


def hints(player,enabled):
    player.wait(70,"SettingsHome",player.v.is_home,120)
    game.tap(815,100);time.sleep(1.4)
    def checked():
        rgb=np.asarray(game.screen().crop((683,426,717,458)),dtype=int)
        return ((rgb[:,:,1]>rgb[:,:,0]*1.6)&(rgb[:,:,1]>rgb[:,:,2]*1.25)&(rgb[:,:,1]>85)).sum()>130
    previous=bool(checked())
    if previous!=enabled:
        game.tap(700,442);time.sleep(1.4);assert bool(checked())==enabled
    game.tap(806,200);player.wait(70,"AfterSettings",player.v.is_home,40)
    return previous


def opening(player,retry):
    stage=ROOT/("Stages/L070.json" if retry else "TutorialLoss070.json")
    rec=json.loads(stage.read_bytes()) if stage.exists() else {"level":70,"inputs":[]}
    label="Retry" if retry else "First"
    if (ROOT/(label+".json")).exists():return
    active,before=player.enter(70,rec)
    rec.update(seed=active["seed"],before=game.wallet(before),definitionSHA256=active["config"])
    game.write(stage,rec)
    route=player.route(70,active,retry,rec,lose=not retry)
    def ready(frame):
        light=np.asarray(frame.crop((108,136,146,159))).mean()>145
        return light and player.board_seen(frame,route,route["openingColors"],route["budget"])
    player.wait(70,"CameraOpening"+label,ready,80)
    path=CHECKPOINT/label;path.mkdir(exist_ok=True)
    # Collect several phases of the highlight pulse with the ordinary idle hints switched off.
    for i in range(8):
        im=game.screen();im.save(path/f"{i}.png")
        time.sleep(.22)
    game.write(ROOT/(label+".json"),dict(seed=active["seed"],definition=active["config"],colors=route["openingColors"],
               columns=route["columns"],rows=route["rows"],attemptsBefore=len(before["attempts"])))
    game.write(stage,rec)


def compare():
    first=json.loads((ROOT/"First.json").read_bytes());retry=json.loads((ROOT/"Retry.json").read_bytes())
    assert first["seed"]!=retry["seed"] and first["colors"]==retry["colors"]
    def samples(label):
        return np.stack([np.asarray(Image.open(CHECKPOINT/label/f"{i}.png").convert("RGB"),dtype=np.int16) for i in range(8)])
    a,b=samples("First"),samples("Retry")
    baseline=np.median(b,axis=0)
    scores=[]
    for y in range(first["rows"]):
        for x in range(first["columns"]):
            px,py=game.point(first["columns"],first["rows"],x,y)
            dy,dx=np.ogrid[-46:47,-46:47]
            ring=(np.maximum(abs(dx),abs(dy))>=40)&(np.maximum(abs(dx),abs(dy))<=45)
            roi=np.s_[py-46:py+47,px-46:px+47]
            first_score=np.abs(a[:,roi[0],roi[1]]-baseline[roi]).mean(axis=-1)[:,ring].mean(axis=1)
            repeat_score=np.abs(b[:,roi[0],roi[1]]-baseline[roi]).mean(axis=-1)[:,ring].mean(axis=1)
            scores.append((float(first_score.max()),float(repeat_score.max()),x,y,int(first_score.argmax())))
    marked=sorted(scores,reverse=True)[:2]
    assert all(v[0]>4 and v[0]>v[1]*2 for v in marked),marked
    assert abs(marked[0][2]-marked[1][2])+abs(marked[0][3]-marked[1][3])==1,marked
    index=marked[0][4]
    p=game.capture(Image.open(CHECKPOINT/"First"/f"{index}.png").convert("RGB"),70,"OptionalHint")
    q=game.capture(Image.open(CHECKPOINT/"Retry"/f"{index}.png").convert("RGB"),70,"NoOptionalHint")
    points=[game.point(first["columns"],first["rows"],x,y) for _,_,x,y,_ in marked]
    xs,ys=zip(*points);box=(min(xs)-55,min(ys)-57,max(xs)+56,max(ys)+58)
    image=Image.new("RGB",(625,205),(247,247,244));draw=ImageDraw.Draw(image)
    font=ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf",17)
    for left,path,label in ((7,p,"First attempt"),(319,q,"Retry after loss")):
        frame=Image.open(game.HERE/path).convert("RGB").crop(box)
        frame=frame.resize((298,round(298*frame.height/frame.width)),Image.Resampling.LANCZOS)
        image.paste(frame,(left,31));draw.text((left,4),label,font=font,fill=(31,47,49))
    image.save(ROOT/"HintComparison.jpg",quality=94)
    return dict(ordinaryHintsEnabled=False,first=p,retry=q,comparison="Final362/Camera/HintComparison.jpg",
                cells=[dict(column=x+1,rowFromTop=first["rows"]-y,
                firstDifference=round(left,2),retryDifference=round(right,2)) for left,right,x,y,_ in marked])


def run():
    ROOT.mkdir(exist_ok=True,parents=True);game.ADB[2]="127.0.0.1:5567"
    game.IMAGES=ROOT/"Images";game.STAGES=ROOT/"Stages";game.identity()
    if (ROOT/"Restored.json").exists():return
    player=game.Play();pre=ROOT/"Checkpoint.json"
    if not pre.exists():
        snapshot=json.loads((CHECKPOINT/"Snapshot.json").read_bytes())
        assert hashlib.sha256((CHECKPOINT/"profile.json").read_bytes()).hexdigest()==snapshot["saveSHA256"]
        original,raw=game.profile()
        assert original["completed"]==52 and all(a["state"] not in ("Reserved","Started") for a in original["attempts"])
        game.write(pre,dict(snapshot,previousCompleted=52,previousSaveSHA256=raw))
    if not (ROOT/"Ready.json").exists():
        game.adb("shell","am","force-stop",game.PACKAGE)
        entries=game.adb("shell","ls",SAVE.parent).decode().splitlines()
        if ORIGINAL.name not in entries:game.adb("shell","mv",SAVE,ORIGINAL)
        game.adb("shell","mkdir","-p",SAVE)
        for name in ("profile.json","profile.backup.json"):game.adb("push",CHECKPOINT/"profile.json",SAVE/name)
        start();player.wait(70,"CameraHome",player.v.is_home,160)
        actual,_=game.profile();assert actual["completed"]==69
        game.write(ROOT/"Ready.json",dict(previousHints=hints(player,False)))
    opening(player,False);lose(70,ROOT)
    opening(player,True);player.level(70)
    game.write(ROOT/"OptionalHint.json",compare())
    previous=json.loads((ROOT/"Ready.json").read_bytes())["previousHints"]
    hints(player,previous)
    final,_=game.profile();assert final["completed"]==70
    game.adb("shell","am","force-stop",game.PACKAGE)
    assert FINISHED.name not in game.adb("shell","ls",SAVE.parent).decode().splitlines()
    game.adb("shell","mv",SAVE,FINISHED);game.adb("shell","mv",ORIGINAL,SAVE)
    previous,raw=game.profile();assert previous["completed"]==52 and raw==json.loads(pre.read_bytes())["previousSaveSHA256"]
    game.write(ROOT/"Restored.json",dict(previousSaveRestored=True,cameraFinal=game.wallet(final)))


if __name__=="__main__":
    parser=argparse.ArgumentParser();parser.add_argument("--snapshot",action="store_true")
    if parser.parse_args().snapshot:capture_snapshot()
    else:run()
