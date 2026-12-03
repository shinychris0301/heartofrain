"""View fifty persistent native boards and submit only manually specified inputs."""

import argparse
import csv
import json
import re
import time
import uuid
from pathlib import Path

DEFAULT = Path("E:/HOTR_BuildTemp/PlayerBoardReview051_100/ManualBoards")


def load(directory, n):
    path = directory / f"L{n:03}-board.json"
    for attempt in range(8):
        try:
            return json.loads(path.read_bytes())
        except PermissionError:
            if attempt == 7:
                raise
            time.sleep(.04)


def visible_match(board, gesture):
    """Check current colors at the endpoints as if exchanged, without resolving a turn."""
    a = gesture["x"]-1, gesture["y"]-1
    b = gesture["x2"]-1, gesture["y2"]-1
    if a == b:
        return ""
    grid = [row.split() for row in board["cells"]]

    def tile(x, y):
        if (x, y) == a:
            x, y = b
        elif (x, y) == b:
            x, y = a
        if 0 <= y < len(grid) and 0 <= x < len(grid[y]):
            return grid[y][x].rstrip("~")
        return None

    hits = set()
    for x, y in (a, b):
        color = tile(x, y)
        if color not in ("L", "H", "S", "W"):
            continue
        for dx, dy in ((1, 0), (0, 1)):
            lo, hi = -1, 1
            while tile(x+lo*dx, y+lo*dy) == color:
                lo -= 1
            while tile(x+hi*dx, y+hi*dy) == color:
                hi += 1
            if hi-lo > 3:
                hits.update((x+i*dx, y+i*dy) for i in range(lo+1, hi))
        for sy in (y-1, y):
            for sx in (x-1, x):
                square = {(sx, sy), (sx+1, sy), (sx, sy+1), (sx+1, sy+1)}
                if all(tile(*p) == color for p in square):
                    hits.update(square)
    return (" m"+str(len(hits))) if hits else ""


def view(board, style):
    n = board["level"]
    print(f"L{n} T{board['turn']} {board['status']} {board['moves']} moves | {', '.join(board['goals'])}")
    if style == "grid":
        for y, row in enumerate(board["cells"], 1):
            print(f"{y:2} {row}")
    if style != "status":
        options = [f"{i}:{desc}{visible_match(board, move)}"
                   for i, (desc, move) in enumerate(zip(board["options"], board["gestures"]), 1)]
        print(" | ".join(options))


def dispatch(directory, inputs, stop):
    ident = uuid.uuid4().hex
    base = directory / f"{time.time_ns()}-{ident}"
    pending = base.with_suffix(".tmp")
    pending.write_text(json.dumps({"id": ident, "inputs": inputs, "stop": stop}), encoding="utf-8")
    pending.replace(base.with_suffix(".request"))
    answer = base.with_suffix(".reply")
    limit = time.monotonic() + 100
    while not answer.exists():
        if time.monotonic() > limit:
            raise TimeoutError(f"Waiting for {answer}. Look for failure.txt and ManualBoards.log in {directory}.")
        time.sleep(.045)
    r = json.loads(answer.read_bytes())
    if r.get("error"):
        raise RuntimeError(r["error"])
    for o in r["outcomes"]:
        if not o["accepted"]:
            print(f"REJECTED L{o['input']['level']} T{o['turn']}: {o['reason']}")


def main():
    p = argparse.ArgumentParser(description=__doc__)
    action = p.add_mutually_exclusive_group(required=True)
    action.add_argument("--view", nargs="*", type=int, help="show these boards, or all levels")
    action.add_argument("--choices", nargs="+", help='explicit numbered choices, e.g. "51=2 52=4" (optional 51@3=2 turn guard)')
    action.add_argument("--batch", type=Path, help="TSV with level, from_x/from_row, to_x/to_row, optional reason")
    action.add_argument("--stop", action="store_true", help="gracefully end the Unity host")
    p.add_argument("--style", choices=("grid", "options", "status"), default="options")
    p.add_argument("--dir", type=Path, default=DEFAULT)
    args = p.parse_args()
    if not (args.dir / "ready.txt").exists():
        p.error(f"Host has not published ready.txt in {args.dir}")
    levels, inputs = [], []
    if args.choices:
        for text in re.split(r"[\s,;]+", " ".join(args.choices).strip()):
            match = re.fullmatch(r"(\d+)(?:@(\d+))?=(\d+)", text)
            if not match:
                p.error(f"Invalid choice {text}")
            n, guard, i = match.groups()
            n, i = int(n), int(i)
            b = load(args.dir, n)
            if guard is not None and int(guard) != b["turn"]:
                p.error(f"L{n} is already on turn {b['turn']}")
            if n in levels or not 1 <= i <= len(b["gestures"]):
                p.error(f"L{n}: duplicate or unavailable choice {i}")
            move = b["gestures"][i-1]
            move["reason"] = f"Manual choice {i} on visible L{n} T{b['turn']}: {b['options'][i-1]}"
            inputs.append(move)
            levels.append(n)
    elif args.batch:
        with args.batch.open(encoding="utf-8-sig", newline="") as f:
            for r in csv.reader(f, delimiter="\t"):
                if not r or not r[0].strip() or r[0].startswith("#") or r[0].lower() == "level":
                    continue
                n, x, y, x2, y2 = map(int, r[:5])
                if n in levels:
                    p.error("Submit one turn per board per batch.")
                inputs.append(dict(level=n, turn=load(args.dir,n)["turn"], x=x, y=y, x2=x2, y2=y2, reason=r[5] if len(r)>5 else ""))
                levels.append(n)
    elif args.view is not None:
        levels = args.view or list(range(51,101))
    if inputs or args.stop:
        dispatch(args.dir, inputs, args.stop)
    for n in levels:
        view(load(args.dir,n), args.style)


if __name__ == "__main__":
    main()
