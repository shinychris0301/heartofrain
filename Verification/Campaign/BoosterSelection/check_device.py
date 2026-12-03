"""Exercise booster selection through touch on the isolated Android review device."""
import argparse
import hashlib
import json
from pathlib import Path
from statistics import median
import sys
import time

from PIL import Image, ImageStat

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WORK = Path("E:/HOTR_BuildTemp/BoosterSelection365")
OLD = HERE.parent / "BoosterSpotlights"
OUTPUT = HERE
DEVICE_MODEL = b"BoosterFocus"
sys.path.insert(0, str(HERE.parent / "Integrated001_100"))
import play_device as game

visuals = game.Visuals(game.WORK)
TOOLS = {12: 0, 17: 2, 22: 1, 29: 3}
NAMES = ["Hammer", "Axe", "Ram", "Atlas"]
HEADER = (713, 90, 780, 150)


def save(frame, label, folder=None):
    frame.save((folder or OUTPUT) / (label + ".webp"), "WEBP", lossless=True, method=2)


def tap(x, y, delay=.65):
    game.tap(x, y)
    time.sleep(delay)


def panel(kind):
    tap(111 + 175 * kind, 1476)


def wait(predicate, label, seconds=80):
    end = time.monotonic() + seconds
    while time.monotonic() < end:
        frame = game.screen()
        if predicate(frame):
            return frame
        time.sleep(.3)
    save(frame, "Unexpected-" + label, WORK)
    raise RuntimeError(label)


def mean(frame, box):
    return ImageStat.Stat(frame.crop(box).convert("L")).mean[0]


def ratio(frame, base, box):
    return mean(frame, box) / max(1, mean(base, box))


def patch(x, y, radius=12):
    return (x-radius, y-radius, x+radius, y+radius)


def fixture(level):
    if level == 12:
        return Path("E:/HOTR_BuildTemp/Level012TutorialUser/Profile/profile.json")
    return Path("E:/HOTR_BuildTemp/BoosterSpotlights364/Profiles") / str(level) / "profile.json"


def enter(level):
    assert game.adb("shell", "getprop", "ro.product.model").strip() == DEVICE_MODEL
    source = fixture(level)
    envelope = json.loads(source.read_bytes())
    assert envelope["sha256"] == hashlib.sha256(envelope["payload"].encode()).hexdigest()
    expected = json.loads(envelope["payload"])
    assert expected["currentLevel"] == level and expected["completed"] == len(expected["attempts"]) == level-1
    game.adb("shell", "am", "force-stop", game.PACKAGE)
    stage = "/data/local/tmp/BoosterSelectionQA.json"
    game.adb("push", source, stage)
    for name in ("profile.json", "profile.backup.json"):
        destination = game.PROFILE.rsplit("/", 1)[0] + "/" + name
        game.adb("shell", "cat " + stage + " > " + destination)
    assert game.profile()[0] == expected
    game.adb("shell","am","start","-n",game.PACKAGE+"/com.unity3d.player.UnityPlayerActivity")
    wait(visuals.is_home, "Home")
    tap(450, 1248)
    wait(visuals.is_preview, "Preview")
    tap(450, 1264)
    data = json.loads((ROOT/f"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C01_L{level:03}.json").read_bytes())
    wait(lambda im: visuals.moves(im) == data["movesProposal"], "Discovery")
    time.sleep(1)
    return data


def inspect_exterior(frame, base, kind):
    areas = {"header": HEADER, "garden": (18, 20, 110, 43), "settings": patch(818, 1476)}
    for i, name in enumerate(NAMES):
        areas[name] = patch(111+175*i, 1476)
    measures = {key: round(ratio(frame, base, box), 3) for key, box in areas.items()}
    for key, value in measures.items():
        if key == NAMES[kind]:
            assert value > .82, (key, value)
        else:
            assert .15 < value < .39, (key, value)
    return measures


def stocked(base, data):
    before, _ = game.profile()
    assert before["tools"] == [3, 3, 3, 3]
    active = {(c["x"],c["y"]) for c in data["activeCells"]}
    cells = {(x,y): patch(*game.point(data["columns"],data["rows"],x,y))
             for y in range(data["rows"]) for x in range(data["columns"])}
    results = {}
    for kind in (0, 1, 2):
        panel(kind)
        frame = game.screen()
        save(frame, "Selected-" + NAMES[kind])
        measures = inspect_exterior(frame, base, kind)
        lit = [ratio(frame, base, box) for pos,box in cells.items() if pos in active]
        gaps = [ratio(frame, base, box) for pos,box in cells.items() if pos not in active]
        assert .95 <= median(lit) <= 1.05 and max(gaps) < .38 and min(gaps) > .15
        assert visuals.moves(frame) == 30 and game.wallet(game.profile()[0]) == game.wallet(before)
        results[NAMES[kind]] = dict(regions=measures, playableTiles=len(lit),
                                     medianTileBrightness=round(median(lit),3), gardenGaps=len(gaps),
                                     brightestGap=round(max(gaps),3))
    panel(2)
    normal = wait(lambda im: ratio(im,base,HEADER) > .9, "Cancelled")
    assert all(.87 < ratio(normal,base,patch(111+175*i,1476)) < 1.13 for i in range(4))
    panel(0)
    tap(815,1476)
    gear = Image.open("E:/HOTR_BuildTemp/HammerTarget363/ControlSettings.webp")
    wait(lambda im: visuals.distance(im,gear,[(735,993,850,1102),(740,1130,851,1230)]) < 25, "Settings")
    tap(815,1476)
    wait(lambda im: ratio(im,base,HEADER) > .9 and visuals.moves(im)==30, "Resume")
    assert game.wallet(game.profile()[0]) == game.wallet(before)

    for kind, xy in enumerate(((3,9),(1,7),(3,8),None)):
        if kind == 3:
            tap(636,1476,.15)
            shuffle = wait(lambda im: ratio(im,base,HEADER)<.36, "AtlasPlayback",10)
            save(shuffle,"AtlasPlayback")
        else:
            panel(kind)
            assert ratio(game.screen(),base,HEADER)<.36
            tap(*game.point(data["columns"],data["rows"],*xy))
        expected = [2 if i<=kind else 3 for i in range(4)]
        limit = time.monotonic()+15
        while game.profile()[0]["tools"] != expected:
            if time.monotonic()>limit: raise RuntimeError("Missing tool debit for "+NAMES[kind])
            time.sleep(.3)
        wait(lambda im: ratio(im,base,HEADER)>.9 and visuals.moves(im)==30,"Used"+NAMES[kind])
        time.sleep(3.1)
    after,_ = game.profile()
    assert len(after["attempts"][-1]["toolCommands"]) == 4
    assert after["tools"] == [2]*4 and after["lives"] == before["lives"]
    return dict(selections=results, switchCancelResumePreservedInventory=True, moves=30,
                before=before["tools"], after=after["tools"], toolReceipts=4)


def free_lesson(level, manual=False):
    data = enter(level)
    kind = TOOLS[level]
    base_file = (HERE.parent/"HammerTarget012/AndroidAim.webp") if level==12 else (OLD/f"L{level:03}-First-Aim.webp")
    base = Image.open(base_file).convert("RGB")
    before,_ = game.profile()
    panel(kind)
    explanation = game.screen()
    save(explanation, "ManualAxe" if manual else f"L{level:03}-Selected", WORK if manual else OUTPUT)
    first = inspect_exterior(explanation,base,kind)
    if manual:
        return first
    if kind != 3:
        panel(kind)
    aim = game.screen()
    save(aim,f"L{level:03}-Aim")
    focused = inspect_exterior(aim,base,kind)
    tile_boxes=[patch(*game.point(data["columns"],data["rows"],c["x"],c["y"])) for c in data["activeCells"]]
    relative=median(ratio(aim,base,b) for b in tile_boxes)
    assert .96 < relative < 1.04, "The approved tile spotlight changed"
    wrong={12:(3,9),17:(3,6),22:(4,0),29:(1,4)}[level]
    tap(*game.point(data["columns"],data["rows"],*wrong))
    assert ratio(game.screen(),base,HEADER)<.36 and game.wallet(game.profile()[0])==game.wallet(before)
    cell={12:(4,9),17:(0,7),22:(4,10),29:None}[level]
    if cell:
        tap(*game.point(data["columns"],data["rows"],*cell))
    else:
        tap(450,800)
    wait(lambda im: ratio(im,base,HEADER)>.9 and visuals.moves(im)==data["movesProposal"], "Free"+NAMES[kind])
    time.sleep(3.3)
    after,_=game.profile()
    assert game.wallet(after)==game.wallet(before) and not after["attempts"][-1].get("toolCommands")
    normal=game.screen()
    row=dict(selected=first, aiming=focused, medianTileRatioVs364=round(relative,3),
             wrongTap=wrong, accepted=cell or "Shuffle", moves=visuals.moves(normal), owned=after["tools"][kind])
    if level==12:
        save(normal,"Stocked-Idle")
        row["ordinary"]=stocked(normal,data)
    if level==29:
        row["emptyStockOffer"]=check_empty_stock(normal)
    return row


def check_empty_stock(normal):
    before,_=game.profile()
    assert before["tools"][3]==0 and before["currentLevel"]==29
    panel(3)
    offer=wait(lambda im: visuals.distance(im,normal,[(210,555,690,930)])>28
               and .35<ratio(im,normal,HEADER)<.70, "EmptyStockOffer",20)
    assert game.wallet(game.profile()[0])==game.wallet(before)
    tap(700,538)
    wait(lambda im: ratio(im,normal,HEADER)>.92 and visuals.moves(im)==35,"OfferClosed",20)
    assert game.wallet(game.profile()[0])==game.wallet(before)
    return dict(dismissed=True, headerBrightnessOnOffer=round(ratio(offer,normal,HEADER),3))


if __name__ == "__main__":
    args=argparse.ArgumentParser()
    args.add_argument("--ready", action="store_true")
    args.add_argument("--level", type=int, choices=TOOLS)
    flags=args.parse_args()
    WORK.mkdir(exist_ok=True, parents=True)
    game.ADB[2]="127.0.0.1:5575"
    game.IDENTITIES[game.ADB[2]]=b"BoosterFocus"
    game.identity()
    build=json.loads((HERE/"Build.json").read_bytes())
    remote=game.adb("shell","pm","path",game.PACKAGE).decode().strip().removeprefix("package:")
    assert game.adb("shell","sha256sum",remote).decode().split()[0]==build["sha256"]
    if flags.ready:
        print("Free Axe selected",free_lesson(22,manual=True),flush=True)
    else:
        path=HERE/"Android.json"
        report=json.loads(path.read_bytes()) if flags.level and path.is_file() else dict(sha256=build["sha256"],versionCode=build["versionCode"],levels={})
        assert report["sha256"]==build["sha256"]
        for level in ([flags.level] if flags.level else TOOLS):
            report["levels"][str(level)]=free_lesson(level)
            report["status"]="PASS" if len(report["levels"])==4 else "IN_PROGRESS"
            game.write(path,report)
            print("Verified level",level,flush=True)
