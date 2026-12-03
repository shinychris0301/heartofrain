"""Confirm personally chosen desktop gestures on the installed, isolated Android QA player."""

import argparse
import hashlib
import json
import shlex
import subprocess
import time
import uuid
from pathlib import Path

from play_session import ADB, PACKAGE, save


ROOT = Path("E:/HOTR_BuildTemp/PlayerBoardReview051_100")


def read(path):
    return json.loads(path.read_bytes())


def sha(file):
    return hashlib.sha256(file.read_bytes()).hexdigest()


def remaining(state):
    return {g["family"]: g["count"] for g in state["goals"] if g["count"]}


def validate_journal(journal, n):
    path = journal / f"L{n:03d}-input.json"
    end = read(journal / f"L{n:03d}-board.json")
    rows = read(path)["inputs"]
    turn = 0
    for index,row in enumerate(rows):
        m = row["input"]
        if (m["level"], m["turn"]) != (n, turn):
            raise ValueError(f"L{n}: stale or missing journal gesture at {turn}")
        free_opening = index==0 and n in (12,17,22,29)
        turn += int(row["accepted"] and not free_opening)
        if row["turn"] != turn:
            raise ValueError(f"L{n}: inconsistent manual receipt at {turn}")
    if not rows or turn != end["turn"] or end["status"] == "Playing" or rows[-1]["result"] != end["status"]:
        raise ValueError(f"L{n}: unfinished or mismatched personal board")
    return path, rows, end


class Android:
    def __init__(self, device, playback=1):
        self.device = device
        self.playback = playback
        self.run = uuid.uuid4().hex
        self.base = f"/sdcard/Android/data/{PACKAGE}/files/{self.run}"
        self.inspect_serial = 0

    def adb(self, *args, timeout=65):
        result = subprocess.run([ADB, "-s", self.device, *map(str, args)], capture_output=True, timeout=timeout)
        if result.returncode:
            raise ConnectionError((result.stdout+result.stderr).decode(errors="replace").strip()[-800:])
        return result.stdout

    def shell(self, script, timeout=65):
        return self.adb("shell", script, timeout=timeout)

    def start(self):
        for attempt in range(3):
            try:
                self.adb("wait-for-device",timeout=30)
                reply = self.adb("shell", "am", "start", "-W", "-S", "-n",
                                 PACKAGE+"/com.unity3d.player.UnityPlayerActivity", "--es", "reviewRun", self.run,
                                 "--ei", "reviewPlayback", self.playback)
                if b"Status: ok" not in reply:
                    raise ConnectionError(f"Could not start isolated player: {reply!r}")
                self.shell(f"for i in $(seq 1 500); do test -d {self.base} && exit 0; sleep 0.1; done; exit 1")
                return
            except (ConnectionError,subprocess.TimeoutExpired):
                if attempt==2:
                    raise

    def write_cmd(self, name, value):
        payload = shlex.quote(json.dumps(value, separators=(",", ":")))
        return f"printf %s {payload} > {name}.part && chmod 644 {name}.part && mv {name}.part {name}"

    @staticmethod
    def await_file(name, seconds):
        # Poll on the emulator. One ADB exchange handles the physical input and its settled receipt.
        return (f"for i in $(seq 1 {seconds*10}); do if test -s {name}; then cat {name}; exit 0; fi; "
                f"sleep 0.10; done; echo 'receipt timeout {name}' >&2; exit 22")

    def select(self, n, serial, seed=0, retry=None):
        if retry is None:
            retry=n not in (1,4,5,10)
        choose = self.write_cmd("choice.json", {"serial": serial, "level": n, "seed": seed, "retry": retry})
        script = f"cd {self.base} && {choose} || exit 21; "+self.await_file(f"S{serial}_T0.json", 80)
        state = json.loads(self.shell(script, timeout=88))
        if (state["serial"], state["level"], state["turn"], state["status"]) != (serial, n, 0, "Playing"):
            raise RuntimeError(f"L{n}: invalid opening receipt")
        return state

    def screenshot(self, destination):
        for attempt in range(3):
            try:
                data = self.adb("exec-out", "screencap", "-p")
                if not data.startswith(b"\x89PNG\r\n\x1a\n") or len(data) < 32000:
                    raise ConnectionError("Incomplete Android capture")
                destination.write_bytes(data)
                return hashlib.sha256(data).hexdigest()
            except (ConnectionError, subprocess.TimeoutExpired):
                if attempt == 2:
                    raise
                time.sleep(.4)

    def inspect_cmd(self, serial):
        self.inspect_serial += 1
        return (self.write_cmd("inspect.json", {"id": self.inspect_serial})+" || exit 23; "+
                self.await_file(f"I{serial}_{self.inspect_serial}.json", 60))

    def inspect(self, serial):
        return json.loads(self.shell(f"cd {self.base} || exit 21; "+self.inspect_cmd(serial)))

    def gesture(self, state, row, index):
        m = row["input"]
        xy = []
        for x, y in [(m["x"], m["y"]), (m["x2"], m["y2"])]:
            if not 1 <= x <= state["columns"] or not 1 <= y <= state["rows"]:
                raise ValueError(f"Out-of-board gesture {m}")
            xy.extend((round(state["x0"]+(x-1)*state["dx"]), round(state["y0"]+(y-1)*state["dy"])))
        tap = xy[:2] == xy[2:]
        args = ["tap", *xy[:2]] if tap else ["swipe", *xy, 140]
        cmd = "input "+" ".join(map(str, args))
        serial, target = state["serial"], row["turn"]
        if index==0 and state["level"] in (12,17,22,29):
            kind={12:0,17:2,22:1,29:3}[state["level"]]
            if state["freeTool"]!=kind or not tap or target!=0:
                raise ValueError("Unexpected free-tool gesture")
            footer=f"input tap {round(state['freeX'])} {round(state['freeY'])}"
            self.shell(footer+" && sleep 0.35")
            if kind==3:
                guided=self.inspect(serial)
                cmd=f"input tap {round(guided['confirmX'])} {round(guided['confirmY'])}"
                commands=[footer,cmd]
            else:
                commands=[footer,footer,cmd]
                self.shell(footer+" && sleep 0.35")
            self.shell(cmd+" && sleep 0.55")
            settled=self.inspect(serial)
            if (settled["freeTool"]!=-1 or settled["turn"]!=0 or settled["moves"]!=state["moves"]
                    or any(settled[k]!=state[k] for k in ("hammer","axe","ram","atlas"))):
                raise RuntimeError(f"L{state['level']}: free tool did not settle with stock and moves intact")
            return settled,commands,0
        for try_no in range(2):
            claim = f"claim-{serial}-{index}-{try_no}"
            # Reconnection can lose a host reply after input was delivered. A claimed gesture is
            # reissued only after the live player confirms a settled, unchanged turn.
            guard = f"if mkdir {claim} 2>/dev/null; then {cmd} || exit 24; fi; "
            if row["accepted"]:
                wait = self.await_file(f"S{serial}_T{target}.json", 80)
            else:
                wait = "sleep 0.35; "+self.inspect_cmd(serial)
            try:
                data = json.loads(self.shell(f"cd {self.base} || exit 21; "+guard+wait, timeout=88))
            except (ConnectionError, subprocess.TimeoutExpired, json.JSONDecodeError):
                # Reconnect read-only before considering any new input.
                self.adb("wait-for-device", timeout=30)
                data = self.inspect(serial)
            if data["serial"] != serial or data["level"] != state["level"]:
                raise RuntimeError("Android changed level during input recovery")
            if row["accepted"] and data["turn"] == state["turn"] and try_no == 0:
                continue
            if (data["turn"], data["moves"], data["status"]) != (
                    target, state["moves"]-int(row["accepted"]), row["result"]):
                raise RuntimeError(f"L{state['level']} input {index+1}: expected T{target} {row['result']}, "
                                   f"observed T{data['turn']} {data['moves']} moves {data['status']}")
            return data, args, try_no
        raise RuntimeError("Unconfirmed touch")


def verify_playback(build_root, apk, requested):
    for receipt in build_root.glob("PlayerReview*/Evidence/Apk.json"):
        identity = read(receipt)
        if identity["sha256"] != apk or identity["package"] != PACKAGE:
            continue
        manifest = receipt.parent/"CompiledInputs.json"
        staged = receipt.parents[1]/"ProbeSource"/"CampaignAssetProbe.cs"
        key = "Verification/Campaign/Chapter2Draft/PlayerReview051_100/Android/PlayerBoardProbe.cs"
        if sha(manifest) != identity["compiledInputsSHA256"] or sha(staged) != read(manifest)[key]:
            raise ValueError("Installed APK's probe source differs from the build receipt")
        source = staged.read_text(encoding="utf-8-sig")
        adjustable = '"getIntExtra", "reviewPlayback", 1' in source and 'game.playbackSpeed = playback;' in source
        if requested == 4 and not adjustable:
            raise ValueError("Installed APK only supports the normal animation rate")
        return {"rate": requested, "confirmedBy": "Installed APK, compiled probe digest and launch extra",
                "apkBuild": receipt.parents[1].name, "probeSHA256": sha(staged), "unity": identity["unity"]}
    raise ValueError("Installed QA APK is absent from the supplied build receipts")


def play(args):
    root, output = args.journal.resolve(), args.output.resolve()
    if output.drive.lower() != "e:":
        raise ValueError("Choose an E: output directory")
    output.mkdir(parents=True, exist_ok=True)
    progress = output/"Progress.json"
    meta = read(progress) if progress.exists() else {"package": PACKAGE, "device": args.device, "complete": {}}
    if meta["device"] != args.device or meta["package"] != PACKAGE:
        raise ValueError("Different device or package in saved progress")
    originals = {n:validate_journal(root, n) for n in range(args.first, args.last+1)}
    for n,(file,_,end) in originals.items():
        prev = meta["complete"].get(str(n))
        if prev and (prev["journalSHA256"] != sha(file) or prev["boardSHA256"] != sha(root/f"L{n:03d}-board.json")):
            raise ValueError(f"L{n}: saved journal or board changed")
    pending = [n for n in originals if str(n) not in meta["complete"]]
    if not pending:
        return
    device = Android(args.device, args.playback)
    device.start()
    apk_path = device.shell(f"pm path {PACKAGE}").decode().strip().splitlines()[0].removeprefix("package:")
    apk = device.shell("sha256sum "+shlex.quote(apk_path)).decode().split()[0]
    playback = verify_playback(args.build_root, apk, args.playback)
    directory = output/device.run
    directory.mkdir()
    serial = 0
    batch_started = time.monotonic()
    for n in pending:
        file, rows, end = originals[n]
        for recovery in range(2):
            serial += 1
            stage = directory/f"L{n:03d}-{serial:03d}"
            stage.mkdir()
            attempt_started = time.monotonic()
            record = {"level": n, "run": device.run, "serial": serial, "apkSHA256": apk, "playback": playback, "journalSHA256": sha(file),
                      "boardSHA256": sha(root/f"L{n:03d}-board.json"), "inputs": [], "outcome": "running"}
            try:
                state = device.select(n, serial)
                record["opening"] = state
                record["openingSHA256"] = device.screenshot(stage/"Opening.png")
                if state["moves"] != end["moves"]+end["turn"]:
                    raise RuntimeError(f"L{n}: different opening budget")
                for i, row in enumerate(rows):
                    state, os_input, retries = device.gesture(state, row, i)
                    record["inputs"].append({"cells": [row["input"][k] for k in ("x","y","x2","y2")],
                                             "osInput": os_input, "accepted": row["accepted"], "resends": retries,
                                             "turn": state["turn"], "moves": state["moves"], "status": state["status"],
                                             "remainingGoals": remaining(state)})
                    record["elapsedSeconds"] = round(time.monotonic()-attempt_started, 2)
                    save(stage/"Receipts.json", record)
                    meta["active"] = {"level": n, "received": i+1, "expectedInputs": len(rows), "turn": state["turn"],
                                      "path": (stage/"Receipts.json").relative_to(output).as_posix()}
                    save(progress, meta)
                goals = {k:int(v) for k,v in (s.split("=") for s in end["goals"])}
                if (state["status"], state["moves"], state["turn"], remaining(state)) != (
                        end["status"], end["moves"], end["turn"], goals):
                    raise RuntimeError(f"L{n}: settled Android result differs from the personally played board")
                record["terminal"] = state
                record["terminalSHA256"] = device.screenshot(stage/"Terminal.png")
                record["outcome"] = "matched"
                save(stage/"Receipts.json", record)
                meta["complete"][str(n)] = {k:record[k] for k in ("journalSHA256","boardSHA256","openingSHA256","terminalSHA256","elapsedSeconds","apkSHA256")}
                meta["complete"][str(n)].update(playback=playback, status=state["status"], turns=state["turn"], moves=state["moves"],
                                               inputs=len(rows), path=meta["active"]["path"])
                meta.pop("active", None)
                meta["lastBatchElapsedSeconds"] = round(time.monotonic()-batch_started, 2)
                save(progress, meta)
                print(f"L{n}: {state['status']}, {state['turn']} moves used, {len(rows)} board actions, "
                      f"{record['elapsedSeconds']:.1f}s", flush=True)
                break
            except Exception as error:
                record["outcome"] = "interrupted"
                record["error"] = str(error)
                save(stage/"Receipts.json", record)
                if recovery or not isinstance(error, (ConnectionError, subprocess.TimeoutExpired)):
                    raise
                device.adb("wait-for-device", timeout=30)
                # Resume from a fresh board serial, keeping the partial attempt's evidence.


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--journal", type=Path, default=ROOT/"ManualBoards")
    parser.add_argument("--output", type=Path, default=ROOT/"AndroidPersonalConfirmation")
    parser.add_argument("--device", default="emulator-5554")
    parser.add_argument("--playback", type=int, choices=(1,4), default=1)
    parser.add_argument("--build-root", type=Path, default=Path("E:/HOTR_BuildTemp/ChapterTwo20261123"))
    parser.add_argument("--first", type=int, default=51)
    parser.add_argument("--last", type=int, default=100)
    cli = parser.parse_args()
    if not 1 <= cli.first <= cli.last <= 100:
        parser.error("Use levels 1 through 100 in ascending order")
    play(cli)
