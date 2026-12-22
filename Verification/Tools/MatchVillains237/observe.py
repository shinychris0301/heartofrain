"""Ordinary UI observation of the installed Match Villains save.

Explicit verified Android target/package only. Never resets, extracts private data, or changes HOTR.
Use --help. Native video is separately startable/stoppable and saved in segments.
"""
from __future__ import annotations

import argparse
import datetime as dt
import hashlib
import json
import math
import os
from pathlib import Path
import re
import subprocess
import sys
import time

from bluestacks_target import BlueStacksTarget
from native_receipts import read_receipt
from native_health_probe import retry_read_only_probe

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from hotr_ldplayer import find_ldconsole

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Verification" / "Evidence" / "MatchVillains237"
BASE_OUT = OUT
ADB = Path("C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe")
ADB_SERVER_PORT = None
CONSOLE = find_ldconsole()
SERIAL = None
INDEX = None
AVD = None
DEVICE = None
BLUESTACKS = None
ALLOW_STORE_CAPTURE = False
SCREEN_SIZE = None
PACKAGE = "com.goodjobgames.matchvillains"
ACTIVITY = PACKAGE + "/com.unity3d.player.UnityPlayerActivity"
STORE_CAPTURE_ACTIVITIES = {
    "com.android.vending.AssetBrowserActivity",
    "com.google.android.finsky.activities.MainActivity",
    "com.google.android.finsky.activities.MarketDeepLinkHandlerActivity",
    "com.google.android.finsky.transparentmainactivity.TransparentMainActivityPrivate",
}
HIDDEN = getattr(subprocess, "CREATE_NO_WINDOW", 0)
NATIVE_SEGMENT_SECONDS = 170
# Three target checks (two 3s probes each), two 5s focus queries and two
# 5s screenshot/file reads, plus 2s reserve. Native shell capture avoids the
# observed exec-out screencap timeout without replaying any gameplay input.
BLUESTACKS_AFTER_CAPTURE_SECONDS = 40.0


def stamp():
    return dt.datetime.now(dt.timezone.utc).isoformat()


def unique():
    return dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%S") + "_" + str(time.time_ns())[-9:]


def serial_digest():
    return hashlib.sha256(SERIAL.encode("utf-8")).hexdigest()


def public_serial():
    return "sha256:" + serial_digest() if DEVICE is not None else SERIAL


def public_value(value):
    """Physical transport identifiers remain solely in root's private target mapping."""
    if DEVICE is None or not SERIAL:
        return value
    if isinstance(value, str):
        return value.replace(SERIAL, public_serial())
    if isinstance(value, dict):
        return {key: public_value(item) for key, item in value.items()}
    if isinstance(value, (list, tuple)):
        return [public_value(item) for item in value]
    return value


def adb_command(*args):
    route = ["-P", str(ADB_SERVER_PORT)] if ADB_SERVER_PORT is not None else []
    return [str(ADB), *route, "-s", SERIAL, *map(str,args)]


def raw_run(*args, timeout=35, check=True):
    if (BLUESTACKS is not None and SERIAL == "127.0.0.1:6610" and ADB_SERVER_PORT == 5047
            and os.environ.get("MV237_LOCAL_METADATA") == "1"):
        from research_adb_metadata import command, read
        query = command(args)
        if query is not None:
            deadline = time.monotonic() + timeout
            try:
                # Leave time for the CLI if the private socket stalls on this metadata read.
                return read(query, min(2.0, timeout / 2), check)
            except (OSError, ValueError):
                # Only a metadata read may fall back to the ordinary client.
                timeout = deadline - time.monotonic()
                if timeout <= 0:
                    raise RuntimeError("Research ADB metadata timed out") from None
    try:
        result = subprocess.run(adb_command(*args), capture_output=True,
                                timeout=timeout, creationflags=HIDDEN)
    except subprocess.TimeoutExpired as exc:
        raise RuntimeError(public_value(str(exc))) from None
    if result.returncode and check:
        raise RuntimeError(public_value(result.stderr.decode("utf-8", "replace")[:1000]))
    return result.stdout


def run(*args, timeout=35, check=True):
    if BLUESTACKS is not None:
        BLUESTACKS.verify(raw_run)
    return raw_run(*args, timeout=timeout, check=check)


def cleanup_run(*args, timeout=35, check=True):
    """Only metadata and a same-epoch owned screenrecord shutdown bypass an auth hold."""
    if BLUESTACKS is None:
        return run(*args, timeout=timeout, check=check)
    command = tuple(map(str, args))
    permitted = (command == ("shell", "pidof", "screenrecord")
                 or (len(command) == 3 and command[:2] == ("shell", "cat")
                     and re.fullmatch(r"/proc/[1-9][0-9]*/cmdline", command[2]))
                 or (len(command) == 4 and command[:3] == ("shell", "kill", "-2")
                     and re.fullmatch(r"[1-9][0-9]*", command[3])))
    if not permitted:
        raise RuntimeError("Command is not an owned-recorder cleanup operation")
    BLUESTACKS.verify(raw_run, cleanup=True)
    return raw_run(*args, timeout=min(timeout, 3), check=check)


def log(data):
    OUT.mkdir(parents=True, exist_ok=True)
    payload = (json.dumps(public_value({"utc": stamp(), "serial": public_serial(), "ldplayer_index": INDEX,
                                       "avd": AVD, "device_model": DEVICE,
                                       "bluestacks_target": BLUESTACKS.record() if BLUESTACKS else None,
                                       "adb_server_port": ADB_SERVER_PORT,
                                       "allow_store_capture": ALLOW_STORE_CAPTURE, **data}), ensure_ascii=False) + "\n").encode("utf-8")
    fd = os.open(str(OUT / "Actions.jsonl"), os.O_WRONLY | os.O_CREAT | os.O_APPEND, 0o666)
    try:
        os.write(fd, payload)
    finally:
        os.close(fd)


def permitted_focus(line, recording=False):
    components = re.findall(r"\b([A-Za-z][A-Za-z0-9_]*(?:\.[A-Za-z0-9_]+)+)/(\.?[A-Za-z0-9_$]+(?:\.[A-Za-z0-9_$]+)*)", line)
    if len(components) != 1:
        return False
    package, activity = components[0]
    if BLUESTACKS is not None:
        if activity.startswith("."):
            activity = package + activity
        return package + "/" + activity == ACTIVITY
    if package == PACKAGE:
        return True
    if activity.startswith("."):
        activity = package + activity
    return (recording and ALLOW_STORE_CAPTURE and DEVICE is None and package == "com.android.vending"
            and activity in STORE_CAPTURE_ACTIVITIES)


def foreground(recording=False):
    window = run("shell", "dumpsys", "window", timeout=5 if BLUESTACKS else 35).decode("utf-8", "replace")
    focused = [line.strip() for line in window.splitlines() if "mCurrentFocus=" in line]
    if BLUESTACKS is not None:
        require_bluestacks_focus(window)
        return
    # The focused app may remain the game underneath a system/billing/permission window.
    # Actual input focus therefore takes precedence over the underlying app record.
    if focused:
        if all(permitted_focus(line, recording) for line in focused):
            return
        raise RuntimeError("Match Villains does not own input focus; interaction blocked. " + " | ".join(focused)[:500])
    activities = run("shell", "dumpsys", "activity", "activities").decode("utf-8", "replace")
    resumed = [line.strip() for line in activities.splitlines() if "topResumedActivity" in line]
    if not resumed:
        resumed = [line.strip() for line in activities.splitlines() if "mResumedActivity" in line]
    if resumed and all(permitted_focus(line, recording) for line in resumed):
        return
    raise RuntimeError("Match Villains is not foreground; interaction blocked. " + " | ".join(resumed)[:500])


def require_bluestacks_focus(window):
    focused = [line.strip() for line in window.splitlines() if "mCurrentFocus=" in line]
    if len(focused) != 1 or not permitted_focus(focused[0]):
        # Missing/null/ambiguous focus must not fall back to a game underneath an auth dialog.
        raise RuntimeError("BlueStacks game input focus is absent, ambiguous or outside the exact game activity")


def bluestacks_input_budget(args, observation_wait):
    command = tuple(map(str, args))
    if not 0 <= observation_wait <= 60:
        raise RuntimeError("BlueStacks observation wait must be between 0 and 60 seconds")
    if ((command[:3] in (("shell", "input", "swipe"), ("shell", "input", "draganddrop")) and len(command) in (7, 8))
            or (command[:4] == ("shell", "input", "mouse", "swipe") and len(command) in (8, 9))):
        # Budget an omitted Android duration as the allowed maximum.
        has_mouse = command[:4] == ("shell", "input", "mouse", "swipe")
        duration_index = 8 if has_mouse else 7
        duration = int(command[duration_index]) / 1000 if len(command) == duration_index + 1 else 3.0
        if not 0.05 <= duration <= 3.0:
            raise RuntimeError("BlueStacks gesture duration must be 50..3000ms")
    elif ((command[:3] == ("shell", "input", "tap") and len(command) == 5)
          or (command[:3] == ("shell", "input", "keyevent") and len(command) == 4)):
        duration = 0.0
    else:
        raise RuntimeError("BlueStacks gameplay dispatcher accepts bounded tap/swipe/draganddrop/mouse swipe/key commands only")
    transport_timeout = duration + 3.0
    # Include the last 5s focus query and another 2s scheduling reserve.
    return transport_timeout, transport_timeout + observation_wait + BLUESTACKS_AFTER_CAPTURE_SECONDS + 7.0


def require_bluestacks_headroom(state, required_seconds):
    try:
        launch = state["segment_launch_monotonic"]
        if type(launch) not in (int, float) or not math.isfinite(launch):
            raise ValueError("invalid segment clock")
        elapsed = time.monotonic() - launch
    except (KeyError, TypeError, ValueError):
        raise RuntimeError("BlueStacks recording has no valid segment launch clock") from None
    if not math.isfinite(elapsed) or elapsed < -0.1 or NATIVE_SEGMENT_SECONDS - elapsed < required_seconds:
        raise RuntimeError("Insufficient recording segment headroom; finalize and start a fresh segment before input")


def dispatch_bluestacks_input(*args, observation_wait=2.0):
    if BLUESTACKS is None:
        return run(*args)
    transport_timeout, headroom = bluestacks_input_budget(args, observation_wait)
    state = require_bluestacks_recording()
    BLUESTACKS.verify(raw_run)
    # Keep the last guest focus sample adjacent to dispatch, after recording ownership probes.
    window = raw_run("shell", "dumpsys", "window", timeout=5).decode("utf-8", "replace")
    require_bluestacks_focus(window)
    BLUESTACKS.require_released()
    require_bluestacks_headroom(state, headroom)
    return raw_run(*args, timeout=transport_timeout)


def virtual_touch_swipe(values, observation_wait):
    """One bounded Type-B touch gesture on the verified BlueStacks virtual device."""
    if BLUESTACKS is None or len(values) != 5:
        raise RuntimeError("Virtual touch requires the exact BlueStacks target and duration")
    x1, y1, x2, y2, duration_ms = values
    if not 50 <= duration_ms <= 3000:
        raise RuntimeError("Virtual touch duration must be 50..3000ms")
    from native_virtual_touch_device import resolve_virtual_touch_device
    device = run("shell", "getevent", "-lp", timeout=3).decode("utf-8", "replace")
    path = resolve_virtual_touch_device(device)
    state = require_bluestacks_recording()
    BLUESTACKS.verify(raw_run)
    window = raw_run("shell", "dumpsys", "window", timeout=5).decode("utf-8", "replace")
    require_bluestacks_focus(window)
    BLUESTACKS.require_released()
    require_bluestacks_headroom(state, duration_ms / 1000 + observation_wait + BLUESTACKS_AFTER_CAPTURE_SECONDS + 10)
    def event(event_type, code, value):
        return f"sendevent {path} {event_type} {code} {value}"
    def scaled(x, y):
        return (round(x * 32767 / (SCREEN_SIZE[0] - 1)),
                round(y * 32767 / (SCREEN_SIZE[1] - 1)))
    sx, sy = scaled(x1, y1)
    commands = [event(3, 47, 0), event(3, 57, 1), event(3, 53, sx),
                event(3, 54, sy), event(1, 330, 1), event(0, 0, 0)]
    steps = max(2, min(12, duration_ms // 50))
    for step in range(1, steps + 1):
        px = round(x1 + (x2 - x1) * step / steps)
        py = round(y1 + (y2 - y1) * step / steps)
        tx, ty = scaled(px, py)
        commands.extend((f"sleep {duration_ms / steps / 1000:.3f}",
                         event(3, 53, tx), event(3, 54, ty), event(0, 0, 0)))
    commands.extend((event(3, 57, -1), event(1, 330, 0), event(0, 0, 0)))
    return raw_run("shell", "; ".join(commands), timeout=duration_ms / 1000 + 5)


def host_mouse_swipe(values, observation_wait):
    """Post one bounded background mouse drag to the exact research host window."""
    if BLUESTACKS is None or len(values) != 5:
        raise RuntimeError("Host mouse requires the exact BlueStacks target and duration")
    x1, y1, x2, y2, duration_ms = values
    if not 50 <= duration_ms <= 3000:
        raise RuntimeError("Host mouse duration must be 50..3000ms")
    state = require_bluestacks_recording()
    BLUESTACKS.verify(raw_run)
    window = raw_run("shell", "dumpsys", "window", timeout=5).decode("utf-8", "replace")
    require_bluestacks_focus(window)
    BLUESTACKS.require_released()
    require_bluestacks_headroom(state, duration_ms / 1000 + observation_wait + BLUESTACKS_AFTER_CAPTURE_SECONDS + 10)
    import ctypes
    from ctypes import wintypes
    user32 = ctypes.WinDLL("user32", use_last_error=True)
    found = []
    callback_type = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
    def inspect(hwnd, _):
        pid = wintypes.DWORD()
        user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
        if pid.value == BLUESTACKS.host_pid and user32.IsWindowVisible(hwnd):
            title = ctypes.create_unicode_buffer(128)
            klass = ctypes.create_unicode_buffer(128)
            user32.GetWindowTextW(hwnd, title, 128)
            user32.GetClassNameW(hwnd, klass, 128)
            if title.value == "BlueStacks Desktop" and klass.value == "Window Class":
                found.append(hwnd)
        return True
    user32.EnumWindows(callback_type(inspect), 0)
    if len(found) != 1:
        raise RuntimeError("Unique visible exact-host BlueStacks Desktop window not found")
    hwnd = found[0]
    rect = wintypes.RECT()
    if not user32.GetClientRect(hwnd, ctypes.byref(rect)):
        raise RuntimeError("Exact host client rectangle unavailable")
    width, height = rect.right - rect.left, rect.bottom - rect.top
    if not 300 <= width <= 2000 or not 500 <= height <= 3000:
        raise RuntimeError("Exact host client size is outside research viewport bounds")
    def point(x, y):
        px = round(x * (width - 1) / (SCREEN_SIZE[0] - 1))
        py = round(y * (height - 1) / (SCREEN_SIZE[1] - 1))
        return (py << 16) | px
    def post(message, flags, value):
        if not user32.PostMessageW(hwnd, message, flags, value):
            raise RuntimeError("Exact host mouse post failed")
    post(0x200, 0, point(x1, y1))
    post(0x201, 1, point(x1, y1))
    steps = max(2, min(12, duration_ms // 50))
    for step in range(1, steps + 1):
        time.sleep(duration_ms / steps / 1000)
        post(0x200, 1, point(round(x1 + (x2 - x1) * step / steps),
                             round(y1 + (y2 - y1) * step / steps)))
    post(0x202, 0, point(x2, y2))
    return f"PostMessageW exact host hwnd={hwnd} client={width}x{height}".encode("ascii")


def verify_target(index):
    if BLUESTACKS is not None:
        BLUESTACKS.verify(raw_run)
        return
    if DEVICE is not None:
        if not DEVICE.strip():
            raise RuntimeError("Physical-device mode requires a nonempty expected model")
        if not SERIAL or SERIAL.lower().startswith("emulator-") or ":" in SERIAL or not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9_.-]*", SERIAL):
            raise RuntimeError("Physical-device mode requires an explicit non-emulator transport serial")
        model = run("shell", "getprop", "ro.product.model").decode("utf-8", "replace").strip()
        if model != DEVICE or run("shell", "getprop", "ro.kernel.qemu").strip() == b"1":
            raise RuntimeError("Explicit ADB target does not match the expected physical Android device")
        return
    if AVD is not None:
        response = run("emu", "avd", "name").decode("utf-8", "replace")
        names = [line.strip() for line in response.splitlines() if line.strip() and line.strip() != "OK"]
        if names != [AVD] or run("shell", "getprop", "ro.kernel.qemu").strip() != b"1":
            raise RuntimeError("Explicit ADB target does not match the named Android Studio AVD")
        return
    listing = subprocess.run([str(CONSOLE), "list2"], capture_output=True, timeout=20, creationflags=HIDDEN)
    rows = [line.split(",") for line in listing.stdout.decode("utf-8", "replace").splitlines()]
    matching = [row for row in rows if row and row[0] == str(index)]
    if len(matching) != 1 or len(matching[0]) < 7 or matching[0][4] != "1":
        raise RuntimeError("Specified LDPlayer index is not uniquely running")
    if index == 0:
        raise RuntimeError("Original Level 890 instance index0 is protected")
    direct = run("shell", "cat", "/proc/sys/kernel/random/boot_id").decode().strip()
    mapped = subprocess.run([str(CONSOLE), "adb", "--index", str(index), "--command",
                             "shell cat /proc/sys/kernel/random/boot_id"], capture_output=True,
                            timeout=20, creationflags=HIDDEN)
    uuid = re.fullmatch(r"[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}", direct)
    candidates = re.findall(r"[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}", mapped.stdout.decode("utf-8", "replace"))
    if not uuid or mapped.returncode or candidates != [direct]:
        raise RuntimeError("Explicit ADB target does not match the running LDPlayer index")


def video_state_path():
    if BLUESTACKS is not None:
        suffix = "_adb"+str(ADB_SERVER_PORT) if ADB_SERVER_PORT is not None else ""
        return OUT / ("VideoState_bluestacks_" + BLUESTACKS.boot_id + suffix + ".json")
    if DEVICE is not None:
        model = re.sub(r"[^A-Za-z0-9_-]", "_", DEVICE)
        return OUT / ("VideoState_device_" + serial_digest() + "_" + model + ".json")
    suffix = "_" + re.sub(r"[^A-Za-z0-9_-]", "_", AVD) if AVD else ""
    return OUT / ("VideoState_" + SERIAL + suffix + ".json")


def display_size():
    response = run("shell", "wm", "size").decode("utf-8", "replace")
    sizes = re.findall(r"(?:Physical|Override) size:\s*(\d+)x(\d+)", response)
    if not sizes:
        raise RuntimeError("Cannot establish the Android display dimensions")
    return tuple(map(int, sizes[-1]))


def save_video_state(state):
    path = video_state_path()
    write_video_receipt(path, state)
    archive_video_state(state)


def write_video_receipt(path, state):
    tmp = path.with_suffix("." + unique() + ".tmp") if BLUESTACKS is not None else path.with_suffix(".tmp")
    tmp.write_text(json.dumps(public_value(state), indent=2), encoding="utf-8")
    deadline = time.monotonic() + 3
    while True:
        try:
            tmp.replace(path)
            return
        except PermissionError:
            if BLUESTACKS is None or time.monotonic() >= deadline:
                raise
            time.sleep(0.02)


def archive_video_state(state):
    session = state.get("session", "")
    if not re.fullmatch(r"\d{8}T\d{6}_\d{9}", session):
        raise RuntimeError("Cannot archive a video receipt with an invalid session identifier")
    directory = OUT / "VideoSessions"
    directory.mkdir(parents=True, exist_ok=True)
    path = directory / (session + ".json")
    write_video_receipt(path, state)


def owned_screenrecord_pids(remote):
    """Only recognize processes whose exact argv contains our unique public path."""
    found = []
    for candidate in cleanup_run("shell", "pidof", "screenrecord", check=False).split():
        if not candidate.isdigit():
            continue
        argv = cleanup_run("shell", "cat", "/proc/" + candidate.decode() + "/cmdline", check=False).split(b"\0")
        if BLUESTACKS is not None:
            argv = [value for value in argv if value]
            if (len(argv) == 6 and argv[0] in (b"screenrecord", b"/system/bin/screenrecord")
                    and argv[1:] == [b"--time-limit", b"170", b"--bit-rate", b"4000000", remote.encode()]):
                found.append(int(candidate))
            continue
        if argv and argv[0].split(b"/")[-1] == b"screenrecord" and remote.encode() in argv:
            found.append(int(candidate))
    return found


def finish_owned_recording(remote):
    owned = owned_screenrecord_pids(remote)
    for pid in owned:
        # Re-read argv immediately before signaling, to avoid signaling a reused PID.
        if pid in owned_screenrecord_pids(remote):
            cleanup_run("shell", "kill", "-2", pid)
    deadline = time.monotonic() + 12
    while owned_screenrecord_pids(remote):
        if time.monotonic() >= deadline:
            raise RuntimeError("Owned native recording has not finalized; remote file retained")
        time.sleep(0.3)


def complete_mp4(raw):
    offset = 0
    kinds = set()
    while offset + 8 <= len(raw):
        size = int.from_bytes(raw[offset:offset + 4], "big")
        kind = raw[offset + 4:offset + 8]
        header = 8
        if size == 1:
            if offset + 16 > len(raw):
                return False
            size = int.from_bytes(raw[offset + 8:offset + 16], "big")
            header = 16
        elif size == 0:
            size = len(raw) - offset
        if size < header or offset + size > len(raw):
            return False
        kinds.add(kind)
        offset += size
    return offset == len(raw) and {b"ftyp", b"mdat", b"moov"}.issubset(kinds)


def retrieve_segment(pending, recovered=False):
    if BLUESTACKS is not None:
        BLUESTACKS.require_released()
    remote = pending["remote"]
    local = OUT / pending["file"]
    finish_owned_recording(remote)
    run("pull", remote, local, timeout=45)
    raw = local.read_bytes()
    if not complete_mp4(raw):
        raise RuntimeError("Video lacks complete MP4 metadata; remote file retained")
    entry = {"file": pending["file"], "bytes": len(raw), "sha256": hashlib.sha256(raw).hexdigest(),
             "ended_utc": stamp(), "recovered_after_error": recovered}
    # Delete only this exact generated path, and only after a complete local copy exists.
    try:
        run("shell", "rm", remote)
    except Exception as cleanup_error:
        entry["remote_cleanup_error"] = str(cleanup_error)
    return entry


def recover_pending(state):
    if BLUESTACKS is not None:
        validate_bluestacks_state(state)
        BLUESTACKS.require_released()
        foreground(recording=True)
    pending = state.get("pending")
    if not pending:
        return
    for attempt in range(3):
        try:
            verify_target(INDEX)
            entry = retrieve_segment(pending, recovered=True)
            state["segments"].append(entry)
            state["pending"] = None
            log({"phase": "video_segment_recovered", "session": state["session"], **entry})
            return
        except Exception as recovery_error:
            state["recovery_error"] = str(recovery_error)
            if attempt < 2:
                time.sleep(1)
    log({"phase": "video_recovery_incomplete", "session": state["session"],
         "pending": pending, "error": state.get("recovery_error")})


def validate_bluestacks_state(state):
    if not isinstance(state, dict) or state.get("bluestacks_target") != BLUESTACKS.record():
        raise RuntimeError("Video state belongs to a different BlueStacks host/guest epoch")
    if state.get("adb_server_port") != ADB_SERVER_PORT:
        raise RuntimeError("Video state belongs to a different explicit ADB server route")
    if not re.fullmatch(r"\d{8}T\d{6}_\d{9}", state.get("session", "")):
        raise RuntimeError("Invalid BlueStacks video session")
    segments = state.get("segments")
    if not isinstance(segments, list):
        raise RuntimeError("Invalid BlueStacks video segment list")
    pending = state.get("pending")
    if pending is not None:
        name = "MV237_" + state["session"] + "_" + str(len(segments) + 1).zfill(4) + ".mp4"
        if (not isinstance(pending, dict) or pending.get("remote") != "/sdcard/Download/" + name
                or pending.get("file") != "Video/" + name):
            raise RuntimeError("Invalid BlueStacks pending recording paths")


def require_bluestacks_recording():
    """Transport success is not game acceptance; this only verifies capture coverage at dispatch."""
    if BLUESTACKS is None:
        return
    verify_target(INDEX)
    try:
        state = read_receipt(video_state_path())
        validate_bluestacks_state(state)
        health = dt.datetime.fromisoformat(state["health_utc"])
        age = (dt.datetime.now(dt.timezone.utc) - health).total_seconds()
    except (OSError, KeyError, TypeError, ValueError):
        raise RuntimeError("No valid live BlueStacks recording state") from None
    if (state.get("status") != "recording" or state.get("native_ready") is not True
            or not state.get("pending") or not -0.1 <= age <= 3.0
            or type(state.get("native_pid")) is not int
            or owned_screenrecord_pids(state["pending"]["remote"]) != [state["native_pid"]]):
        raise RuntimeError("A matching live native recording is required before gameplay input")
    require_bluestacks_headroom(state, 0)
    return state


def publish_bluestacks_final_state(state):
    """Capture cleanup already ran; storage failures cannot prevent native shutdown."""
    failures = state.setdefault("publication_errors", [])

    def attempt(operation, callback):
        try:
            callback()
        except Exception as exc:
            failures.append({"operation": operation, "error": str(exc)})

    attempt("save_video_state", lambda: save_video_state(state))
    if state.get("status") == "error":
        attempt("video_error log", lambda: log({"phase": "video_error", "session": state["session"],
                                                  "error": state.get("error")}))
        attempt("video_gap log", lambda: log({"phase": "video_gap", "session": state["session"],
                                                "reason": "Recording stopped after an error; no automatic restart"}))
    attempt("video_end log", lambda: log({"phase": "video_end", "session": state["session"],
                                            "status": state["status"], "segments": len(state["segments"])}))
    if failures:
        # A locked main receipt may still permit a distinct fallback. Complete storage
        # failure can prevent every receipt, but native cleanup has already run.
        attempt("save_video_state retry", lambda: save_video_state(state))
        fallback = OUT / "PublicationFailures" / (state["session"] + ".json")
        try:
            fallback.parent.mkdir(parents=True, exist_ok=True)
            write_video_receipt(fallback, state)
        except Exception as exc:
            failures.append({"operation": "fallback receipt", "error": str(exc)})
            try:
                print(json.dumps({"video_finalization_error": state}, ensure_ascii=True), file=sys.stderr)
            except Exception:
                pass


def observe_bluestacks_natural_cap(child, state):
    """Resolve only the native-exit/ADB-client lag at the declared170s cap.

    Earlier disappearance, another native recorder, a nonzero/late client exit
    or any identity/hold failure remains an error. No past receipt is repaired.
    """
    launch = state.get("segment_launch_monotonic")
    if type(launch) not in (int, float) or not math.isfinite(launch):
        return None
    elapsed = time.monotonic() - launch
    if not math.isfinite(elapsed) or elapsed < 170.0:
        return None
    BLUESTACKS.verify(raw_run)
    if run("shell", "pidof", "screenrecord", check=False, timeout=3).strip():
        return None
    try:
        code = child.wait(timeout=3)
    except subprocess.TimeoutExpired:
        return None
    if code != 0:
        return None
    BLUESTACKS.verify(raw_run)
    return {"elapsed_host_monotonic_seconds": elapsed, "adb_exit_code": code,
            "declared_limit_seconds": 170,
            "qualification": "Native PID absent at/after cap and owned ADB client exited0; MP4 integrity checked separately"}


def video_worker(label, session):
    stop = OUT / ("StopVideo_" + session)
    state = {"session": session, "host_pid": os.getpid(), "status": "starting", "started_utc": stamp(),
             "segments": [], "pending": None, "native_ready": False,
             "serial": public_serial(), "avd": AVD, "device_model": DEVICE, "ldplayer_index": INDEX,
             "bluestacks_target": BLUESTACKS.record() if BLUESTACKS else None,
             "adb_server_port": ADB_SERVER_PORT,
             "allow_store_capture": ALLOW_STORE_CAPTURE}
    child = None
    try:
        save_video_state(state)
        log({"phase": "video_start", "session": session, "label": label})
        while not stop.exists():
            foreground(recording=True)
            if run("shell", "pidof", "screenrecord", check=False).strip():
                raise RuntimeError("Another screenrecord process exists; refusing to interfere")
            name = "MV237_" + session + "_" + str(len(state["segments"]) + 1).zfill(4) + ".mp4"
            remote = "/sdcard/Download/" + name
            local = OUT / "Video" / name
            local.parent.mkdir(parents=True, exist_ok=True)
            state["pending"] = {"remote": remote, "file": str(local.relative_to(OUT))}
            if BLUESTACKS is not None:
                state["pending"]["file"] = local.relative_to(OUT).as_posix()
            save_video_state(state)
            if BLUESTACKS is not None:
                reserved_pending = state["pending"]
                try:
                    foreground(recording=True)
                except Exception as prelaunch_focus_error:
                    # This iteration has not reached screenrecord Popen. Earlier
                    # native/launch fields may belong to already finalized clips.
                    if state.get("pending") is reserved_pending:
                        state.setdefault("unstarted_recording_reservations", []).append({
                            "segment_number": len(state["segments"]) + 1,
                            "pending": dict(reserved_pending),
                            "stage": "prelaunch_focus_before_screenrecord_popen",
                            "error": str(prelaunch_focus_error),
                            "screenrecord_popen_attempted": False,
                            "recorded_media": False,
                            "qualification": "This reservation was not launched; no media or coverage is claimed for it. Earlier finalized segments remain separate."})
                        state["pending"] = None
                    raise
                state["segment_launch_monotonic"] = time.monotonic()
                state["segment_launch_utc"] = stamp()
            child = subprocess.Popen(adb_command("shell", "screenrecord", "--time-limit", "170",
                                      "--bit-rate", "4000000", remote), stdin=subprocess.DEVNULL,
                                     stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=HIDDEN)
            time.sleep(0.6)
            # Only this worker may own the single native process; an existing one was rejected above.
            native_pid_raw = run("shell", "pidof", "screenrecord", check=False).strip()
            native_pid = int(native_pid_raw) if native_pid_raw.isdigit() else None
            if native_pid is None or owned_screenrecord_pids(remote) != [native_pid]:
                child.wait(timeout=5)
                raise RuntimeError("Native screenrecord failed to start")
            state["status"] = "recording"
            state["native_ready"] = True
            state["native_pid"] = native_pid
            state["health_utc"] = stamp()
            state["segment_started_utc"] = stamp()
            save_video_state(state)
            log({"phase": "video_segment_begin", "session": session, "file": str(local.relative_to(OUT)),
                 "segment_started_utc": state["segment_started_utc"]})
            while child.poll() is None and not stop.exists():
                if BLUESTACKS is not None:
                    def probe_recording():
                        foreground(recording=True)
                        return owned_screenrecord_pids(remote)
                    def suspend_probe(error):
                        state["native_ready"] = False
                        save_video_state(state)
                        log({"phase": "video_health_probe_retry", "session": session,
                             "error": error, "inputs_allowed_during_retry": False})
                    owners = retry_read_only_probe(probe_recording, suspend_probe)
                    if owners != [native_pid]:
                        cap = observe_bluestacks_natural_cap(child, state) if not owners else None
                        if cap is None:
                            raise RuntimeError("Owned BlueStacks native recording disappeared or changed")
                        state["native_ready"] = False
                        state.setdefault("natural_cap_observations", []).append(cap)
                        log({"phase": "video_native_cap_completed", "session": session,
                             "file": state["pending"]["file"], **cap})
                        break
                    state["native_ready"] = True
                    state["health_utc"] = stamp()
                    save_video_state(state)
                time.sleep(0.4)
            if child.poll() is None:
                finish_owned_recording(remote)
            child.wait(timeout=15)
            state["native_ready"] = False
            save_video_state(state)
            if child.returncode != 0 and not stop.exists():
                raise RuntimeError("ADB recording connection exited unexpectedly; video continuity interrupted")
            entry = retrieve_segment(state["pending"])
            state["segments"].append(entry)
            state["pending"] = None
            save_video_state(state)
            log({"phase": "video_segment_saved", "session": session, **entry})
            if not stop.exists():
                log({"phase": "video_segment_gap", "session": session,
                     "reason": "Native segment finalized/pulled; next segment requires a separate start"})
        state["status"] = "stopped"
    except Exception as exc:
        state["status"] = "error"
        state["native_ready"] = False
        state["error"] = str(exc)
        if BLUESTACKS is not None:
            # Focus/hold checks are sampled, not atomic. Preserve a potentially affected tail for manual review.
            state["requires_manual_recovery"] = True
        else:
            save_video_state(state)
            log({"phase": "video_error", "session": session, "error": str(exc)})
            log({"phase": "video_gap", "session": session, "reason": "Recording stopped after an error; no automatic restart"})
            recover_pending(state)
    finally:
        if BLUESTACKS is not None:
            # Nothing fallible is published before attempting shutdown. Exact argv
            # and the original epoch are still checked by finish_owned_recording.
            if state.get("status") == "error" and state.get("pending"):
                try:
                    finish_owned_recording(state["pending"]["remote"])
                except Exception as cleanup_error:
                    state["owned_cleanup_error"] = str(cleanup_error)
            if child is not None:
                try:
                    child.wait(timeout=5)
                except Exception as child_error:
                    state["adb_child_wait_error"] = str(child_error)
        state["native_ready"] = False
        state["ended_utc"] = stamp()
        if BLUESTACKS is not None:
            publish_bluestacks_final_state(state)
        else:
            save_video_state(state)
            log({"phase": "video_end", "session": session, "status": state["status"], "segments": len(state["segments"])})


def video_start(label):
    foreground(recording=True)
    OUT.mkdir(parents=True, exist_ok=True)
    statepath = video_state_path()
    if statepath.exists():
        state = read_receipt(statepath)
        if BLUESTACKS is not None:
            validate_bluestacks_state(state)
        archive_video_state(state)
        if state.get("status") in ("starting", "recording"):
            raise RuntimeError("A video session is already marked recording; stop it first")
        if state.get("pending"):
            raise RuntimeError("Previous session has an unrecovered clip; run video-recover before starting another")
    session = unique()
    logfile = OUT / ("VideoWorker_" + session + ".log")
    target_args = (["--bluestacks", "--host-pid", str(BLUESTACKS.host_pid),
                    "--host-image", BLUESTACKS.host_image,
                    "--host-creation-filetime", str(BLUESTACKS.host_creation_filetime),
                    "--boot-id", BLUESTACKS.boot_id] if BLUESTACKS is not None else
                   ["--device", DEVICE] if DEVICE is not None else
                   ["--avd", AVD] if AVD is not None else ["--index", str(INDEX)])
    capture_args = ["--allow-store-capture"] if ALLOW_STORE_CAPTURE else []
    server_args = ["--adb-server-port", str(ADB_SERVER_PORT)] if ADB_SERVER_PORT is not None else []
    with logfile.open("ab") as handle:
        child = subprocess.Popen([sys.executable, str(Path(__file__).resolve()), "--serial", SERIAL,
                                  "--adb", str(ADB), *target_args, *capture_args, *server_args,
                                  "_video_worker", "--label", label, "--note", session],
                                 stdin=subprocess.DEVNULL, stdout=handle, stderr=handle,
                                 creationflags=HIDDEN | getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0))
    deadline = time.monotonic() + 30
    while time.monotonic() < deadline:
        if statepath.exists():
            state = read_receipt(statepath)
            if state.get("session") == session:
                if state.get("status") == "recording" and state.get("native_ready") is True:
                    print(json.dumps({"session": session, "host_pid": child.pid, "state": str(statepath),
                                      "worker_log": str(logfile), "native_ready": True,
                                      "segment_started_utc": state.get("segment_started_utc")}))
                    return
                if state.get("status") == "error":
                    raise RuntimeError("Native recording failed to become ready; inspect " + str(logfile))
        if child.poll() is not None:
            raise RuntimeError("Video worker exited before native recording was ready; inspect " + str(logfile))
        time.sleep(0.2)
    (OUT / ("StopVideo_" + session)).write_text(stamp(), encoding="utf-8")
    log({"phase": "video_start_timeout", "session": session,
         "reason": "No native-ready confirmation within 30 seconds; stop requested and no recording claimed"})
    raise RuntimeError("Native recording did not become ready within 30 seconds; stop requested")


def video_stop():
    statepath = video_state_path()
    state = read_receipt(statepath)
    if BLUESTACKS is not None:
        validate_bluestacks_state(state)
    if state.get("status") not in ("starting", "recording"):
        print(json.dumps(state))
        return
    (OUT / ("StopVideo_" + state["session"])).write_text(stamp(), encoding="utf-8")
    deadline = time.monotonic() + 30
    while time.monotonic() < deadline:
        state = read_receipt(statepath)
        if state.get("status") not in ("starting", "recording"):
            print(json.dumps(state))
            return
        time.sleep(0.4)
    raise RuntimeError("Video stop requested; worker has not finalized yet. Inspect state and worker log.")


def video_recover():
    state = json.loads(video_state_path().read_text(encoding="utf-8"))
    if BLUESTACKS is not None:
        validate_bluestacks_state(state)
    if state.get("status") in ("starting", "recording"):
        raise RuntimeError("Stop the active video worker before manual recovery")
    if "pending" not in state and state.get("status") == "error":
        # Compatibility with earlier worker receipts that did not persist their pending filename.
        session = state.get("session", "")
        if not re.fullmatch(r"\d{8}T\d{6}_\d{9}", session):
            raise RuntimeError("Invalid historical session identifier")
        name = "MV237_" + session + "_" + str(len(state.get("segments", [])) + 1).zfill(4) + ".mp4"
        state["pending"] = {"remote": "/sdcard/Download/" + name, "file": "Video/" + name}
    recover_pending(state)
    save_video_state(state)
    print(json.dumps(state))


def complete_png(data):
    return data.startswith(b"\x89PNG\r\n\x1a\n") and b"IEND" in data[-20:]


def capture(label, action_id=None, *, direct_transfer=False):
    foreground(recording=True)
    OUT.mkdir(parents=True, exist_ok=True)
    safe = re.sub(r"[^A-Za-z0-9_-]", "_", public_value(label))[:65] or "capture"
    path = OUT / "Screens" / (unique() + "_" + safe + ".png")
    path.parent.mkdir(exist_ok=True)
    remote = None
    raw = None
    method = "exec_out_screencap"
    native_source = {}
    if BLUESTACKS is not None:
        if direct_transfer:
            BLUESTACKS.verify(raw_run)
            try:
                if (SERIAL == "127.0.0.1:6610" and ADB_SERVER_PORT == 5047
                        and os.environ.get("MV237_NATIVE_RGBA") == "1"):
                    from native_rgba_capture import encode
                    raw, native_source = encode(raw_run("exec-out", "screencap", timeout=3))
                    method = "exec_out_screencap_rgba"
                else:
                    pixels = raw_run("exec-out", "screencap", "-p", timeout=3)
                    if complete_png(pixels):
                        raw = pixels
            except (RuntimeError, ValueError, OSError) as error:
                log({"phase":"read_only_capture_transfer_failed","action_id":action_id,"error":str(error)})
            if raw is None:
                foreground(recording=True)
        if raw is None:
            remote = "/sdcard/Download/MV237_Capture_" + path.name
            run("shell", "screencap", "-p", remote, timeout=5)
            raw = raw_run("exec-out", "cat", remote, timeout=5)
    else:
        raw = run("exec-out", "screencap", "-p", timeout=35)
    if BLUESTACKS is not None:
        foreground(recording=True)  # Discard pixels if focus/epoch/hold changed during capture.
    if not complete_png(raw):
        raise RuntimeError("Native screenshot was not a complete PNG")
    path.write_bytes(raw)
    digest = hashlib.sha256(raw).hexdigest()
    retained, cleanup = remote, {}
    # Delete the guest copy only after the host copy reads back identical, so the guest
    # Download folder no longer grows by one PNG per capture (doc: BlueStacks storage, 12 Dec 2026).
    if remote:
        if hashlib.sha256(path.read_bytes()).hexdigest() != digest:
            cleanup["remote_cleanup_error"] = "host copy did not read back identical; remote file retained"
        else:
            try:
                run("shell", "rm", remote, timeout=5)
                retained = None
            except Exception as cleanup_error:
                cleanup["remote_cleanup_error"] = str(cleanup_error)
    log({"phase": "capture", "action_id": action_id, "label": label,
         "file": str(path.relative_to(OUT)), "sha256": digest,
         "capture_method": "shell_file_then_exec_out_cat" if remote else method,
         "retained_remote": retained, **({"deleted_remote": remote} if remote and retained is None else {}),
         **cleanup, **native_source})
    return str(path)


def main(argv=None):
    global SERIAL, INDEX, AVD, DEVICE, BLUESTACKS, ADB, OUT, SCREEN_SIZE, ALLOW_STORE_CAPTURE, ADB_SERVER_PORT
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--serial", required=True, help="explicit Android transport serial; no default/wildcard target")
    target = parser.add_mutually_exclusive_group(required=True)
    target.add_argument("--index", type=int, help="legacy LDPlayer index; verified against ADB boot identity")
    target.add_argument("--avd", help="expected Android Studio AVD name; verified through emulator console")
    target.add_argument("--device", help="expected physical ro.product.model; excludes emulator transports")
    target.add_argument("--bluestacks", action="store_true", help="explicit loopback BlueStacks host/guest epoch")
    parser.add_argument("--host-pid", type=int)
    parser.add_argument("--host-image")
    parser.add_argument("--host-creation-filetime", type=int)
    parser.add_argument("--boot-id")
    parser.add_argument("--adb", type=Path, help="ADB executable; AVD/device default is F:/AndroidDev/Sdk/platform-tools/adb.exe")
    parser.add_argument("--adb-server-port",type=int,help="explicit dedicated local server port for BlueStacks only")
    parser.add_argument("--allow-store-capture", action="store_true",
                        help="emulator capture/video only: permit three known Play Store activities; never store input")
    parser.add_argument("action", choices=["launch", "capture", "tap", "swipe", "draganddrop", "mouse-swipe", "touch-swipe", "host-swipe", "key", "note", "video-start", "video-stop", "video-recover", "_video_worker"])
    parser.add_argument("values", nargs="*", type=int)
    parser.add_argument("--label", default="observation")
    parser.add_argument("--note", default="")
    parser.add_argument("--wait", type=float, default=2.0)
    parser.add_argument("--before-snapshot-path", type=Path)
    parser.add_argument("--before-snapshot-sha256")
    args = parser.parse_args(argv)
    if args.adb_server_port is not None and (not args.bluestacks or not 1 <= args.adb_server_port <= 65535):
        parser.error("Explicit ADB server port requires BlueStacks and a port from1 through65535")
    ADB_SERVER_PORT = args.adb_server_port
    if args.bluestacks:
        if (args.host_pid is None or args.host_image is None or args.host_creation_filetime is None
                or args.boot_id is None or args.adb is None):
            parser.error("BlueStacks requires --adb, --host-pid, --host-image, --host-creation-filetime and --boot-id")
        try:
            BLUESTACKS = BlueStacksTarget(args.serial, args.host_pid, args.host_image,
                                         args.host_creation_filetime, args.boot_id,
                                         BASE_OUT / "Setup/ADBBlueStacksPrivateAuthHold.json")
        except ValueError as exc:
            parser.error(str(exc))
        OUT = BASE_OUT / "ADBBlueStacks" / ("Boot_" + BLUESTACKS.boot_id)
    elif any(value is not None for value in (args.host_pid, args.host_image, args.host_creation_filetime, args.boot_id)):
        parser.error("host/boot binding arguments require --bluestacks")
    elif args.device is not None:
        if args.serial.lower().startswith("emulator-") or not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9_.-]*", args.serial):
            parser.error("physical mode requires an explicit non-emulator transport serial")
    elif not re.fullmatch(r"emulator-[0-9]+", args.serial):
        parser.error("emulator mode requires an explicit emulator-NNNN serial")
    if not args.bluestacks and args.avd is None and args.device is None and args.serial == "emulator-5554" and args.action not in ("capture", "note"):
        parser.error("original Level 890 emulator save is protected; use the separate fresh emulator")
    SERIAL = args.serial
    INDEX = args.index
    AVD = args.avd
    DEVICE = args.device
    ALLOW_STORE_CAPTURE = args.allow_store_capture
    if ALLOW_STORE_CAPTURE and (DEVICE is not None or BLUESTACKS is not None):
        parser.error("store capture is restricted to explicit emulator targets")
    sdk_adb = Path("F:/AndroidDev/Sdk/platform-tools/adb.exe")
    ADB = args.adb or (sdk_adb if (AVD is not None or DEVICE is not None) and sdk_adb.is_file() else ADB)
    if not ADB.is_file():
        parser.error("ADB executable is missing")
    if BLUESTACKS is not None and args.action == "video-stop":
        # A host-local stop flag is safe during private authentication; the worker owns guarded cleanup.
        video_stop()
        return
    verify_target(INDEX)
    if args.action == "video-start":
        video_start(args.label)
        return
    if args.action == "video-stop":
        video_stop()
        return
    if args.action == "video-recover":
        video_recover()
        return
    if args.action == "_video_worker":
        video_worker(args.label, args.note)
        return
    if not 0 <= args.wait <= 60:
        parser.error("wait must be between 0 and 60 seconds")
    aid = unique()
    if args.action == "note":
        log({"action_id": aid, "phase": "note", "label": args.label, "note": args.note})
        print(json.dumps({"action_id": aid, "logged": True}))
        return
    direct = (BLUESTACKS is not None and SERIAL == "127.0.0.1:6610" and ADB_SERVER_PORT == 5047
              and os.environ.get("MV237_DIRECT_NATIVE_PNG") == "1")
    if args.action == "capture":
        if not direct:
            foreground(recording=True)
        print(json.dumps({"action_id": aid, "file": capture(args.label, aid, direct_transfer=direct)}))
        return
    if args.action != "launch":
        foreground()
        if BLUESTACKS is not None:
            require_bluestacks_recording()
    counts = {"launch": (0,), "tap": (2,), "swipe": (4, 5), "draganddrop": (4, 5), "mouse-swipe": (4, 5), "touch-swipe": (5,), "host-swipe": (5,), "key": (1,)}
    if len(args.values) not in counts[args.action]:
        parser.error("wrong number of coordinates/key values")
    if args.action in ("tap", "swipe", "draganddrop", "mouse-swipe", "touch-swipe", "host-swipe"):
        SCREEN_SIZE = display_size()
        coords = args.values[:2] if args.action == "tap" else args.values[:4]
        if any(v < 0 for v in coords) or any(coords[i] >= SCREEN_SIZE[i % 2] for i in range(len(coords))):
            parser.error("coordinates must fit the verified " + str(SCREEN_SIZE) + " Android display")
    if args.action in ("swipe", "draganddrop", "mouse-swipe", "touch-swipe", "host-swipe") and len(args.values) == 5 and not 50 <= args.values[4] <= 3000:
        parser.error("gesture duration must be 50..3000ms")
    if args.action == "key" and args.values[0] not in (4, 66):
        parser.error("only BACK (4) and ENTER (66) are allowed")
    before_snapshot = None
    if args.before_snapshot_path is not None or args.before_snapshot_sha256 is not None:
        if (BLUESTACKS is None or args.action not in ("tap", "swipe")
                or args.before_snapshot_path is None or args.before_snapshot_sha256 is None):
            raise RuntimeError("Before snapshot requires an exact BlueStacks tap/swipe and both source fields")
        from native_before_snapshot import reviewed_before
        before_snapshot = reviewed_before(OUT, BLUESTACKS.record(), ADB_SERVER_PORT,
                                          args.before_snapshot_path, args.before_snapshot_sha256)
    before = (before_snapshot["file"] if before_snapshot else
              capture(args.label + "_before", aid, direct_transfer=direct) if args.action != "launch" else None)
    log({"action_id": aid, "phase": "before", "action": args.action, "values": args.values,
         "label": args.label, "note": args.note, "before": before, "display_size": SCREEN_SIZE,
         "reviewed_before_snapshot": before_snapshot})
    if BLUESTACKS is not None and args.action == "launch":
        log({"action_id": aid, "phase": "startup_recording_gap",
             "reason": "Game-only capture cannot start before verified game focus; launch/startup is not recorded by this action."})
    dispatch_status = "not_attempted"
    try:
        if args.action != "launch" and BLUESTACKS is None:
            # Recheck after the screenshot; it may take long enough for a new window to appear.
            foreground()
        dispatch_status = "unknown"
        if args.action == "launch":
            output = run("shell", "am", "start", "-n", ACTIVITY).decode("utf-8", "replace")
        elif args.action == "key":
            output = dispatch_bluestacks_input("shell", "input", "keyevent", args.values[0], observation_wait=args.wait).decode("utf-8", "replace")
        elif args.action == "mouse-swipe":
            output = dispatch_bluestacks_input("shell", "input", "mouse", "swipe", *args.values, observation_wait=args.wait).decode("utf-8", "replace")
        elif args.action == "touch-swipe":
            output = virtual_touch_swipe(args.values, args.wait).decode("utf-8", "replace")
        elif args.action == "host-swipe":
            output = host_mouse_swipe(args.values, args.wait).decode("utf-8", "replace")
        else:
            output = dispatch_bluestacks_input("shell", "input", args.action, *args.values, observation_wait=args.wait).decode("utf-8", "replace")
        dispatch_status = "host_posted" if args.action == "host-swipe" else "adb_completed"
        log({"action_id": aid, "phase": "dispatch_result", "action": args.action,
             "dispatch_status": dispatch_status, "adb_exit_code": 0, "adb_output": output[:1000]})
        time.sleep(args.wait)
        after = capture(args.label + "_after", aid, direct_transfer=direct)
        log({"action_id": aid, "phase": "after", "action": args.action, "after": after,
             "dispatch_status": dispatch_status})
        print(json.dumps({"action_id": aid, "file": after}))
    except Exception as exc:
        log({"action_id": aid, "phase": "error", "action": args.action,
             "dispatch_status": dispatch_status, "error_type": type(exc).__name__, "error": str(exc)})
        raise


if __name__ == "__main__":
    main()
