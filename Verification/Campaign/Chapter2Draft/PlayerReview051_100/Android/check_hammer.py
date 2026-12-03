"""Check paid Hammer taps on sealed Safes and exposed soil in the Android player."""
import argparse
import time
from pathlib import Path

from play_session import Session, save


def goals(state):
    return {g["family"]: g["count"] for g in state["goals"]}


def run(session, output):
    output.mkdir(parents=True, exist_ok=True)
    checks = []
    for level, column, row, soil in [(55, 3, 7, False), (77, 2, 10, True), (93, 2, 7, True), (95, 5, 9, False)]:
        before = session.select(level, retry=True)
        target = [round(before["x0"] + (column - 1) * before["dx"]),
                  round(before["y0"] + (row - 1) * before["dy"])]
        hammer = [round(before["width"] * .12), round(before["height"] * .923)]
        session.adb("shell", "input", "tap", *hammer)
        time.sleep(.4)
        selected = session.shot("Hammer-selected")
        session.adb("shell", "input", "tap", *target)
        time.sleep(1.7)
        after = session.inspect()
        targeted = session.shot("Hammer-targeted")
        expected = goals(before)
        if soil:
            expected["floor"] -= 1
        passed = (after["hammer"] == before["hammer"] - int(soil) and
                  after["moves"] == before["moves"] and goals(after) == expected)
        checks.append(dict(level=level, passed=passed, cells=[column, row], hammerIcon=hammer,
                           pixel=target, before=before, after=after,
                           selectedScreenshot=str(selected), targetScreenshot=str(targeted)))
        save(output / "HammerTouches.json", {"checks": checks})
        print(f"Level {level}: passed={passed}, Hammer {before['hammer']} -> {after['hammer']}", flush=True)
    if any(not case["passed"] for case in checks):
        raise RuntimeError("Hammer spending or goal credit differed from the expected result.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--session", type=Path, required=True)
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args()
    run(Session(args.session, "emulator-5554"), args.out)
