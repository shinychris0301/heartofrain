"""Record explicit, 1-based top-left board gestures in the Android review player."""

import argparse
import csv
import json
import re
import subprocess
import time
import uuid
from pathlib import Path


PACKAGE = "com.hotr.playerboardreview"
ADB = "E:/AndroidDev/Sdk/platform-tools/adb.exe"
DEFAULT_SESSION = Path("E:/HOTR_BuildTemp/PlayerBoardReview051_100/ManualAndroid")


def save(path, value):
    temporary = path.with_suffix(".tmp")
    temporary.write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")
    for retry in range(10):
        try:
            temporary.replace(path)
            return
        except PermissionError as error:
            # A Windows reader may briefly hold the old receipt without delete sharing.
            if getattr(error,"winerror",None) not in (5,32,33) or retry==9:
                raise
            time.sleep(.05*(retry+1))


class Session:
    def __init__(self, directory, device):
        self.directory = directory.resolve()
        if self.directory.drive.lower() != "e:":
            raise ValueError("Choose a session directory on E:.")
        self.directory.mkdir(parents=True, exist_ok=True)
        self.device = device
        self.record = self.directory / "session.json"
        if self.record.exists():
            self.data = json.loads(self.record.read_bytes())
            if self.data["device"] != device:
                raise ValueError("The session belongs to a different device.")
        else:
            self.data = {"device": device, "package": PACKAGE, "run": uuid.uuid4().hex, "serial": 0, "level": 0}
            reply = self.adb("shell", "am", "start", "-W", "-S", "-n", PACKAGE + "/com.unity3d.player.UnityPlayerActivity",
                             "--es", "reviewRun", self.data["run"])
            if b"Status: ok" not in reply:
                raise RuntimeError(reply.decode(errors="replace"))
            save(self.record, self.data)
        self.base = f"/sdcard/Android/data/{PACKAGE}/files/{self.data['run']}"

    def adb(self, *args, check=True):
        p = subprocess.run([ADB, "-s", self.device, *map(str, args)], capture_output=True, timeout=45)
        if check and p.returncode:
            raise RuntimeError((p.stdout + p.stderr).decode(errors="replace").strip())
        return p.stdout

    @property
    def stage(self):
        return self.directory / f"{self.data['serial']:03d}-L{self.data['level']:03d}"

    def event(self, **fields):
        with (self.stage / "trace.jsonl").open("a", encoding="utf-8") as f:
            f.write(json.dumps({"utc_unix_ns": time.time_ns(), **fields}) + "\n")

    def command(self, name, value):
        path = self.stage / name
        save(path, value)
        # Android assigns the package's storage permissions when Unity creates this directory.
        deadline = time.monotonic() + 90
        while self.adb("shell", "ls", "-d", self.base, check=False).decode().strip() != self.base:
            if time.monotonic() >= deadline:
                raise TimeoutError("The Unity player did not create its session directory.")
            time.sleep(.25)
        self.adb("push", path, f"{self.base}/{name}.part")
        self.adb("shell", "mv", f"{self.base}/{name}.part", f"{self.base}/{name}")

    def read(self, name):
        raw = self.adb("exec-out", "cat", f"{self.base}/{name}", check=False)
        return json.loads(raw) if raw.startswith(b"{") else None

    def shot(self, label):
        raw = self.adb("exec-out", "screencap", "-p")
        if not raw.startswith(b"\x89PNG\r\n\x1a\n"):
            raise RuntimeError("Device screenshot failed.")
        path = self.stage / f"{label}.png"
        path.write_bytes(raw)
        return path

    def wait(self, name, cards=False):
        deadline = time.monotonic() + 80
        while time.monotonic() < deadline:
            if cards:
                pattern = f"L{self.data['serial']}_*.txt"
                listing = self.adb("shell", f"ls {self.base}/{pattern} 2>/dev/null", check=False)
                for remote in listing.decode(errors="replace").splitlines():
                    card = remote.strip().rsplit("/", 1)[-1]
                    if re.fullmatch(r"L\d+_[\w.-]+\.txt", card) and not (self.stage / card).exists():
                        body = self.adb("exec-out", "cat", f"{self.base}/{card}")
                        self.shot(card[:-4])
                        (self.stage / card).write_bytes(body)
                        self.event(kind="tutorial", receipt=card)
            state = self.read(name)
            if state is not None:
                if (state["serial"], state["level"]) != (self.data["serial"], self.data["level"]):
                    raise RuntimeError("Unexpected board receipt.")
                save(self.stage / name, state)
                return state
            time.sleep(.14)
        raise TimeoutError(f"No settled device receipt {name}.")

    def select(self, level, seed=0, retry=False):
        if not 1 <= level <= 100:
            raise ValueError("Select a level from 1 through 100.")
        self.data.update(level=level, serial=self.data["serial"] + 1)
        self.stage.mkdir(parents=True, exist_ok=False)
        save(self.record, self.data)
        choice = dict(serial=self.data["serial"], level=level, seed=seed, retry=retry)
        self.command("choice.json", choice)
        self.event(kind="select", **choice)
        state = self.wait(f"S{self.data['serial']}_T0.json", cards=True)
        self.shot("T000-opening")
        return state

    def inspect(self):
        ident = self.data.get("inspection", 0) + 1
        self.data["inspection"] = ident
        save(self.record, self.data)
        self.command("inspect.json", {"id": ident})
        return self.wait(f"I{self.data['serial']}_{ident}.json")

    def move(self, cells, reason=""):
        before = self.inspect()
        if before["status"] != "Playing":
            raise ValueError(f"Level {before['level']} has finished.")
        if len(cells) == 4 and cells[:2] == cells[2:]:
            cells = cells[:2]
        if len(cells) not in (2, 4):
            raise ValueError("Supply two coordinates for a tap, four for a swap.")
        if len(cells) == 4 and abs(cells[0]-cells[2]) + abs(cells[1]-cells[3]) != 1:
            raise ValueError("Swap cells must be neighbors.")
        px = []
        for x, y in zip(cells[::2], cells[1::2]):
            if not (1 <= x <= before["columns"] and 1 <= y <= before["rows"]):
                raise ValueError(f"Outside board: {(x, y)}")
            px.extend((round(before["x0"] + (x-1)*before["dx"]), round(before["y0"] + (y-1)*before["dy"])))
        kind = "tap" if len(px) == 2 else "swipe"
        ident = f"T{before['turn']:03d}-{time.time_ns()}"
        self.shot(ident + "-before")
        self.event(id=ident, kind=kind, cells=cells, pixels=px, reason=reason, before=before)
        self.adb("shell", "input", kind, *px, *([180] if kind == "swipe" else []))
        time.sleep(.30)
        after = self.inspect()
        if before["turn"] == after["turn"]:
            time.sleep(.45)
            after = self.inspect()
        shot = self.shot(ident + "-after")
        accepted = after["turn"] == before["turn"] + 1
        self.event(id=ident, kind="receipt", accepted=accepted, after=after, screenshot=shot.name)
        print(f"L{after['level']} {cells} {kind} {'accepted' if accepted else 'no turn spent'} -> "
              f"T{after['turn']} {after['moves']} moves {after['status']} {shot}", flush=True)
        return after


def show(state):
    print(json.dumps(state), flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--session", type=Path, default=DEFAULT_SESSION)
    parser.add_argument("--serial", default="emulator-5554", help="ADB device ID")
    parser.add_argument("--seed", type=int, default=0)
    parser.add_argument("--retry", action="store_true")
    group = parser.add_mutually_exclusive_group(required=True)
    group.add_argument("--select", type=int)
    group.add_argument("--move", nargs="+", type=int)
    group.add_argument("--inspect", action="store_true")
    group.add_argument("--shot", action="store_true")
    group.add_argument("--batch", type=Path, help="TSV: level, x, y, optional to_x, to_y and reason")
    args = parser.parse_args()
    session = Session(args.session, args.serial)
    if args.select:
        show(session.select(args.select, args.seed, args.retry))
    elif args.batch:
        with args.batch.open(encoding="utf-8-sig", newline="") as f:
            for row in csv.reader(f, delimiter="\t"):
                if not row or not row[0].strip() or row[0].startswith("#") or row[0].lower() == "level":
                    continue
                if len(row) not in (3, 5, 6):
                    raise ValueError(f"Invalid TSV row: {row!r}")
                level = int(row[0])
                if session.data["level"] != level:
                    session.select(level, args.seed, args.retry)
                session.move(list(map(int, row[1:5])), row[5] if len(row) == 6 else "")
    elif not session.data["level"]:
        parser.error("Select a board first.")
    elif args.move:
        session.move(args.move)
    elif args.shot:
        print(session.shot(f"screen-{time.time_ns()}"))
    else:
        show(session.inspect())


if __name__ == "__main__":
    main()
