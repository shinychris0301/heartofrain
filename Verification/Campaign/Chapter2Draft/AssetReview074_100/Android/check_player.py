"""Play the catalog openings via Android input and compare each move with the canonical replay."""
import argparse
import json
from pathlib import Path
import subprocess
import time
import uuid

from build_player import DRAFT, PACKAGE, sha, write


def play(run, serial, first, last, retry_seed):
    evidence = run / "Evidence"
    device = evidence / (f"Retry{first}_{retry_seed}" if retry_seed else "Touch")
    device.mkdir(exist_ok=True)
    adb = ["E:/AndroidDev/Sdk/platform-tools/adb.exe", "-s", serial]

    def call(*args, timeout=90, check=True):
        result = subprocess.run([*adb, *map(str, args)], capture_output=True, timeout=timeout)
        if check and result.returncode:
            raise RuntimeError(f"ADB {args} returned {result.returncode}: {(result.stdout + result.stderr).decode(errors='replace').strip()}")
        return result.stdout

    def app_hash(name):
        path = call("shell", "pm", "path", name).decode().strip().removeprefix("package:")
        return call("shell", "sha256sum", path).decode().split()[0]

    identity = json.loads((evidence / "Apk.json").read_bytes())
    apk = Path(identity["apk"])
    assert sha(apk) == identity["sha256"]
    inputs = json.loads((evidence / "CompiledInputs.json").read_bytes())
    replay_file = DRAFT / "CheckedReplays.json"
    assert sha(replay_file) == inputs[replay_file.relative_to(DRAFT.parents[2]).as_posix()]
    routes = json.loads((run / "ProbeSource/CheckedRoutes.json").read_bytes())["runs"]
    command = call("install", "-r", apk, timeout=180)
    assert b"Success" in command and app_hash(PACKAGE) == identity["sha256"]
    owner_package = "com.hotr.referenceopening73"
    prior = app_hash(owner_package)
    run_id = uuid.uuid4().hex
    base = f"/sdcard/Android/data/{PACKAGE}/files/{run_id}"
    activity = "/com.unity3d.player.UnityPlayerActivity"
    report = {"package": PACKAGE, "apkSHA256": identity["sha256"], "serial": serial,
              "android": call("shell", "getprop", "ro.build.version.release").decode().strip(),
              "scope": "Authored-seed Android OS touch routes on the isolated diagnostic Unity player; fourfold animation playback.",
              "levels": []}

    def stage(level, turn):
        limit = time.monotonic() + (110 if turn == 0 else 55)
        while time.monotonic() < limit:
            data = call("exec-out", "cat", f"{base}/L{level}_{turn}.json", timeout=15, check=False)
            if data.startswith(b"{"):
                observed = json.loads(data)
                assert (observed["package"], observed["level"], observed["turn"]) == (PACKAGE, level, turn)
                return observed
            time.sleep(.28)
        raise TimeoutError(f"Waiting for Android level {level}, completed move {turn}")

    def send_input(level, turn, action, state, points):
        current = f"{base}/L{level}_{turn}.json"
        following = f"{base}/L{level}_{turn + 1}.json"
        claim = f"{base}/input-{level}-{turn}"
        gesture = (["swipe", *points, 180] if action["kind"] == "swap" else ["tap", *points[:2]])
        command = "input " + " ".join(map(str, gesture))
        # A lost adb reply can follow an accepted touch. Only the shell that
        # creates this turn's directory may issue its input event.
        dispatch = (f"test -f {following} && exit 0; test -f {current} || exit 2; "
                    f"mkdir {claim} || exit 3; {command}")
        for attempt in range(2):
            try:
                call("shell", dispatch)
                return
            except (RuntimeError, subprocess.TimeoutExpired) as exc:
                print(f"Level {level}, move {turn + 1}: {exc}", flush=True)
                claim_state = call("shell", f"if test -d {claim}; then echo claimed; else echo absent; fi",
                                   timeout=15, check=False).strip()
                if attempt == 0 and claim_state == b"absent" and stage(level, turn) == state:
                    continue
                # The device claimed this gesture, or its dispatch state is unknown.
                # Resolve the acknowledgement against the published next move.
                completed = stage(level, turn + 1)
                assert completed["fingerprint"] == action["after"]
                return

    try:
        launch = call("shell", "am", "start", "-W", "-S", "-n", PACKAGE + activity,
                      "--es", "reviewRun", run_id, "--ei", "reviewFirst", first, "--ei", "reviewSeed", retry_seed)
        assert b"Status: ok" in launch
        for n in range(first, last + 1):
            definition = DRAFT / f"C02_L{n:03}.json"
            level = json.loads(definition.read_bytes())
            seed = retry_seed if n == first and retry_seed else level["tileSeed"]
            assert seed in [level["tileSeed"], *level["retryOpeningSeeds"]]
            route = next(r for r in routes if (r["seed"], r["level"]) == (seed, n))
            record = []
            for i, action in enumerate(route["actions"]):
                state = stage(n, i)
                assert state["kind"] == action["kind"] and state["fingerprint"] == action["before"]
                assert state["moves"] == route["budget"] - i and state["seed"] == seed
                if not i:
                    assert state["definitionSHA256"].lower() == sha(definition)
                    png = call("exec-out", "screencap", "-p")
                    assert png.startswith(b"\x89PNG") and len(png) > 20000
                    (device / f"Level{n}.png").write_bytes(png)
                if n == 98 and retry_seed == 198276 and i == 3:
                    assert state["status"] == "Playing" and state["moves"] == 20
                    recovery = call("exec-out", "screencap", "-p")
                    assert recovery.startswith(b"\x89PNG") and len(recovery) > 20000
                    (device / "Retry98Recovered.png").write_bytes(recovery)
                points = [state[k] for k in ("fromX", "fromY", "toX", "toY")]
                assert all(0 < p < (state["width"] if j % 2 == 0 else state["height"]) for j, p in enumerate(points))
                send_input(n, i, action, state, points)
                record.append(state)
            final = stage(n, len(record))
            assert final["status"] == "Won" and final["remainingGoals"] == 0 and final["fingerprint"] == route["actions"][-1]["after"]
            write(device / f"Level{n}.json", [*record, final])
            report["levels"].append({"level": n, "sourceSHA256": sha(definition), "seed": seed, "moves": len(record),
                                      "budget": route["budget"], "openingFingerprint": record[0]["fingerprint"],
                                      "terminalFingerprint": final["fingerprint"], "allGoalsCleared": True,
                                      "openingPngSHA256": sha(device / f"Level{n}.png"), "touchRecordSHA256": sha(device / f"Level{n}.json")})
            print(f"Android level {n}: all goals cleared in {len(record)} touches.", flush=True)
            report["unity"] = final["unity"]
            report["graphics"] = final["graphics"]
            write(device / f"DeviceRunFrom{first}.json", report)
    finally:
        call("shell", "am", "force-stop", PACKAGE)
        assert app_hash(owner_package) == prior
        assert b"Status: ok" in call("shell", "am", "start", "-W", "-n", owner_package + activity)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--serial", default="emulator-5554")
    parser.add_argument("--first", type=int, choices=range(74, 101), default=74)
    parser.add_argument("--last", type=int, choices=range(74, 101), default=100)
    parser.add_argument("--retry-seed", type=int, default=0)
    args = parser.parse_args()
    if args.last < args.first:
        parser.error("--last must be at least --first")
    play(args.output.resolve(), args.serial, args.first, args.last, args.retry_seed)
