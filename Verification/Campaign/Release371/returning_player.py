"""Reproduce the previous 50-level release on a separate clone, then play Chapter 2."""
import argparse
import hashlib
import json
import time

import play_release as release

game=release.game
ROOT=release.HERE/"Returning"
device="emulator-5584"
game.ADB[2]=device
game.IDENTITIES[device]=b"ReleaseFeatures371"
game.IMAGES=ROOT/"Images"
game.STAGES=ROOT/"Stages"


def upgrade():
    game.identity()
    if (ROOT/"Upgrade.json").exists():
        assert release.installed_hash()==json.loads(release.BUILD.read_bytes())["sha256"]
        return
    ROOT.mkdir(parents=True,exist_ok=True)
    before_file=release.WORK/"Returning50.json"
    apk_folder=release.HERE.parents[2]/"Release/RuStore/Builds"
    old=apk_folder/"GoldenHeart_0.9.171_360.apk"
    build=json.loads(release.BUILD.read_bytes())
    apk=apk_folder/f"GoldenHeart_{build['version']}_{build['versionCode']}.apk"
    assert old.exists() and build["versionCode"]==release.CODE and apk.exists()
    info=game.adb("shell","dumpsys","package",game.PACKAGE)
    player=game.Play()
    if not before_file.exists():
        if b"versionCode=360 " not in info:
            assert game.adb("shell","getprop","ro.product.model").strip()==b"ReleaseFeatures371"
            if b"versionCode=" in info:
                game.adb("shell","am","force-stop",game.PACKAGE)
                game.adb("pull",game.PROFILE,release.WORK/"OriginalFeatureClone.json")
                assert b"Success" in game.adb("uninstall",game.PACKAGE)
            assert b"Success" in game.adb("install",old)
        release.start()
        end=time.monotonic()+200
        next_skip=time.monotonic()+12
        while time.monotonic()<end:
            frame=game.screen()
            if player.v.is_home(frame):
                break
            if time.monotonic()>next_skip:
                game.tap(785,74)
                next_skip=time.monotonic()+4
        else:
            game.capture(frame,51,"UnexpectedOldFirstLaunch")
            raise RuntimeError("The 50-level release did not reach Home")
        fixture=game.WORK/"Legacy50/Profile/profile.json"
        wrapper=json.loads(fixture.read_bytes())
        assert wrapper["sha256"]==hashlib.sha256(wrapper["payload"].encode()).hexdigest()
        p=json.loads(wrapper["payload"])
        assert p["completed"]==p["currentLevel"]==50 and len(p["attempts"])==50
        game.adb("shell","am","force-stop",game.PACKAGE)
        for dest in (game.PROFILE,game.PROFILE.replace("profile.json","profile.backup.json")):
            game.adb("push",fixture,dest)
        release.start()
        player.wait(51,"LegacyHome",player.v.is_home,150)
        ref=release.Image.open(game.HERE/"UpgradeChapterTwo/Images/L051-PreviousReleaseFrontier.webp").convert("RGB")
        end=time.monotonic()+45
        while time.monotonic()<end:
            notice=game.screen()
            if player.v.distance(notice,ref,[(250,441,650,533),(230,679,670,829)])<18:
                break
            if player.v.is_home(notice):
                game.tap(450,1248)
            time.sleep(1)
        else:
            raise RuntimeError("The previous release did not show its campaign-complete notice")
        game.capture(notice,51,"OldFrontier")
        game.adb("shell","am","force-stop",game.PACKAGE)
        game.adb("pull",game.PROFILE,before_file)
    wrapped=json.loads(before_file.read_bytes())
    prior=json.loads(wrapped["payload"])
    prior_sha=hashlib.sha256(before_file.read_bytes()).hexdigest()
    if f"versionCode={release.CODE} ".encode() not in game.adb("shell","dumpsys","package",game.PACKAGE):
        assert b"Success" in game.adb("install","-r",apk)
    assert release.installed_hash()==build["sha256"]
    if not (ROOT/"Installed.json").exists():
        assert game.profile()[1]==prior_sha
        game.write(ROOT/"Installed.json",dict(sha256=build["sha256"],unchangedSave=prior_sha))
    release.start()
    until=time.monotonic()+160
    while not (release.finale.timing.chest(game.profile()[0],1) or {}).get("chapterChestSeen"):
        assert time.monotonic()<until,"Missing catch-up chapter chest"
        time.sleep(.25)
    frame=player.wait(51,"UpdatedHome",player.v.is_home,70)
    after,_=game.profile()
    assert before_file.exists() and after["attempts"]==prior["attempts"]
    assert after["coins"]==prior["coins"]+1000 and after["stars"]==prior["stars"]
    assert all(after[k]==[v+3 for v in prior[k]] for k in ("tools","starting"))
    assert release.finale.art_scores(frame)["courtyard"]>.95
    game.write(ROOT/"Upgrade.json",dict(fromBuild=360,toBuild=release.CODE,oldWallet=game.wallet(prior),newWallet=game.wallet(after),
              source="50 previous ProfileService first clears",preservedAttempts=50,firstChapterChestCount=len(after["rewards"]),
              updatedHome=game.capture(frame,51,"UpdatedHome")))


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("--end",type=int,default=100)
    args=parser.parse_args()
    assert 51<=args.end<=100
    upgrade()
    player=release.ReleasePlay()
    for n in range(51,args.end+1):
        saved=game.STAGES/f"L{n:03}.json"
        if not saved.exists() or json.loads(saved.read_bytes()).get("status")!="Won":
            player.play_range(n,n,allow_stop=False)
