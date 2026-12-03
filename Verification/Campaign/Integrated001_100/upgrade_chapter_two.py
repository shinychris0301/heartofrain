"""Install the previous signed app, reproduce its completed frontier, upgrade, and play the new chapter."""
import argparse
import hashlib
import json
import time
import play_device as game


def start():
    return game.adb("shell","am","start","-n",game.PACKAGE+"/com.unity3d.player.UnityPlayerActivity")


def history(p):
    # The fixture has no account, external-provider transaction or social records.
    return hashlib.sha256(json.dumps(p["attempts"],sort_keys=True,separators=(",",":")).encode()).hexdigest()


def install(root,direct_final=False):
    old=game.HERE.parents[2]/"Release/RuStore/Builds/GoldenHeart_0.9.171_360.apk"
    build=json.loads((game.HERE/("Build.json" if direct_final else "Candidate361/Build.json")).read_bytes())
    current=old.parent/f"GoldenHeart_{build['version']}_{build['versionCode']}.apk"
    previous=game.adb("shell","dumpsys","package",game.PACKAGE)
    if b"versionCode=" not in previous:
        assert b"Success" in game.adb("install",old)
    assert b"versionCode=360 " in game.adb("shell","dumpsys","package",game.PACKAGE)
    start()
    player=game.Play()
    until=time.monotonic()+110
    last_skip=0
    while time.monotonic()<until:
        im=game.screen()
        if player.v.is_home(im):break
        if time.monotonic()-last_skip>2.5:game.tap(785,74);last_skip=time.monotonic()
    else:raise RuntimeError("The previous app did not open Home")
    until=time.monotonic()+150
    while True:
        try:p,_=game.profile();break
        except (ValueError,KeyError,AssertionError):
            if time.monotonic()>until:raise
            time.sleep(.7)
    if p["completed"]==0:
        assert not p["attempts"]
        game.adb("shell","am","force-stop",game.PACKAGE)
        fixture=game.WORK/"Legacy50/Profile/profile.json"
        assert (game.QUEUE/"Legacy50.fixture.done").is_file()
        raw=json.loads(fixture.read_bytes());legacy=json.loads(raw["payload"])
        assert raw["sha256"]==hashlib.sha256(raw["payload"].encode()).hexdigest() and legacy["completed"]==legacy["currentLevel"]==50
        # Only this newly created emulator receives a test fixture. The two playthrough profiles remain independent.
        assert game.ADB[2]==("127.0.0.1:5567" if direct_final else "127.0.0.1:5565")
        game.identity()
        for name in ("profile.backup.json","profile.json"):
            dst=game.PROFILE.rsplit("/",1)[0]+"/"+name
            game.adb("push",fixture,dst+".qa")
            game.adb("shell","mv",dst+".qa",dst)
        start();player.wait(51,"LegacyHome",player.v.is_home,150)
    before,_=game.profile()
    assert before["completed"]==50 and before["currentLevel"]==50 and len(before["attempts"])==50
    rec={"profileSource":"Legacy-cap fixture with fifty ProfileService first-clear transactions",
         "previousVersionCode":360,"previousHistorySHA256":history(before),"before":game.wallet(before)}
    rec["oldHome"]=game.capture(game.screen(),51,"PreviousReleaseHome")
    game.tap(450,1248);time.sleep(1)
    notice=game.screen()
    assert not player.v.is_preview(notice) and not player.v.is_home(notice)
    rec["oldFrontier"]=game.capture(notice,51,"PreviousReleaseFrontier")
    game.adb("shell","input","keyevent","KEYCODE_BACK")
    player.wait(51,"LegacyHomeReturn",player.v.is_home,30)
    game.adb("shell","am","force-stop",game.PACKAGE)
    before,old_hash=game.profile()
    assert b"Success" in game.adb("install","-r",current)
    unchanged,new_hash=game.profile()
    assert old_hash==new_hash and history(unchanged)==history(before)
    installed=game.adb("shell","pm","path",game.PACKAGE).decode().strip().removeprefix("package:")
    digest=game.adb("shell","sha256sum",installed).decode().split()[0]
    assert digest==build["sha256"]
    start();im=player.wait(51,"UpdatedHome",player.v.is_home,150)
    after,_=game.profile()
    assert game.wallet(before)==game.wallet(after) and history(before)==history(after)
    rec.update(installedVersionCode=build["versionCode"],apkSHA256=digest,saveBeforeInstall=old_hash,saveAfterInstall=new_hash,
               afterLaunch=game.wallet(after),renewedHistorySHA256=history(after),updatedHome=game.capture(im,51,"UpdatedHome"))
    game.write(root/"Upgrade.json",rec)


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("--final",action="store_true")
    parser.add_argument("--start",type=int,default=51)
    parser.add_argument("--end",type=int,default=100)
    options=parser.parse_args()
    root=game.HERE/("Final362/DirectUpgrade" if options.final else "UpgradeChapterTwo")
    root.mkdir(exist_ok=True,parents=True)
    game.ADB[2]="127.0.0.1:5567" if options.final else "127.0.0.1:5565"
    game.IMAGES=root/"Images";game.STAGES=root/"Stages"
    game.identity()
    if not (root/"Upgrade.json").is_file():install(root,options.final)
    player=game.Play()
    player.play_range(options.start,options.end)
