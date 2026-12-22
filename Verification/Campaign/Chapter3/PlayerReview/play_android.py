"""Play the signed campaign on one named QA instance, through the ordinary Android UI."""
import argparse
import hashlib
import json
import subprocess
import sys
import time
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "Tools"))
from hotr_ldplayer import find_ldconsole

HERE = Path(__file__).resolve().parent
CAMPAIGN = HERE.parents[1]
sys.path.insert(0, str(CAMPAIGN / "Integrated001_100"))
import play_device as game
from device_visuals import Visuals, point

WORK = Path("F:/HOTR_BuildTemp/ChapterThreePlayerReview")
BOARDS = WORK / "Boards"
OLD = Path("F:/HOTR_BuildTemp/ChapterThree150")
OUTPUT = HERE / "Android"
CONSOLE = str(find_ldconsole())
SERIAL = "127.0.0.1:5589"
INTRO = {101, 121, 141, 145}
PROFILE_NAMES = ("profile.json", "profile.backup.json")
game.ADB = [game.ADB[0], "-P", "5037", "-s", SERIAL]
component = game.PACKAGE + "/com.unity3d.player.UnityPlayerActivity"


def one_player():
    rows = subprocess.check_output([CONSOLE, "list2"]).decode(errors="replace").splitlines()
    live = [row.split(",") for row in rows if len(row.split(",")) >= 7 and row.split(",")[5] != "-1"]
    if len(live) != 1 or live[0][:2] != ["17", "HeartRainChapter3Text376"]:
        raise RuntimeError("This review requires the single dedicated chapter-three LDPlayer")
    subprocess.run([game.ADB[0], "-P", "5037", "connect", SERIAL], check=True, capture_output=True, timeout=12)
    if game.adb("shell", "getprop", "ro.product.model").strip() != b"HeartRainChapter3Text376":
        raise RuntimeError("Wrong Android serial or model")


def digest(raw):
    return hashlib.sha256(raw).hexdigest()


def install_check():
    one_player()
    installed = game.adb("shell", "dumpsys", "package", game.PACKAGE)
    code = next((n for n in (377,378,379,380) if f"versionCode={n} ".encode() in installed), None)
    if code is None:
        raise RuntimeError("The signed chapter-three review build is required")
    build = json.loads((CAMPAIGN / f"Release{code}/Build.json").read_bytes())
    pkg = game.adb("shell", "pm", "path", game.PACKAGE).decode().strip().removeprefix("package:")
    assert game.adb("shell", "sha256sum", pkg).decode().split()[0] == build["sha256"]
    return build


def save_slot(name, raw):
    dest = game.PROFILE.replace("profile.json", name)
    transit = WORK / "Android/transit.json"
    transit.write_bytes(raw)
    game.adb("push", transit, dest + ".review-qa")
    game.adb("shell", "mv", dest + ".review-qa", dest)
    assert digest(game.adb("exec-out", "cat", dest)) == digest(raw)


def backup():
    folder = WORK / "Backup"
    if (folder / "Backup.json").exists():
        return
    current, _ = game.profile()
    assert current["completed"] == 101 and current["attempts"][-1]["state"] == "Won"
    hashes = {}
    for name in PROFILE_NAMES:
        raw = game.adb("exec-out", "cat", game.PROFILE.replace("profile.json", name))
        (folder / name).write_bytes(raw)
        hashes[name] = digest(raw)
    game.write(folder / "Backup.json", hashes)


def restore():
    one_player()
    game.adb("shell", "am", "force-stop", game.PACKAGE)
    folder = WORK / "Backup"
    hashes = json.loads((folder / "Backup.json").read_bytes())
    for name in PROFILE_NAMES:
        raw = (folder / name).read_bytes()
        assert digest(raw) == hashes[name]
        save_slot(name, raw)
    game.write(OUTPUT / "Restoration.json", hashes)


def stage(n):
    one_player()
    folder = WORK / "Backup"
    source = Path("F:/HOTR_BuildTemp/ChapterReward375/Unpaid100.json") if n == 101 else folder / PROFILE_NAMES[0]
    wrap = json.loads(source.read_bytes())
    p = json.loads(wrap["payload"])
    assert not any(a["level"] >= n for a in p["attempts"])
    p.update(completed=n-1, currentLevel=n)
    wrap["payload"] = json.dumps(p, ensure_ascii=False, separators=(",", ":"))
    wrap["sha256"] = digest(wrap["payload"].encode())
    raw = json.dumps(wrap, ensure_ascii=False, separators=(",", ":")).encode()
    game.adb("shell", "am", "force-stop", game.PACKAGE)
    for name in PROFILE_NAMES:
        save_slot(name, raw)
    game.adb("shell", "am", "start", "-n", component)


class Review(game.Play):
    def __init__(self):
        self.v = Visuals(game.WORK)
        self.home = Image.open(OUTPUT / "HomeReference.webp").convert("RGB")
        self.chest = Image.open(CAMPAIGN / "Release376/Android-MigratedChapter2Chest.webp").convert("RGB")
        self.tag = ""
        self.v.is_home = lambda im: self.v.distance(im, self.home, [(50,50,165,111),(721,1232,766,1286),(76,1437,118,1490)]) < 29
        self.cards = {}
        for n in INTRO:
            captured=OUTPUT/"Images"/f"L{n}-LossTest-Introduction.webp"
            prior=OLD/f"EffectsDevice/Intro{n}-04.png"
            self.cards[n]=Image.open(captured if captured.exists() else prior).convert("RGB")
        # The tutorial panel is anchored to the top of the screen. Match the
        # native template's width to Android while preserving its aspect ratio.
        self.guides = []
        for step in (1, 2):
            with Image.open(HERE.parent / "Tutorials" / f"LockerRocket{step}.webp") as frame:
                self.guides.append(frame.convert("RGB").resize((900, 2000), Image.Resampling.LANCZOS))
        game.capture = self.capture

    def locker_prompt(self, im, step, expected):
        caption = [(131, 288, 780, 455)]
        expected_distance = self.v.distance(im, self.guides[step], caption)
        other_distance = self.v.distance(im, self.guides[1 - step], caption)
        return self.v.moves(im) == expected and expected_distance < 21 and expected_distance + 3 < other_distance

    def capture(self, im, n, name):
        path = OUTPUT / "Images" / f"L{n}-{self.tag}{name}.webp"
        path.parent.mkdir(parents=True, exist_ok=True)
        im.save(path, "WEBP", quality=86, method=2)
        return path.relative_to(OUTPUT).as_posix()

    def open_preview(self, n):
        deadline = time.monotonic() + 115
        last_tap = 0
        while time.monotonic() < deadline:
            im = game.screen()
            if self.v.is_preview(im):
                return
            now = time.monotonic()
            if now-last_tap > 2.25:
                if self.v.distance(im, self.chest, [(116,478,170,569),(735,813,793,890),(319,940,346,968)]) < 28:
                    game.tap(450,945)
                    last_tap=now
                elif self.v.is_home(im):
                    game.tap(450,1248)
                    last_tap=now
                elif now > deadline-95 and not game.in_game():
                    state,_=game.profile()
                    if state["completed"]==n-1 and not any(a["state"] in ("Started","Reserved") for a in state["attempts"]):
                        game.relaunch_from_settled(n-1,{})
                    last_tap=now
            time.sleep(.16)
        self.capture(im,n,"PreviewTimeout")
        raise RuntimeError(f"L{n} preview unavailable")

    def opening(self, n, mode, rec):
        p,_ = game.profile()
        active = next((a for a in reversed(p["attempts"]) if a["level"]==n and a["state"] in ("Reserved","Started")),None)
        fresh = active is None
        if fresh:
            self.open_preview(n)
            rec["before"] = game.wallet(game.profile()[0])
            game.tap(450,1264)
        begin = time.monotonic()
        until = begin+(115 if mode=="clear" else 52)
        next_entry_check=begin+5
        seen = []
        status = []
        route = None
        while time.monotonic() < until:
            im = game.screen()
            elapsed = time.monotonic()-begin
            p,_ = game.profile()
            active = next((a for a in reversed(p["attempts"]) if a["level"]==n and a["state"] in ("Reserved","Started")),None)
            if active is None and fresh and time.monotonic()>next_entry_check and (self.v.is_home(im) or self.v.is_preview(im)):
                self.open_preview(n)
                time.sleep(.35)
                game.tap(450,1264)
                next_entry_check=time.monotonic()+7
                continue
            if active is not None:
                rec.update(seed=active["seed"], attempt=active["id"], definitionSHA256=active["config"])
                if not status or status[-1][0]!=active["state"]:
                    status.append((active["state"],round(elapsed,2)))
                prefix=BOARDS/f"L{n}-{active['seed']}-{mode}"
                if not prefix.with_suffix(".observe").exists():
                    game.write(prefix.with_suffix(".observe"),dict(level=n,seed=active["seed"],config=active["config"],mode=mode))
                if route is None and prefix.with_suffix(".result").exists():
                    route=json.loads(prefix.with_suffix(".result").read_bytes())
                    if route["status"] not in ("Won","Out of moves"):
                        raise RuntimeError(route.get("error") or route["status"])
                    if route["status"]=="Out of moves":
                        route["status"]="OutOfMoves"
            if n in INTRO:
                distance=self.v.distance(im,self.cards[n],[(155,825,745,875),(152,941,744,1000)])
                seen.append([round(elapsed,2),round(distance,2)])
                if distance<17 and "cardImage" not in rec:
                    rec["cardImage"]=self.capture(im,n,"Introduction")
            if active is not None and active["state"]=="Started" and route:
                if self.board_seen(im,route,route["openingColors"],route["budget"]):
                    if n not in INTRO or not fresh or elapsed>=12:
                        rec.update(opening=self.capture(im,n,"Opening"),budget=route["budget"],goals=route["openingGoals"],startupStates=status)
                        if n in INTRO:
                            rec["cardSamples"]=seen
                        return route
            time.sleep(.12)
        self.capture(im,n,"OpeningTimeout")
        raise RuntimeError(f"L{n} cannot confirm opening. states={status}, OCR={self.v.moves(im)}, route={route and route['status']}")

    def decline(self,n,rec):
        p,_=game.profile()
        attempt=next(a for a in reversed(p["attempts"]) if a["id"]==rec["attempt"])
        assert attempt["continuation"]["phase"]=="Awaiting" and p["lives"]==rec["before"]["lives"]
        time.sleep(2)
        rec["offer"]=self.capture(game.screen(),n,"ContinueOffer")
        game.adb("shell","input","keyevent","KEYCODE_BACK")
        time.sleep(.7)
        game.tap(450,1060)
        limit=time.monotonic()+15
        while time.monotonic()<limit:
            p,_=game.profile()
            a=next(a for a in reversed(p["attempts"]) if a["id"]==rec["attempt"])
            if a["state"]=="Lost":
                break
            time.sleep(.22)
        else:
            self.capture(game.screen(),n,"LossTimeout")
            raise RuntimeError(f"L{n} loss did not settle")
        assert a["awardedCoins"]==a["awardedStars"]==0
        assert p["completed"]==n-1 and p["lives"]==rec["before"]["lives"]-1
        assert p["coins"]==rec["before"]["coins"]
        self.wait(n,"RetryPreview",self.v.is_preview,30)
        rec["status"]="Lost"
        return p,a

    def play(self,n,mode):
        self.tag = {"loss":"LossTest-","clear":"Finale-"}.get(mode,"")
        path=OUTPUT/"Stages"/f"L{n}-{mode}.json"
        rec=json.loads(path.read_bytes()) if path.exists() else dict(level=n,mode=mode,inputs=[])
        if rec.get("status") in ("Won","Lost"):
            return rec
        p,_=game.profile()
        active=next((a for a in reversed(p["attempts"]) if a["level"]==n and a["state"] in ("Reserved","Started")),None)
        if rec.get("seed") and active and rec["seed"]==active["seed"] and rec.get("opening"):
            route=json.loads((BOARDS/f"L{n}-{active['seed']}-{mode}.result").read_bytes())
            route["status"]="OutOfMoves" if route["status"]=="Out of moves" else route["status"]
        else:
            before_attempts=list(p["attempts"])
            rec["retryAfterLoss"]=any(a["level"]==n and a["state"]=="Lost" for a in before_attempts)
            route=self.opening(n,mode,rec)
            if n in INTRO:
                assert ("cardImage" in rec) != rec["retryAfterLoss"], (n,rec["retryAfterLoss"],rec.get("cardImage"))
            game.write(path,rec)
        print(f"L{n} {mode} seed {rec['seed']}, {len(route['moves'])} touches",flush=True)
        for ix in range(len(rec["inputs"]),len(route["moves"])):
            if n==145 and ix<2:
                expected=route["budget"]-ix
                im=self.wait(n,f"Rocket{ix+1}Ready",lambda f:self.locker_prompt(f,ix,expected),22)
                before_prompt=self.capture(im,n,f"Guide{ix+1}-Before")
                game.tap(*point(route["columns"],route["rows"],0,route["rows"]-1))
                game.tap(111,1476)
                time.sleep(.5)
                im=game.screen()
                current,_=game.profile()
                assert self.locker_prompt(im,ix,expected) and current["tools"]==rec["before"]["tools"]
                rec.setdefault("blockedInputs",[]).append(dict(step=ix+1,moves=expected,tools=current["tools"],
                    ready=before_prompt, screen=self.capture(im,n,f"Guide{ix+1}")))
            self.perform(n,route,ix,rec)
            game.write(path,rec)
        if route["status"]=="Won":
            p,_=game.profile()
            a=next(a for a in reversed(p["attempts"]) if a["id"]==rec["attempt"])
            assert a["state"]=="Won" and a["firstClear"] and p["completed"]==n
            assert (a["awardedCoins"],a["awardedStars"])==(50,1)
            assert p["coins"]==rec["before"]["coins"]+50 and p["stars"]==rec["before"]["stars"]+1
            rec["status"]="Won"
        else:
            p,a=self.decline(n,rec)
        assert not any(a["selected"]) and not a["toolCommands"]
        rec.update(after=game.wallet(p),settledState=a["state"],effects=sorted({e for m in route["moves"] for e in m["effects"]}))
        game.write(path,rec)
        print(f"L{n} {mode} {rec['status']} {len(rec['inputs'])} actions",flush=True)
        return rec

    def run(self,first,last):
        build=install_check()
        backup()
        for n in range(first,last+1):
            if (WORK / "Android/StopBeforeNextStage").is_file():
                break
            one_player()
            final=OUTPUT/"Stages"/f"L{n}-player.json"
            if final.exists() and json.loads(final.read_bytes()).get("status") in ("Won","Lost"):
                continue
            p,_=game.profile()
            lossfile=OUTPUT/"Stages"/f"L{n}-loss.json"
            initial=(n==101 and not lossfile.exists() and not final.exists())
            if initial or p["completed"]!=n-1:
                stage(n)
                entry="QA frontier"
            else:
                entry="Current Home or retry"
            if n in INTRO:
                loss=self.play(n,"loss")
                assert loss["status"]=="Lost",f"L{n} deliberately low-priority inputs cleared"
            rec=self.play(n,"player")
            rec.update(entry=entry,apkSHA256=build["sha256"])
            game.write(final,rec)


if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("--first",type=int,default=101)
    parser.add_argument("--last",type=int,default=150)
    parser.add_argument("--restore",action="store_true")
    args=parser.parse_args()
    if args.restore:
        restore()
    else:
        Review().run(args.first,args.last)

