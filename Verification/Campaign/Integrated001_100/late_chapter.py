"""Play the late chapter from a verified Unity playthrough checkpoint on a separate signed installation."""
import argparse
import hashlib
import json
import time
from pathlib import PurePosixPath

import play_device as game


ROOT=game.HERE/"LateChapter"
SAVE=PurePosixPath(game.PROFILE).parent
ORIGINAL=SAVE.parent/"Integrated361-original"
FINISHED=SAVE.parent/"Integrated361-finished"
LOCAL=game.WORK/"LateChapter80"


def file_exists(path):return game.adb("shell","ls","-d",path).strip()==str(path).encode()


def make_checkpoint():
    LOCAL.mkdir(exist_ok=True)
    source=game.WORK/"UnityFull2/NativeCheckpoint.json"
    while True:
        try:checkpoint=json.loads(source.read_bytes())
        except (PermissionError,FileNotFoundError,json.JSONDecodeError):
            time.sleep(.2);continue
        if checkpoint["profile"]["completed"]>=80:break
        time.sleep(.4)
    profile=checkpoint["profile"];report=checkpoint["report"]
    assert report["completed"]==profile["completed"]==80 and profile["currentLevel"]==81
    approved=json.loads((game.HERE/"PackagedLevels.json").read_bytes())["levels"]
    for level in range(51,81):
        row=report["levels"][level-1]
        receipt=next(a for a in profile["attempts"] if a["level"]==level and a["state"]=="Won")
        assert row["seed"]==receipt["seed"] and row["definition"]==receipt["config"]==approved[level-1]["sha256"]
    payload=json.dumps(profile,ensure_ascii=False,separators=(",",":"))
    game.write(LOCAL/"profile.json",dict(payload=payload,sha256=hashlib.sha256(payload.encode()).hexdigest()))


def start():game.adb("shell","am","start","-n",game.PACKAGE+"/com.unity3d.player.UnityPlayerActivity")


def prepare():
    assert (LOCAL/"profile.json").is_file() and not (ROOT/"Checkpoint.json").exists()
    previous,old_hash=game.profile()
    assert previous["completed"]==2 and not any(a["state"] in ("Started","Reserved") for a in previous["attempts"])
    apk=game.adb("shell","pm","path",game.PACKAGE).decode().strip().removeprefix("package:")
    digest=game.adb("shell","sha256sum",apk).decode().split()[0]
    assert digest==json.loads((game.HERE/"Build.json").read_bytes())["sha256"]
    game.adb("shell","am","force-stop",game.PACKAGE)
    entries=game.adb("shell","ls",SAVE.parent).decode().splitlines()
    assert ORIGINAL.name not in entries and FINISHED.name not in entries and SAVE.name in entries
    game.adb("shell","mv",SAVE,ORIGINAL)
    game.adb("shell","mkdir",SAVE)
    for name in ("profile.json","profile.backup.json"):game.adb("push",LOCAL/"profile.json",SAVE/name)
    installed,new_hash=game.profile()
    assert installed["completed"]==80 and installed["stars"]==80
    game.write(ROOT/"Checkpoint.json",dict(apkSHA256=digest,source="Completed Unity stage 80 on the integrated campaign",
               completed=80,startingWallet=game.wallet(installed),installedSaveSHA256=new_hash,previousSaveSHA256=old_hash))
    start()
    player=game.Play();im=player.wait(81,"LateHome",player.v.is_home,155)
    game.capture(im,81,"CheckpointHome")


def restore():
    rec=json.loads((ROOT/"Checkpoint.json").read_bytes())
    final,_=game.profile()
    assert final["completed"]==100 and not any(a["state"] in ("Started","Reserved") for a in final["attempts"])
    game.adb("shell","am","force-stop",game.PACKAGE)
    assert file_exists(ORIGINAL) and file_exists(SAVE)
    assert FINISHED.name not in game.adb("shell","ls",SAVE.parent).decode().splitlines()
    game.adb("shell","mv",SAVE,FINISHED);game.adb("shell","mv",ORIGINAL,SAVE)
    original,raw=game.profile()
    assert original["completed"]==2 and raw==rec["previousSaveSHA256"]
    rec.update(finalWallet=game.wallet(final),originalSaveRestored=True)
    game.write(ROOT/"Checkpoint.json",rec)


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("action",choices=["snapshot","prepare","play","restore"])
    parser.add_argument("--start",type=int,default=82);parser.add_argument("--end",type=int,default=100)
    opts=parser.parse_args()
    if opts.action=="snapshot":make_checkpoint()
    else:
        ROOT.mkdir(exist_ok=True)
        game.ADB[2]="127.0.0.1:5563";game.IMAGES=ROOT/"Images";game.STAGES=ROOT/"Stages";game.identity()
        if opts.action=="prepare":prepare()
        elif opts.action=="restore":restore()
        else:
            player=game.Play()
            player.play_range(opts.start,opts.end)
