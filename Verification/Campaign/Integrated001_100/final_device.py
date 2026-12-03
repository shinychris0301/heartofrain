"""Upgrade the isolated Android fixtures and play every level through the corrected signed release."""
import argparse
import json
import time
from pathlib import PurePosixPath

import play_device as game


BRANCHES={"Fresh":("127.0.0.1:5559",0,50),"Returning":("127.0.0.1:5565",50,81),"Late":("127.0.0.1:5563",80,100)}
SAVE=PurePosixPath(game.PROFILE).parent


def start():game.adb("shell","am","start","-n",game.PACKAGE+"/com.unity3d.player.UnityPlayerActivity")


def install(root,branch,first):
    receipt=root/"Upgrade.json"
    current=json.loads((game.HERE/"Build.json").read_bytes())
    candidate=json.loads((game.HERE/"Candidate361/Build.json").read_bytes())
    assert current["versionCode"]==362
    pending=root/"BeforeUpgrade.json"
    if receipt.exists():return
    game.adb("shell","am","force-stop",game.PACKAGE)
    p,old_hash=game.profile()
    def installed():
        path=game.adb("shell","pm","path",game.PACKAGE).decode().strip().removeprefix("package:")
        return game.adb("shell","sha256sum",path).decode().split()[0]
    if not pending.exists():
        assert installed()==candidate["sha256"]
        active=[{"level":a["level"],"seed":a["seed"],"state":a["state"]} for a in p["attempts"] if a["state"] in ("Reserved","Started")]
        game.write(pending,{"versionCode":361,"apkSHA256":candidate["sha256"],"saveSHA256":old_hash,"wallet":game.wallet(p),"active":active})
    before=json.loads(pending.read_bytes())
    info=game.adb("shell","dumpsys","package",game.PACKAGE)
    if b"versionCode=361 " in info:
        apk=game.HERE.parents[2]/f"Release/RuStore/Builds/GoldenHeart_{current['version']}_{current['versionCode']}.apk"
        assert b"Success" in game.adb("install","-r",apk)
    assert installed()==current["sha256"]
    p,unchanged=game.profile()
    assert unchanged==before["saveSHA256"] and game.wallet(p)==before["wallet"]
    game.write(receipt,dict(previousVersionCode=361,installedVersionCode=362,apkSHA256=current["sha256"],
              beforeInstall=before["wallet"],afterInstall=game.wallet(p),saveBeforeInstall=before["saveSHA256"],saveAfterInstall=unchanged))


def verify_recovery(root):
    original=json.loads((root/"BeforeUpgrade.json").read_bytes())
    active=original.get("active",[])
    rec=root/"InterruptedRecovery.json"
    if not active or rec.exists():return
    assert len(active)==1
    attempted=active[0];n=attempted["level"]
    player=game.Play()
    def load_home(label):
        start()
        im=player.wait(n,label,player.v.is_home,220)
        p,_=game.profile()
        return p,game.capture(im,n,label)
    p,first=load_home("RecoveredHome")
    baseline=original["wallet"]
    settled=next(a for a in p["attempts"] if a["seed"]==attempted["seed"] and a["level"]==n)
    expected="Interrupted" if attempted["state"]=="Started" else "Cancelled"
    assert settled["state"]==expected and all(a["state"] not in ("Reserved","Started") for a in p["attempts"])
    assert all(game.wallet(p)[k]==v for k,v in baseline.items() if k!="lives")
    if expected=="Interrupted":assert settled["livesAfter"]==max(0,baseline["lives"]-1)
    game.adb("shell","am","force-stop",game.PACKAGE)
    again,second=load_home("RecoveredHomeAgain")
    assert again["attempts"]==p["attempts"] and game.wallet(again)==game.wallet(p)
    game.write(rec,dict(level=n,previousState=attempted["state"],recoveredState=expected,previousLives=baseline["lives"],
              livesAtSettlement=settled["livesAfter"],afterRecovery=game.wallet(p),secondLaunchUnchanged=True,screens=[first,second]))


def prepare(root,branch,first):
    rec=root/"Start.json"
    if rec.exists():return
    saved=SAVE.parent/f"Integrated361-before-final-{branch.lower()}"
    game.adb("shell","am","force-stop",game.PACKAGE)
    entries=game.adb("shell","ls",SAVE.parent).decode().splitlines()
    if branch!="Late" and saved.name not in entries:
        assert SAVE.name in entries
        game.adb("shell","mv",SAVE,saved)
        game.adb("shell","mkdir",SAVE)
    if branch=="Returning":
        for name in ("profile.json","profile.backup.json"):
            game.adb("push",game.WORK/"Legacy50/Profile/profile.json",SAVE/name)
    start()
    player=game.Play();im=player.wait(first+1,"FinalHome",player.v.is_home,200)
    deadline=time.monotonic()+135
    while True:
        try:p,_=game.profile();break
        except (ValueError,KeyError,AssertionError):
            if time.monotonic()>deadline:raise
            time.sleep(.7)
    assert p["completed"]==first and not any(a["state"] in ("Started","Reserved") for a in p["attempts"])
    game.write(rec,dict(completed=first,branch=branch,wallet=game.wallet(p),home=game.capture(im,first+1,"InitialHome")))


def verify_chapter_boundary(player, root):
    receipt = root / "ChapterBoundary.json"
    if receipt.exists():
        return
    before, _ = game.profile()
    assert before["completed"] == 50 and before["currentLevel"] == 51
    deadline = time.monotonic() + 130
    next_home_tap = 0
    controls = []
    home = None
    while time.monotonic() < deadline:
        if not game.in_game():
            control = game.dismiss_terminal_ad()
            if control:
                controls.append(control)
            time.sleep(1)
            continue
        frame = game.screen()
        if player.v.is_preview(frame):
            preview = game.capture(frame, 51, "NextChapterPreview")
            break
        if player.v.is_home(frame) and time.monotonic() >= next_home_tap:
            home = game.capture(frame, 51, "NextChapterHome")
            game.tap(450, 1248)
            next_home_tap = time.monotonic() + 4
        time.sleep(.35)
    else:
        game.capture(game.screen(), 51, "UnexpectedChapterBoundary")
        raise RuntimeError("The signed player did not open the level 51 preview after clearing level 50")
    game.adb("shell", "input", "keyevent", "KEYCODE_BACK")
    player.wait(51, "ChapterTwoHome", player.v.is_home, 30)
    after, _ = game.profile()
    assert game.wallet(after) == game.wallet(before) and after["attempts"] == before["attempts"]
    game.write(receipt, dict(completed=50, nextLevel=51, home=home, preview=preview,
                             wallet=game.wallet(after), attemptHistoryUnchanged=True, adControls=controls))


if __name__=="__main__":
    parser=argparse.ArgumentParser();parser.add_argument("branch",choices=BRANCHES)
    parser.add_argument("--start",type=int);parser.add_argument("--end",type=int);parser.add_argument("--prepare",action="store_true")
    opts=parser.parse_args();device,first,last=BRANCHES[opts.branch]
    root=game.HERE/"Final362"/opts.branch;root.mkdir(exist_ok=True,parents=True)
    game.ADB[2]=device;game.IMAGES=root/"Images";game.STAGES=root/"Stages";game.identity()
    install(root,opts.branch,first);verify_recovery(root);prepare(root,opts.branch,first)
    if not opts.prepare:
        end=opts.end or last
        begin=opts.start or first+1
        player=game.Play()
        if opts.branch=="Fresh":
            from tutorial_loss import run as lose_tutorial
            for lesson in (12,30):
                if begin<=lesson<=end:
                    player.play_range(begin,lesson-1,allow_stop=False)
                    lose_tutorial(lesson,root);begin=lesson
        player.play_range(begin,end,allow_stop=False)
        if opts.branch=="Fresh" and end==50:
            verify_chapter_boundary(player, root)
