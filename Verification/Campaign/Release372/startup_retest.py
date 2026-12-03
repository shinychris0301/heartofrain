"""Reproduce the emulator startup timeout with the same saved bytes and verify the Home grant."""
import hashlib
import json
import re
import subprocess
import time
import xml.etree.ElementTree as ET
from pathlib import Path

import shop_review as shop

game=shop.game
release=shop.target.release
root=shop.HERE/"Startup99"
source=Path("E:/HOTR_BuildTemp/ChapterTwoFinale368/Before-100.json")


def android_events(pid):
    rows=game.adb("logcat","-b","events","-d","-s","am_anr:I").decode(errors="replace").splitlines()
    return [r.split("am_anr",1)[1].strip() for r in rows if f",{pid},{game.PACKAGE}," in r]


def wait_button():
    xml=game.adb("exec-out","uiautomator","dump","/dev/tty").decode(errors="replace")
    doc=re.search(r"<hierarchy\b.*?</hierarchy>",xml,re.S)
    if doc:
        for node in ET.fromstring(doc[0]).iter("node"):
            if node.get("resource-id")=="android:id/aerr_wait":
                x,y,xx,yy=map(int,re.findall(r"\d+",node.get("bounds")))
                return (x+xx)//2,(y+yy)//2


def trial(index,expected,checksum,save=source):
    game.adb("shell","am","force-stop",game.PACKAGE)
    for dest in (game.PROFILE,game.PROFILE.replace("profile.json","profile.backup.json")):
        game.adb("push",save,dest)
    assert game.profile()[1]==checksum
    began=time.monotonic()
    release.start()
    pid=None
    waited=False
    reported=[]
    preview_seen=False
    returned=False
    next_press=began
    poll_events=began+12
    while time.monotonic()-began<225:
        if not pid:
            raw=subprocess.run([*game.ADB,"shell","pidof",game.PACKAGE],capture_output=True,timeout=15).stdout.strip()
            if raw.isdigit():
                pid=raw.decode()
        if pid and time.monotonic()>poll_events:
            reported=android_events(pid)
            if reported and not waited:
                button=wait_button()
                if button:
                    game.screen().save(root/f"Cold{index}-AndroidWait.webp",quality=92)
                    game.tap(*button)
                    waited=True
            poll_events=time.monotonic()+3
        player,digest=game.profile()
        needs_chest=expected["completed"]>=50 and not expected["rewards"]
        if not needs_chest or (release.finale.timing.chest(player,1) or {}).get("chapterChestSeen"):
            frame=game.screen()
            now=time.monotonic()
            if not preview_seen and shop.controls.v.is_preview(frame):
                preview_seen=True
                frame.save(root/f"Cold{index}-Preview.webp",quality=91)
            if preview_seen and not returned and now>=next_press and shop.controls.v.is_preview(frame):
                game.adb("shell","input","keyevent","KEYCODE_BACK")
                returned=True
                next_press=now+2
            elif not preview_seen and now>=next_press and shop.controls.v.is_home(frame):
                if reported and not waited and now-began<95:
                    time.sleep(.5)
                    continue
                game.tap(450,1248)
                next_press=now+5
            elif returned and now>=next_press and shop.controls.v.is_home(frame):
                assert player["attempts"]==expected["attempts"] and player["completed"]==expected["completed"]
                assert player["coins"]==expected["coins"]+(1000 if needs_chest else 0) and player["stars"]==expected["stars"]
                assert all(player[k]==[q+(3 if needs_chest else 0) for q in expected[k]] for k in ("starting","tools"))
                assert len(player["rewards"])==len(expected["rewards"])+int(needs_chest)
                frame.save(root/f"Cold{index}-Home.webp",quality=91)
                return dict(index=index,elapsedToInteractiveHome=round(time.monotonic()-began,2),
                    inputSaveSHA256=checksum,profileAfterHomeSHA256=digest,process=pid,
                    anrEvents=android_events(pid),androidWaitSelected=waited,
                    openedAndClosedPreview=True,
                    completed=player["completed"],coins=player["coins"],preservedAttempts=len(player["attempts"]))
        time.sleep(.45)
    raise RuntimeError(f"The 99-clear save did not reach Home on cold launch {index}")


if __name__=="__main__":
    shop.target.installed()
    assert (root/"AndroidDiagnostic.json").exists()
    checksum=hashlib.sha256(source.read_bytes()).hexdigest()
    original=json.loads(json.loads(source.read_bytes())["payload"])
    assert original["completed"]==99 and not original["rewards"] and len(original["attempts"])==99
    file=root/"ColdLaunches.json"
    results=json.loads(file.read_bytes()) if file.exists() else []
    for ix in range(len(results)+1,4):
        results.append(trial(ix,original,checksum))
        game.write(file,results)
        print("Cold launch",ix,"Home seconds",results[-1]["elapsedToInteractiveHome"],"Android timeouts",len(results[-1]["anrEvents"]),flush=True)
