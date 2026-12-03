"""Run the signed candidate on the authorized realme. Store personal backups encrypted on E:."""
import argparse
import base64
import ctypes
import hashlib
import io
import json
import re
import subprocess
import time
import xml.etree.ElementTree as ET
from pathlib import Path

from PIL import Image, ImageChops, ImageStat

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
WORK=Path("E:/HOTR_BuildTemp/CampaignRelease372")
PRIVATE=WORK/"PhysicalPrivate"
OUT=HERE/"Physical"
BRIDGE=["E:/AndroidDev/Sdk/platform-tools/adb.exe","-d"]
PACKAGE="com.heartoftherain.game"
DIRECTORY=f"/sdcard/Android/data/{PACKAGE}/files/Profiles/Direct132-v1"
NAMES=("profile.json","profile.backup.json")
BUILD=json.loads((HERE/"Build.json").read_bytes())


def adb(*arguments,input=None,timeout=75):
    return subprocess.run([*BRIDGE,*map(str,arguments)],input=input,capture_output=True,check=True,timeout=timeout).stdout


def device():
    assert adb("shell","getprop","ro.product.model").strip()==b"RMX3938"
    assert adb("shell","getprop","ro.kernel.qemu").strip()!=b"1"
    assert adb("shell","getprop","ro.product.cpu.abi").strip()==b"arm64-v8a"
    assert adb("shell","am","get-current-user").strip()==b"0"
    OUT.mkdir(exist_ok=True)
    PRIVATE.mkdir(exist_ok=True)


def checksum(data):
    return hashlib.sha256(data).hexdigest()


def save(name,data):
    (OUT/name).write_text(json.dumps(data,indent=2,ensure_ascii=False)+"\n",encoding="utf-8")


def profile(raw=None):
    raw=raw if raw is not None else adb("exec-out","cat",DIRECTORY+"/profile.json")
    envelope=json.loads(raw)
    assert checksum(envelope["payload"].encode())==envelope["sha256"]
    return json.loads(envelope["payload"])


def wallet(p):
    return {k:p[k] for k in ("completed","currentLevel","coins","stars","lives","tools","starting")}


def protected(data,decrypt=False):
    class Blob(ctypes.Structure):
        _fields_=[("size",ctypes.c_uint32),("data",ctypes.POINTER(ctypes.c_ubyte))]
    buf=(ctypes.c_ubyte*len(data)).from_buffer_copy(data)
    source=Blob(len(data),buf)
    result=Blob()
    crypt=ctypes.windll.crypt32.CryptUnprotectData if decrypt else ctypes.windll.crypt32.CryptProtectData
    if not crypt(ctypes.byref(source),None,None,None,None,1,ctypes.byref(result)):
        raise ctypes.WinError()
    try:
        return ctypes.string_at(result.data,result.size)
    finally:
        ctypes.windll.kernel32.LocalFree(ctypes.cast(result.data,ctypes.c_void_p))


def backup(label):
    digests={}
    for name in NAMES:
        data=adb("exec-out","cat",DIRECTORY+"/"+name)
        profile(data)
        path=PRIVATE/f"{label}-{name}.dpapi"
        if not path.exists():
            path.write_bytes(protected(data))
        assert protected(path.read_bytes(),decrypt=True)==data
        digests[name]=checksum(data)
    return digests


def write_file(name,data):
    assert name in NAMES
    dest=DIRECTORY+"/"+name
    temporary=dest+".qa372.tmp"
    adb("shell","-T","base64 -d > "+temporary,input=base64.b64encode(data))
    assert checksum(adb("exec-out","cat",temporary))==checksum(data)
    adb("shell","mv",temporary,dest)
    assert checksum(adb("exec-out","cat",dest))==checksum(data)


def restore(label):
    adb("shell","am","force-stop",PACKAGE)
    result={}
    for name in NAMES:
        data=protected((PRIVATE/f"{label}-{name}.dpapi").read_bytes(),decrypt=True)
        write_file(name,data)
        result[name]=checksum(data)
    return result


def installed():
    path=adb("shell","pm","path",PACKAGE).decode().strip().removeprefix("package:")
    digest=adb("shell","sha256sum",path).decode().split()[0]
    package=adb("shell","dumpsys","package",PACKAGE).decode(errors="replace")
    return int(re.search(r"versionCode=(\d+)",package)[1]),digest


def start():
    adb("shell","am","start","-n",PACKAGE+"/com.unity3d.player.UnityPlayerActivity")


def game_visible():
    info=adb("shell","dumpsys","activity","activities").decode(errors="replace")
    return any(PACKAGE+"/com.unity3d.player.UnityPlayerActivity" in s and ("topResumedActivity=" in s or "mResumedActivity=" in s) for s in info.splitlines())


def image():
    for index in range(5):
        try:
            frame=Image.open(io.BytesIO(adb("exec-out","screencap","-p"))).convert("RGB")
            assert frame.size==(720,1600)
            return frame
        except (OSError,subprocess.CalledProcessError):
            if index==4:raise
            time.sleep(.35)


def differs(a,b,boxes):
    return sum(sum(ImageStat.Stat(ImageChops.difference(a.crop(box),b.crop(box))).mean)/3 for box in boxes)/len(boxes)


HOME_BOXES=((8,1470,117,1550),(581,1470,696,1550),(50,107,111,166))
PREVIEW_BOXES=((53,553,77,815),(645,560,666,813),(195,1180,225,1222),(500,1180,523,1222))


def wait_view(reference,boxes,seconds=60):
    limit=time.monotonic()+seconds
    while time.monotonic()<limit:
        frame=image()
        if differs(frame,reference,boxes)<23 and game_visible():
            return frame
        time.sleep(.2)
    raise RuntimeError("Timed out waiting for the expected game screen on the realme")


def chapter_one(p):
    return next((r for r in p["rewards"] if r["key"]=="chapter-completion/1"),{})


def physical_anrs(pid):
    events=adb("logcat","-b","events","-d","-s","am_anr:I").decode(errors="replace")
    return ["binding timeout" if "trying to bind" in line else "application not responding" for line in events.splitlines() if re.search(r"\[\d+,"+pid+r","+re.escape(PACKAGE)+r",",line)]


def activity():
    tasks=adb("shell","dumpsys","activity","activities").decode(errors="replace")
    return next((re.search(r"\bu\d+ ([^\s}]+)",s)[1] for s in tasks.splitlines() if "topResumedActivity=" in s and re.search(r"\bu\d+ ([^\s}]+)",s)),"")


def checkout_labels():
    foreground=activity()
    assert foreground.startswith((PACKAGE+"/ru.rustore.","ru.vk.store/","ru.rustore.payments.sandboxbank/")),foreground
    xml=adb("exec-out","uiautomator","dump","/dev/tty").decode("utf8",errors="replace")
    tree=ET.fromstring(xml[xml.index("<hierarchy"):xml.index("</hierarchy>")+12])
    selected=[]
    for item in tree.iter("node"):
        label=item.get("text","") or item.get("content-desc","")
        # Retain only provider controls, never account or instrument details.
        if len(label)<90 and re.search(r"тестов|test purchase|сбп|faster|способ оплаты|payment method|buy for|купить за|test bank|сценар|successful|оплатить|payment completed|платёж выполнен|вернуться в магазин|back to store",label,re.I) and "@" not in label:
            selected.append(dict(label=label,bounds=item.get("bounds")))
    return foreground,selected


def cold99():
    assert installed()==(372,BUILD["sha256"])
    home=Image.open(OUT/"AfterUpgradeHome.webp").convert("RGB")
    preview=Image.open(OUT/"ActualPlayerLevel51Preview.webp").convert("RGB")
    assert differs(home,preview,HOME_BOXES)>35 and differs(home,preview,PREVIEW_BOXES)>35
    source=Path("E:/HOTR_BuildTemp/ChapterTwoFinale368/Before-100.json").read_bytes()
    sha=checksum(source)
    expected=profile(source)
    assert sha==json.loads((HERE/"Startup99/AndroidDiagnostic.json").read_bytes())["initialFileSHA256"]
    assert expected["completed"]==99 and not expected["rewards"]
    owner=profile()
    assert owner["completed"]==50 and chapter_one(owner)["chapterChestSeen"]
    assert not any(a["state"] in ("Reserved","Started") for a in owner["attempts"])
    adb("shell","am","force-stop",PACKAGE)
    original=backup("OwnerAfterUpgrade372")
    trials=[]
    try:
        for index in range(1,4):
            adb("shell","am","force-stop",PACKAGE)
            for name in NAMES:
                write_file(name,source)
            began=time.monotonic()
            start()
            while not chapter_one(profile()).get("chapterChestSeen"):
                assert time.monotonic()-began<95,"The physical cold launch did not finish the chapter chest"
                time.sleep(.15)
            wait_view(home,HOME_BOXES)
            ready=time.monotonic()-began
            adb("shell","input","tap",360,1315)
            shown=wait_view(preview,PREVIEW_BOXES,20)
            shown.save(OUT/f"Cold99-{index}-Preview.webp",quality=92)
            adb("shell","input","keyevent","KEYCODE_BACK")
            wait_view(home,HOME_BOXES,20)
            elapsed=time.monotonic()-began
            pid=adb("shell","pidof",PACKAGE).decode().strip()
            assert pid.isdigit()
            after=profile()
            assert after["attempts"]==expected["attempts"] and (after["completed"],after["stars"],after["coins"])==(99,99,expected["coins"]+1000)
            assert all(after[k]==[v+3 for v in expected[k]] for k in ("tools","starting")) and len(after["rewards"])==1
            trials.append(dict(trial=index,secondsToHomeAfterChest=round(ready,2),secondsThroughPreviewAndBack=round(elapsed,2),
                openedAndClosedPreview=True,anrEvents=physical_anrs(pid),preservedWins=len(after["attempts"]),coins=after["coins"]))
            print("Cold launch",index,trials[-1],flush=True)
    finally:
        restored=restore("OwnerAfterUpgrade372")
        assert restored==original and profile()==owner
        start()
    wait_view(home,HOME_BOXES,100)
    now=profile()
    assert wallet(now)==wallet(owner) and now["attempts"]==owner["attempts"] and now["directPurchaseReceipts"]==owner["directPurchaseReceipts"]
    save("Cold99.json",dict(model="realme Note 60x",android=16,abi="arm64-v8a",apkSHA256=BUILD["sha256"],inputSaveSHA256=sha,trials=trials,restoredBothOriginalFiles=restored==original,restoredOwnerWallet=wallet(now),restoredOwnerAttempts=len(now["attempts"])))


def upgrade():
    previous,digest=installed()
    if (OUT/"Upgrade.json").exists():
        assert previous==372 and digest==BUILD["sha256"]
        return
    assert previous==360
    before=profile()
    assert not any(a["state"] in ("Reserved","Started") for a in before["attempts"])
    assert all(i["phase"] in ("Terminal","Acknowledged") for i in before["directPurchaseIntents"])
    digests=backup("BeforeUpdate360")
    apk=ROOT/"Release/RuStore/Builds"/f"GoldenHeart_{BUILD['version']}_372.apk"
    assert checksum(apk.read_bytes())==BUILD["sha256"]
    assert b"Success" in adb("install","-r",apk,timeout=220)
    assert installed()==(372,BUILD["sha256"])
    assert all(checksum(adb("exec-out","cat",DIRECTORY+"/"+k))==v for k,v in digests.items())
    save("Upgrade.json",dict(model="realme Note 60x (RMX3938)",android=adb("shell","getprop","ro.build.version.release").decode().strip(),abi="arm64-v8a",oldCode=previous,oldSHA256=digest,code=372,apkSHA256=BUILD["sha256"],existingSaveHashes=digests,existingWallet=wallet(before),preservedAttempts=len(before["attempts"]),installPreservedBothFiles=True))
    start()


if __name__=="__main__":
    arg=argparse.ArgumentParser()
    arg.add_argument("action",choices=("upgrade","cold99","checkout-labels","look"))
    cfg=arg.parse_args()
    device()
    if cfg.action=="upgrade":
        upgrade()
    elif cfg.action=="cold99":
        cold99()
    elif cfg.action=="checkout-labels":
        foreground,labels=checkout_labels()
        print(json.dumps(dict(activity=foreground,controls=labels),ensure_ascii=True))
    else:
        assert game_visible()
        image().save(WORK/"PhysicalScreen.jpg",quality=93)
