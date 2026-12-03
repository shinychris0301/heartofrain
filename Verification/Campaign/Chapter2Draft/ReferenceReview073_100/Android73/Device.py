import hashlib
import json
import subprocess
import time
from pathlib import Path

run=Path(__file__).resolve().parents[1]
evidence=run/"Evidence"
package="com.hotr.referenceopening73"
old_package="com.hotr.chaptertwo20261123"
serial="emulator-5554"
adb=Path("E:/AndroidDev/Sdk/platform-tools/adb.exe")
def tool(*args,timeout=80):
    return subprocess.run([str(adb),"-s",serial,*args],capture_output=True,check=True,timeout=timeout).stdout
def command(*args):
    return tool("shell",*args).decode("utf-8").strip()
def package_hash(name):
    where=command("pm","path",name).split("package:")[1].strip()
    return command("sha256sum",where).split()[0]
def store(name,data):
    (evidence/name).write_text(json.dumps(data,indent=2)+"\n",encoding="utf-8")
def stage(name,timeout=120):
    end=time.monotonic()+timeout
    while time.monotonic()<end:
        try:
            b=tool("exec-out","cat",f"/sdcard/Android/data/{package}/files/{name}.json")
            data=json.loads(b)
            if data["package"]==package and data["stage"]==name:
                (evidence/(name+".json")).write_bytes(b)
                png=tool("exec-out","screencap","-p")
                assert png.startswith(b"\x89PNG")
                (evidence/(name+".png")).write_bytes(png)
                return data
        except (subprocess.CalledProcessError,ValueError,KeyError):
            pass
        time.sleep(1)
    raise RuntimeError("Android report timed out for "+name)

apk=run/"GoldenHeart_ReferenceOpening073.apk"
installed=tool("install","-r",str(apk),timeout=180).decode("utf-8")
assert "Success" in installed
pid_before=package_hash(old_package)
sha=hashlib.sha256(apk.read_bytes()).hexdigest()
assert package_hash(package)==sha
launch=command("am","start","-W","-S","-n",package+"/com.unity3d.player.UnityPlayerActivity")
assert "Status: ok" in launch
a=stage("Opening")
assert (a["level"],a["turn"],a["moves"],a["eggs"],a["bottles"],a["dryFloor"],a["boardCells"])==(73,0,18,79,2,86,86)
assert a["rocketColumns"]==[2,4,6] and a["uprightBottleColumns"]==[3,5] and a["horizontalRockets"]==3
assert a["definitionSHA256"].lower()==json.loads((evidence/"CompiledSources.json").read_text())["HeartOfTheRain\\M47\\Data\\Levels\\C02_L073.json"]
x,y=a["tapXY"]
command("input","tap",str(x),str(y))
b=stage("AfterTap")
assert (b["turn"],b["moves"],b["bottles"],b["eggsAfterDischarge"])==(1,17,0,63)
assert b["bottleHits"]==[3,3] and b["dischargedColumns"]==[3,5] and b["fingerprint"]!=a["fingerprint"]
# A new process opens the same fresh board for the human reviewer.
command("am","force-stop",package)
command("rm","-f",f"/sdcard/Android/data/{package}/files/Opening.json")
assert "Status: ok" in command("am","start","-W","-n",package+"/com.unity3d.player.UnityPlayerActivity")
initial=stage("Opening")
assert initial["fingerprint"]==a["fingerprint"] and package_hash(old_package)==pid_before
store("AndroidAssessment.json",{"result":"PASS", "serial":serial,"android":command("getprop","ro.build.version.release"),
      "sdk":command("getprop","ro.build.version.sdk"),"package":package,"sha256":sha,"unityProjection":initial["unity"],
      "graphics":initial["graphics"],"openingFingerprint":a["fingerprint"],"tap":a["tapXY"],"afterTapFingerprint":b["fingerprint"],
      "checks":["installed APK SHA-256","embedded live definition SHA-256","18 moves, 79 eggs, 86-cell dry board","three horizontal Rockets",
      "two upright three-hit bottles","real center Rocket touch","both ten-cell columns discharged","63 eggs at discharge",
      "one accepted move","fresh 18-move board restored"],"previousPackage":old_package,"previousApkSha256":pid_before})
print("Android opening, center Rocket and fresh reset verified.")
