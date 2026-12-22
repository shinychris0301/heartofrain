"""Exercise one QA APK with Android taps and swipes on the single LDPlayer guest."""
import argparse
import json
import os
from pathlib import Path
import struct
import subprocess
import sys
import time

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "Tools"))
from hotr_ldplayer import find_ldconsole

ADB = Path("F:/AndroidDev/Sdk/platform-tools/adb.exe")
CONSOLE = find_ldconsole()
PACKAGE = "com.heartoftherain.chapter4review"
ACTIVITY = PACKAGE + "/com.unity3d.player.UnityPlayerActivity"
FILES = f"/sdcard/Android/data/{PACKAGE}/files"
MODEL = "HeartRainChapter3Text376"
SERIAL = "127.0.0.1:5589"
ADB_PORT = "5049"
GUEST = ["17",MODEL]


def run(*words, timeout=30, check=True):
    return subprocess.run([str(x) for x in words], timeout=timeout, check=check, capture_output=True)


def adb(*words, timeout=20, check=True):
    result=run(ADB,"-P",ADB_PORT,"-s",SERIAL,*words,timeout=timeout,check=False)
    if result.returncode and any(s in result.stderr for s in (b"not found",b"offline",b"no devices")):
        run(ADB,"-P",ADB_PORT,"connect",SERIAL,timeout=20)
        result=run(ADB,"-P",ADB_PORT,"-s",SERIAL,*words,timeout=timeout,check=check)
    elif check:
        result.check_returncode()
    return result.stdout


def guard_single():
    rows = run(CONSOLE, "list2").stdout.decode(errors="replace").splitlines()
    guests = [line.split(",") for line in rows if len(line.split(",")) >= 7 and line.split(",")[5] != "-1"]
    if len(guests) != 1 or guests[0][:2] != GUEST:
        raise RuntimeError(f"Expected just the dedicated test guest, got {guests}")
    if run(ADB,"-P",ADB_PORT,"-s",SERIAL,"get-state",check=False).stdout.strip() != b"device":
        run(ADB,"-P",ADB_PORT,"connect",SERIAL,timeout=20)
    if adb("shell", "getprop", "ro.product.model").decode().strip() != MODEL:
        raise RuntimeError("ADB selected a different device")


def state():
    try:
        return json.loads(adb("exec-out", "cat", f"{FILES}/chapter4-state.json", timeout=5))
    except (ValueError, subprocess.SubprocessError):
        return None


def stash(path, data):
    temporary = path.with_suffix(".pending")
    temporary.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    deadline = time.monotonic() + 3
    while True:
        try:
            temporary.replace(path)
            return
        except PermissionError as error:
            # A Windows reader can briefly hold the previous receipt without delete sharing.
            if getattr(error, "winerror", None) not in (5, 32, 33) or time.monotonic() >= deadline:
                raise
            time.sleep(.1)


def capture(path):
    raw = adb("exec-out", "screencap", timeout=10)
    width, height, rgba = struct.unpack_from("<III", raw)
    if (width, height, rgba) != (900, 1600, 1):
        raise RuntimeError(f"Unexpected screenshot format {width} {height} {rgba}")
    image = Image.frombytes("RGBA", (width, height), raw[-width*height*4:]).convert("RGB")
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path, quality=86, method=2)
    return path.name


def button(data, *tokens):
    tokens = {x.casefold() for x in tokens}
    return next((b for b in data.get("buttons") or [] if any(str(b.get(k, "")).casefold() in tokens
                 for k in ("name","action","label"))), None)


def tap(b):
    x, y = round(b["x"]), round(b["y"])
    adb("shell", "input", "touchscreen", "swipe", x, y, x + 1, y + 1, 260)


def gesture(move):
    sx, sy, ex, ey = (round(move[key]) for key in ("sx", "sy", "ex", "ey"))
    if move["kind"] == "tap":
        adb("shell", "input", "touchscreen", "swipe", sx, sy, sx + 1, sy + 1, 150)
    else:
        adb("shell", "input", "touchscreen", "swipe", sx, sy, ex, ey, 240)


def send_move(data, move):
    level, turn, fingerprint = (data[key] for key in ("level", "turn", "fingerprint"))
    still_settled = lambda s: s.get("level")==level and s.get("turn")==turn and s.get("canAct") and s.get("fingerprint")==fingerprint
    for tries in range(3):
        try:
            gesture(move)
        except subprocess.CalledProcessError as error:
            print(f"L{level} move {turn+1} input exit {error.returncode}",flush=True)
            guard_single()
        deadline = time.monotonic() + 1.8
        while time.monotonic() < deadline:
            observed = state()
            if observed and not still_settled(observed):
                return
            time.sleep(.18)
        observed = state()
        if not observed or not still_settled(observed):
            return
    raise RuntimeError(f"L{level} ignored move {turn+1} after three attempts on the same board")


def seed_level(directory, level, stock=0, playback=1):
    guard_single()
    request = directory / "stage.json"
    stash(request, {"level": level, "stock": stock, "playback": playback})
    adb("shell", "am", "force-stop", PACKAGE)
    adb("shell", "mkdir", "-p", FILES)
    adb("shell", "rm", "-f", f"{FILES}/chapter4-state.json")
    adb("push", request, f"{FILES}/stage.json")
    adb("shell", "am", "start", "-n", ACTIVITY)


def wait_state(predicate, seconds=35):
    deadline = time.monotonic() + seconds
    while time.monotonic() < deadline:
        data = state()
        if data and predicate(data):
            return data
        time.sleep(.15)
    data = state() or {}
    print("last state",json.dumps({k:v for k,v in data.items() if k not in ("pieces","active")}),flush=True)
    raise RuntimeError("Timed out waiting for settled Android state")


def enter(directory, level):
    is_preview = lambda s: s.get("preview")==level and button(s,"play") is not None
    at_home = lambda s: s.get("completed")==level-1 and s.get("home") and button(s,"prelevel") is not None
    opening = lambda s: s.get("level")==level and s.get("turn")==0 and s.get("status")=="Playing"
    data = wait_state(lambda s: is_preview(s) or at_home(s) or opening(s), 90)
    if gift:=button(data,"Tap Daily Gift"):
        tap(gift)
        deadline=time.monotonic()+15
        while time.monotonic()<deadline:
            data=state() or {}
            if confirm:=button(data,"Close Daily Gift","Acknowledge Daily Gift","Continue Daily Gift"):
                tap(confirm)
                break
            time.sleep(.45)
    if not is_preview(data) and not opening(data):
        time.sleep(2)
        for _ in range(3):
            data = wait_state(lambda s: is_preview(s) or at_home(s) or opening(s), 35)
            if is_preview(data) or opening(data):
                break
            tap(button(data,"prelevel"))
            time.sleep(1.5)
    data = wait_state(lambda s: is_preview(s) or opening(s))
    if is_preview(data):
        capture(directory / f"L{level}-Preview.webp")
        tap(button(data,"play"))
    return wait_state(lambda s: s.get("level")==level and s.get("turn")==0 and s.get("canAct"), 90)


def end_attempt(directory, level, data):
    if data["status"]=="Won":
        return wait_state(lambda s: s.get("attemptState")=="Won" and s["completed"]==level, 30)
    offer=wait_state(lambda s: button(s,"Continue close","CloseHit") is not None
                     or s.get("attemptState")=="Lost", 15)
    if offer.get("attemptState")!="Lost":
        close=button(offer,"Continue close","CloseHit")
        tap(close)
    confirm=wait_state(lambda s: button(s,"End attempt","end") is not None or s.get("attemptState")=="Lost", 12)
    if confirm.get("attemptState")!="Lost":
        tap(button(confirm,"End attempt","end"))
    return wait_state(lambda s: s.get("attemptState")=="Lost" and s["completed"]==level-1, 25)


def play_level(directory, level, decline=True, pace=0, playback=1, attach=False):
    result_path=directory / f"L{level}.json"
    if not attach:
        seed_level(directory,level,playback=playback)
    opening=enter(directory,level)
    data=opening
    next_single_check=time.monotonic()+15
    attempt={"level": level, "serial": SERIAL, "mode":"visible current-board choices",
             "seed": opening["seed"], "moveBudget": opening["budget"], "goals": opening["goals"],
             "playbackSpeed": opening["playback"],
             "before": {k: opening[k] for k in ("completed","lives","coins","stars","tools","starting")},
             "opening":capture(directory / f"L{level}-Opening.webp"),"inputs":[]}
    stash(result_path,attempt)
    while data["status"]=="Playing":
        if time.monotonic()>=next_single_check:
            guard_single()
            next_single_check=time.monotonic()+15
        move=data.get("next")
        if not move or not move.get("kind"):
            raise RuntimeError(f"Playing level {level} has no visible input at move {data['turn']}")
        turn=data["turn"]
        moves=data["moves"]
        previous=data["fingerprint"]
        send_move(data,move)
        result=wait_state(lambda s: s.get("level")==level and
            ((s.get("turn",0)>turn and s.get("canAct")) or
             (s.get("status") in ("Won","Out of moves","No legal moves","Resolution limit") and not s["busy"]) or
             s.get("attemptState")=="Won"), 45)
        if result.get("attemptState")!="Won" and (result["turn"]!=turn+1 or result["moves"]!=moves-1):
            raise RuntimeError(f"Input charged incorrectly on level {level} at move {turn+1}")
        attempt["inputs"].append(dict(move,before=previous,after=result.get("fingerprint"),
                                      remaining=result.get("goals"),choices=data["legal"]))
        data=result
        stash(result_path,attempt)
        if pace:time.sleep(pace)
    attempt.update(status=data["status"] or "Won", remaining=data.get("goals"), effects=data.get("effects"),
                   movesLeft=attempt["moveBudget"]-len(attempt["inputs"]),
                   terminal=capture(directory / f"L{level}-Terminal.webp"))
    stash(result_path,attempt)
    if data.get("status") not in ("Won","Out of moves") and data.get("attemptState")!="Won":
        raise RuntimeError(f"Unsettled terminal status on level {level}: {data.get('status')}")
    if decline or data.get("status")=="Won":
        wallet=end_attempt(directory,level,data)
        before=attempt["before"]
        attempt["settlement"]={k:wallet[k] for k in ("attemptState","lives","coins","stars","completed","tools","starting")}
        if wallet["attemptState"]=="Won":
            assert wallet["coins"]==before["coins"]+50 and wallet["stars"]==before["stars"]+1
        else:
            assert wallet["coins"]==before["coins"] and wallet["lives"]==before["lives"]-1
        assert wallet["tools"]==before["tools"] and wallet["starting"]==before["starting"]
        stash(result_path,attempt)
    print(f"L{level} {attempt['status']} {len(attempt['inputs'])}/{attempt['moveBudget']}",flush=True)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory",type=Path)
    parser.add_argument("--first",type=int,default=151)
    parser.add_argument("--last",type=int,default=200)
    parser.add_argument("--levels",type=lambda arg:[int(n) for n in arg.split(",")])
    parser.add_argument("--no-decline",action="store_true")
    parser.add_argument("--pace",type=float,default=0)
    parser.add_argument("--playback",type=float,default=1)
    parser.add_argument("--attach",action="store_true",help="Use the open Home or level preview for the first stage")
    args=parser.parse_args()
    args.directory.mkdir(exist_ok=True,parents=True)
    os.environ.setdefault("ANDROID_USER_HOME",str(args.directory.parent/"AndroidUser"))
    guard_single()
    sha=adb("shell","pm","path",PACKAGE).decode().strip().removeprefix("package:")
    if not sha:
        raise RuntimeError("Install the isolated Chapter 4 QA package")
    digest=adb("shell","sha256sum",sha).decode().split()[0]
    stash(args.directory/"Device.json",{"serial":SERIAL,"guest":MODEL,"instances":1,"apkSHA256":digest})
    for index,n in enumerate(args.levels or range(args.first,args.last+1)):
        record=args.directory/f"L{n}.json"
        if record.exists() and json.loads(record.read_bytes()).get("settlement"):
            continue
        try:
            play_level(args.directory,n,not args.no_decline,args.pace,args.playback,attach=args.attach and index==0)
        except Exception as error:
            data=state()
            stash(args.directory/f"L{n}-Failure.json",{"error":str(error),"state":data})
            capture(args.directory/f"L{n}-Failure.webp")
            raise


if __name__=="__main__":
    main()
