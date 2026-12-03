"""Check each free lesson and spend each stocked tool on a separate release QA player."""
import hashlib
import importlib.util
import json
import os

import play_release as release

game=release.game
output=release.HERE/"Boosters"
output.mkdir(exist_ok=True)
source=release.HERE.parent/"BoosterSelection/check_device.py"
spec=importlib.util.spec_from_file_location("stocked_tool_review",source)
review=importlib.util.module_from_spec(spec)
spec.loader.exec_module(review)
review.OUTPUT=output
review.WORK=release.WORK
game.ADB[2]=os.environ.get("HOTR_BOOSTER_QA_DEVICE","emulator-5586")
review.DEVICE_MODEL={"emulator-5584":b"ReleaseFeatures371","emulator-5586":b"ReleaseTools371"}[game.ADB[2]]
game.IDENTITIES[game.ADB[2]]=review.DEVICE_MODEL
game.IMAGES=output


def installed():
    game.identity()
    build=json.loads(release.BUILD.read_bytes())
    if f"versionCode={release.CODE} ".encode() not in game.adb("shell","dumpsys","package",game.PACKAGE):
        original=release.WORK/"OriginalToolClone.json"
        game.adb("shell","am","force-stop",game.PACKAGE)
        if not original.exists():
            game.adb("pull",game.PROFILE,original)
        app=release.HERE.parents[2]/f"Release/RuStore/Builds/GoldenHeart_{build['version']}_{build['versionCode']}.apk"
        assert b"Success" in game.adb("install","-r",app)
    assert release.installed_hash()==build["sha256"]


if __name__=="__main__":
    installed()
    receipt=output/"Results.json"
    results=json.loads(receipt.read_bytes()) if receipt.exists() else {}
    for n in review.TOOLS:
        if str(n) not in results:
            results[str(n)]=review.free_lesson(n)
            game.write(receipt,results)
            print("Checked booster tutorial",n,flush=True)
    if not (release.FEATURES/"Settings.json").exists():
        fixture=release.WORK/"LevelTwoFeatureSave.json"
        data=json.loads(fixture.read_bytes())
        assert hashlib.sha256(data["payload"].encode()).hexdigest()==data["sha256"]
        p=json.loads(data["payload"])
        assert p["completed"]==2 and [a["level"] for a in p["attempts"] if a["firstClear"]]==[1,2]
        game.identity()
        game.adb("shell","am","force-stop",game.PACKAGE)
        for dest in (game.PROFILE,game.PROFILE.replace("profile.json","profile.backup.json")):
            game.adb("push",fixture,dest)
        assert game.profile()[0]==p
        if not (release.FEATURES/"Pages.json").exists():
            release.start()
            release.feature_device.run(final=True,root=release.FEATURES,device=game.ADB[2])
        release.settings_device.run(final=True,root=release.FEATURES,device=game.ADB[2])
