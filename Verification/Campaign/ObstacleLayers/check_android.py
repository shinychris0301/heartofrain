"""Exercise one covered mud cell per applicable level on the signed QA emulator."""
import json
import sys
import time
from pathlib import Path

from PIL import Image, ImageStat

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "Chapter3/PlayerReview"))
import play_android as device

game = device.game
work = device.WORK
queue = work / "LayerOrder/Device"
out = HERE / "Android"
VERSION = 380


def staged_entry(level):
    device.one_player()
    original = json.loads((work / "Backup/profile.json").read_bytes())
    profile = json.loads(original["payload"])
    profile["completed"] = level - 1
    profile["currentLevel"] = level
    profile["attempts"] = [a for a in profile["attempts"] if a["level"] < level]
    profile["rewards"] = [r for r in profile["rewards"] if not r["key"].startswith("chapter-completion/") or
                          int(r["key"].split("/")[-1]) <= (level - 1) // 50]
    profile["tools"][0] = 30
    original["payload"] = json.dumps(profile, separators=(",", ":"), ensure_ascii=False)
    original["sha256"] = device.digest(original["payload"].encode())
    data = json.dumps(original, separators=(",", ":"), ensure_ascii=False).encode()
    game.adb("shell", "am", "force-stop", game.PACKAGE)
    for name in device.PROFILE_NAMES:
        device.save_slot(name, data)
    game.adb("shell", "am", "start", "-n", device.component)


def capture(level, label, frame):
    dest = out / "Images" / f"L{level:03}-{label}.webp"
    dest.parent.mkdir(parents=True, exist_ok=True)
    frame.save(dest, "WEBP", quality=86, method=2)
    return dest.relative_to(out).as_posix()


def plan_path(level, seed, family):
    return queue / (f"L{level}-{family}-{seed}" if family else f"L{level}-{seed}")


def prepare(level, review, family):
    staged_entry(level)
    review.open_preview(level)
    game.tap(450, 1264)
    until = time.monotonic() + 100
    retry_entry = time.monotonic() + 9
    plan = None
    while time.monotonic() < until:
        p, _ = game.profile()
        active = next((a for a in reversed(p["attempts"]) if a["level"] == level and a["state"] == "Started"), None)
        im = game.screen()
        if active:
            base = plan_path(level, active['seed'], family)
            if not base.with_suffix(".request").exists():
                game.write(base.with_suffix(".request"), dict(level=level, seed=active["seed"], family=family))
            if base.with_suffix(".plan").exists():
                plan = json.loads(base.with_suffix(".plan").read_bytes())
                if plan["error"]:
                    raise RuntimeError(plan["error"])
                if review.board_seen(im, plan, plan["opening"]["colors"], plan["budget"]):
                    break
        elif time.monotonic() > retry_entry and (review.v.is_home(im) or review.v.is_preview(im)):
            review.open_preview(level)
            game.tap(450, 1264)
            retry_entry = time.monotonic() + 9
        time.sleep(.2)
    else:
        capture(level, "OpeningTimeout", im)
        raise RuntimeError(f"Could not confirm the level {level} opening")
    previous = plan["opening"]
    start_wallet = game.wallet(p)
    rec = dict(level=level, seed=active["seed"], attempt=active["id"], versionCode=VERSION,
               column=plan["x"] + 1, row=plan["rows"] - plan["y"], kind=previous["occupant"],
               opening=capture(level, "Opening", im), openingGoals=previous["goals"], wallet=start_wallet, hits=[])
    return rec, plan, p


def hud_brightness(frame):
    return ImageStat.Stat(frame.crop((210, 130, 635, 225)).convert("L")).mean[0]


def arm_hammer(normal_hud):
    # Long cascades can display an updated inventory before accepting another tool.
    # Only send the target touch after seeing the actual targeting overlay.
    deadline = time.monotonic() + 16
    next_tap = 0
    while time.monotonic() < deadline:
        if hud_brightness(game.screen()) < normal_hud * .45:
            return
        now = time.monotonic()
        if now >= next_tap:
            game.tap(111, 1476)
            next_tap = now + 1.7
        time.sleep(.2)
    raise RuntimeError("The Hammer targeting overlay did not open")


def check(level, review, family=None):
    receipt = out / "Stages" / f"L{level:03}.json"
    rec = json.loads(receipt.read_bytes()) if receipt.is_file() else {}
    if rec.get("complete") and rec.get("versionCode") == VERSION:
        return
    p, _ = game.profile()
    active = next((a for a in p['attempts'] if a['id'] == rec.get('attempt') and a['state'] == 'Started'), None)
    spent = sum(h.get('hammerSpent', True) for h in rec.get('hits', []))
    if active and rec.get('versionCode') == VERSION and p['tools'][0] == rec['wallet']['tools'][0] - spent:
        plan = json.loads(plan_path(level, active['seed'], family).with_suffix('.plan').read_bytes())
    else:
        rec, plan, p = prepare(level, review, family)
    if family:
        assert rec['kind'] == family, (level, family, rec['kind'])
    print(f"L{level} {rec['kind']} at {rec['column']},{rec['row']}, {len(plan['hits'])} Hammers, {len(rec['hits'])} completed", flush=True)
    with Image.open(out / rec['opening']) as opening:
        normal_hud = hud_brightness(opening)
    start_wallet = rec['wallet']
    offset = len(rec['hits'])
    previous = plan['hits'][offset - 1] if offset else plan['opening']
    cell = device.point(plan["columns"], plan["rows"], plan["x"], plan["y"])
    accepts_tool = not plan.get('ignoresHammer', False)
    for i, state in enumerate(plan["hits"][offset:], offset):
        stock = p["tools"][0]
        arm_hammer(normal_hud)
        game.tap(*cell)
        end = time.monotonic() + 24
        time.sleep(2.0)
        if not accepts_tool and hud_brightness(game.screen()) < normal_hud * .45:
            game.tap(111, 1476)
            time.sleep(.5)
        while time.monotonic() < end:
            p, _ = game.profile()
            im = game.screen()
            if p["tools"][0] == stock - int(accepts_tool) and review.board_seen(im, plan, state["colors"], plan["budget"]):
                break
            time.sleep(.2)
        else:
            capture(level, f"Hammer{i+1}-Unexpected", im)
            raise RuntimeError(f"L{level} Hammer {i+1} failed to synchronize, stock {p['tools'][0]}, moves {review.v.moves(im)}")
        time.sleep(.45)
        im = game.screen()
        active_state = next(a["state"] for a in p["attempts"] if a["id"] == rec["attempt"])
        assert active_state == "Started", (level, i + 1, active_state)
        touched = dict(hit=i+1, hammerSpent=accepts_tool, attemptState=active_state, coverBefore=previous["occupant"], coverAfter=state["occupant"],
                       soilBefore=previous["mud"], soilAfter=state["mud"],
                       primaryContactClearedSoil=state["toolClearedThisMud"], moves=review.v.moves(im),
                       goalsAfter=state["goals"], hammerStock=p["tools"][0])
        if i == 0 or previous["exposed"] != state["exposed"] or i + 1 == len(plan["hits"]):
            touched["screen"] = capture(level, f"Hammer{i+1}", im)
        rec["hits"].append(touched)
        previous = state
        game.write(receipt, rec)
    spent = sum(h.get('hammerSpent', True) for h in rec['hits'])
    assert start_wallet["tools"][0] - p["tools"][0] == spent and start_wallet["tools"][1:] == p["tools"][1:]
    assert start_wallet["starting"] == p["starting"] and all(h["moves"] == plan["budget"] for h in rec["hits"])
    rec["complete"] = True
    game.write(receipt, rec)


if __name__ == "__main__":
    assert device.install_check()["versionCode"] == VERSION
    review = device.Review()
    previous_home = review.v.is_home
    homes = [Image.open(f).convert("RGB") for f in (
        HERE.parent/"Integrated001_100/Images/L001-UpgradedHome.webp",
        HERE.parent/"Release372/Images/L051-Home.webp",
        HERE.parent/"Chapter3/PlayerReview/Android/HomeReference.webp") if f.is_file()]
    review.v.is_home = lambda im: previous_home(im) or any(review.v.distance(im, template,
        [(50,50,165,111),(721,1232,766,1286),(76,1437,118,1490)]) < 31 for template in homes)
    rows = [r for r in json.loads((HERE/"AllLevels.json").read_bytes())["levels"] if r["coveredMudCells"]]
    if sys.argv[1:] == ["--covers"]:
        stages = [json.loads(f.read_bytes()) for f in (out / 'Stages').glob('*.json')]
        assert len(stages) == len(rows) and all(s.get('complete') and s['versionCode'] == VERSION for s in stages)
        present = {s['kind'] for s in stages}
        all_families = {family for row in rows for family in row['covers']}
        for family in sorted(all_families - present):
            number = next(row['level'] for row in reversed(rows) if family in row['covers'])
            out = HERE / 'Android' / 'Covers' / family
            check(number, review, family)
    else:
        assert not sys.argv[1:]
        levels = [r['level'] for r in rows]
        for number in [34, 143] + [n for n in levels if n not in (34, 143)]:
            check(number, review)

