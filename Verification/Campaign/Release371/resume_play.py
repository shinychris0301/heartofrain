"""Background a partially played level and finish it from the Android launcher."""
import json
import time

from PIL import Image, ImageStat

import tools_playtest as target

game = target.game
release = target.release
root = release.HERE / "Resume"
level = 82


def play():
    target.installed()
    game.IMAGES, game.STAGES = root / "Images", root / "Stages"
    path = game.STAGES / "L082.json"
    rec = json.loads(path.read_bytes()) if path.is_file() else {"level":level,"inputs":[]}
    if rec.get("status") == "Won":
        return
    controls = release.ReleasePlay()
    active, before = controls.enter(level,rec)
    rec.setdefault("before",game.wallet(before))
    rec.update(seed=active["seed"],definitionSHA256=active["config"],retry=False)
    route = controls.route(level,active,False,rec)
    if not rec["inputs"]:
        opening = controls.wait(level,"Launch",lambda im:controls.board_seen(im,route,route["openingColors"],route["budget"]),65)
        rec.update(opening=game.capture(opening,level,"Opening"),goals=route["openingGoals"],
            columns=route["columns"],rows=route["rows"],movesAvailable=route["budget"])
        controls.perform(level,route,0,rec)
        game.write(path,rec)
    if not rec.get("resumed"):
        move = route["moves"][0]
        visible = lambda im:controls.board_seen(im,route,move["colors"],move["moves"])
        game.capture(controls.wait(level,"SettledMove",visible,20),level,"BeforeBackground")
        prior, _ = game.profile()
        assert prior["attempts"][-1]["state"] == "Started"
        game.adb("shell","input","keyevent","KEYCODE_HOME")
        time.sleep(1.7)
        assert not game.in_game()
        game.adb("shell","am","start","-n",game.PACKAGE+"/com.unity3d.player.UnityPlayerActivity")
        resumed = controls.wait(level,"ResumedBoard",visible,65)
        after, _ = game.profile()
        assert prior["attempts"] == after["attempts"] and game.wallet(prior) == game.wallet(after)
        rec["resumed"] = dict(movesRemaining=move["moves"],sameAttempt=True,
            screenshot=game.capture(resumed,level,"AfterForeground"))
        game.write(path,rec)
    if "pauseMenu" not in rec["resumed"]:
        move = route["moves"][0]
        def brightness(frame):
            return ImageStat.Stat(frame.crop((70,390,790,1240)).convert("L")).mean[0]
        with Image.open(game.IMAGES/"L082-BeforeBackground.webp") as board:
            normal = brightness(board)
        paused = controls.wait(level,"PauseMenu",lambda im:brightness(im)<normal*.7 and controls.v.moves(im)==move["moves"],15)
        rec["resumed"]["pauseMenu"] = game.capture(paused,level,"PauseMenu")
        # A normal board swipe is ignored while the Settings drawer covers the board.
        controls.do(level,route,route["moves"][1])
        time.sleep(.65)
        intact = game.screen()
        assert controls.v.moves(intact)==move["moves"] and brightness(intact)<normal*.7
        game.tap(800,1475)
        active_frame = controls.wait(level,"Unpaused",
            lambda im:brightness(im)>normal*.9 and controls.board_seen(im,route,move["colors"],move["moves"]),20)
        rec["resumed"]["playableBoard"] = game.capture(active_frame,level,"Unpaused")
        game.write(path,rec)
    for step in range(len(rec["inputs"]),len(route["moves"])):
        controls.perform(level,route,step,rec)
        game.write(path,rec)
    controls.finish(level,rec)
    game.write(path,rec)


if __name__ == "__main__":
    play()
