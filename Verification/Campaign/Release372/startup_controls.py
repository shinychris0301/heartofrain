"""Compare the startup timeout with a previous APK or an early save on the dedicated QA players."""
import argparse
import hashlib
import json

import startup_retest as test

game=test.game
release=test.release


def run(case):
    previous=case=="previous"
    device="emulator-5582" if previous else "emulator-5584"
    model=b"CampaignRelease371" if previous else b"ReleaseFeatures371"
    code=371 if previous else 372
    game.ADB[2]=device
    game.IDENTITIES[device]=model
    game.identity()
    receipt=release.HERE.with_name(f"Release{code}")/"Build.json"
    assert release.installed_hash()==json.loads(receipt.read_bytes())["sha256"]
    early=case=="early"
    save=release.WORK/"LevelTwoFeatureSave.json" if early else test.source
    expected=json.loads(json.loads(save.read_bytes())["payload"])
    assert expected["completed"]==(2 if early else 99)
    digest=hashlib.sha256(save.read_bytes()).hexdigest()
    test.root=release.HERE/"Startup99"/{"previous":"Previous371","early":"Early372","late":"Late372"}[case]
    test.root.mkdir(exist_ok=True)
    report=test.root/"Result.json"
    if report.exists():
        return
    original=release.WORK/f"Preserved-{model.decode()}-After100.json"
    if not original.exists():
        p,_=game.profile()
        assert p["completed"]==100 and (release.finale.timing.chest(p,2) or {}).get("chapterChestSeen")
        game.adb("shell","am","force-stop",game.PACKAGE)
        game.adb("pull",game.PROFILE,original)
    original_digest=hashlib.sha256(original.read_bytes()).hexdigest()
    try:
        outcome=test.trial(1,expected,digest,save)
    finally:
        game.adb("shell","am","force-stop",game.PACKAGE)
        for dest in (game.PROFILE,game.PROFILE.replace("profile.json","profile.backup.json")):
            game.adb("push",original,dest)
        assert game.profile()[1]==original_digest
    game.write(report,dict(build=code,device=device,savedLevels=expected["completed"],
        restoredCompletedSaveSHA256=original_digest,observation=outcome))
    print(case,code,"completed levels",expected["completed"],"Home seconds",outcome["elapsedToInteractiveHome"],
          "Android timeouts",len(outcome["anrEvents"]),flush=True)
    if not previous:
        release.start()
        test.shop.controls.wait(100,"RestoredCanalHome",test.shop.controls.v.is_home,170)
        after,_=game.profile()
        assert after["completed"]==100 and release.finale.timing.chest(after,2)["chapterChestSeen"]


if __name__=="__main__":
    args=argparse.ArgumentParser()
    args.add_argument("case",choices=("previous","early","late"))
    run(args.parse_args().case)
