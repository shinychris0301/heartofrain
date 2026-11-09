"""Supervise the authorized exact-game process-loopback companion.

No game inputs, screenshots, endpoint/microphone capture, rebuilding or kills.
Only the existing ProcessAudio binary can record; this controller rotates it.
"""
from __future__ import annotations

import argparse
import csv
import ctypes
from ctypes import wintypes as w
import datetime as dt
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time
import wave

ROOT = Path(__file__).resolve().parents[3]
EVIDENCE = ROOT / "Verification/Evidence/MatchVillains237"
AUDIO = (EVIDENCE / "Windows/Audio").resolve()
SETUP = EVIDENCE / "Setup"
EXE = ROOT / ".verification-cache/MatchVillains237/ProcessAudio/ProcessAudio.exe"
DLL = EXE.with_suffix(".dll")
SOURCE = Path(__file__).with_name("ProcessAudio") / "Program.cs"
STATE = SETUP / "AudioSupervisorState.json"
LAUNCHER = SETUP / "AudioSupervisorLauncher.json"
REPORT = SETUP / "AudioCaptureValidation.json"
STOP = SETUP / "AudioSupervisor.stop"
EVENTS = AUDIO / "AudioSupervisor.events.jsonl"
HWND, GAME_PID = 71796, 10536
TITLE = "Match Villains - SloppyMartyr160"
MAX_SECONDS, ROTATE_SECONDS, OVERLAP_SECONDS = 3600, 3480, 2
POLL_SECONDS, READY_TIMEOUT, FINALIZE_TIMEOUT = 5, 30, 45
HIDDEN = 0x08000000 | 0x00004000 | 0x00000200


def now():
    return dt.datetime.now(dt.timezone.utc)


def utc(value):
    return dt.datetime.fromisoformat(value.replace("Z", "+00:00"))


def digest(path):
    with Path(path).open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def read(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def write(path, value):
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    fd, name = tempfile.mkstemp(prefix=path.name + ".", suffix=".tmp", dir=path.parent)
    try:
        with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as stream:
            json.dump(value, stream, indent=2)
            stream.write("\n")
            stream.flush()
            os.fsync(stream.fileno())
        deadline=time.monotonic()+3
        while True:
            try:
                os.replace(name,path)
                break
            except PermissionError:
                if time.monotonic()>=deadline:raise
                time.sleep(.05)
    finally:
        if os.path.exists(name):
            os.unlink(name)


def event(kind, **fields):
    with EVENTS.open("a", encoding="utf-8") as stream:
        stream.write(json.dumps(dict(utc=now().isoformat(), kind=kind, **fields)) + "\n")


def scoped(value):
    path = Path(value).resolve()
    if not path.is_relative_to(AUDIO) or not AUDIO.is_relative_to(ROOT.resolve()):
        raise ValueError("Audio path leaves the authorized evidence directory")
    return path


def same_path(a, b):
    return os.path.normcase(str(Path(a).resolve())) == os.path.normcase(str(Path(b).resolve()))


def paths(base):
    base = scoped(base)
    return dict(base=str(base), output=str(base) + ".wav",
                receipt=str(base) + ".wav.json", timing=str(base) + ".wav.packets.csv",
                ready=str(base) + ".ready.json", stop=str(base) + ".stop",
                launcher=str(base) + ".launcher.json",
                stdout=str(base) + ".stdout.txt", stderr=str(base) + ".stderr.txt")


class Win:
    """Read-only target/process identity APIs, plus a controller-only mutex."""
    def __init__(self):
        if os.name != "nt" or ctypes.sizeof(ctypes.c_void_p) != 8:
            raise RuntimeError("Windows x64 required")
        self.k = ctypes.WinDLL("kernel32", use_last_error=True)
        self.u = ctypes.WinDLL("user32", use_last_error=True)
        for name, argtypes, restype in [
            ("OpenProcess", [w.DWORD, w.BOOL, w.DWORD], w.HANDLE),
            ("CloseHandle", [w.HANDLE], w.BOOL),
            ("GetExitCodeProcess", [w.HANDLE, ctypes.POINTER(w.DWORD)], w.BOOL),
            ("GetProcessTimes", [w.HANDLE] + [ctypes.POINTER(w.FILETIME)] * 4, w.BOOL),
            ("QueryFullProcessImageNameW", [w.HANDLE, w.DWORD, w.LPWSTR, ctypes.POINTER(w.DWORD)], w.BOOL),
            ("CreateMutexW", [w.LPVOID, w.BOOL, w.LPCWSTR], w.HANDLE),
            ("WaitForSingleObject", [w.HANDLE, w.DWORD], w.DWORD),
            ("ReleaseMutex", [w.HANDLE], w.BOOL),
        ]:
            fn = getattr(self.k, name)
            fn.argtypes, fn.restype = argtypes, restype
        self.u.IsWindow.argtypes, self.u.IsWindow.restype = [w.HWND], w.BOOL
        self.u.GetWindowThreadProcessId.argtypes = [w.HWND, ctypes.POINTER(w.DWORD)]
        self.u.GetWindowThreadProcessId.restype = w.DWORD
        self.u.GetWindowTextW.argtypes = [w.HWND, w.LPWSTR, ctypes.c_int]
        self.u.GetWindowTextW.restype = ctypes.c_int

    def mutex(self):
        handle = self.k.CreateMutexW(None, False, "Local\\HOTR_MV237_ProcessAudioSupervisor")
        if not handle:
            raise ctypes.WinError(ctypes.get_last_error())
        result = self.k.WaitForSingleObject(handle, 0)
        if result not in (0, 0x80):
            self.k.CloseHandle(handle)
            raise RuntimeError("An audio supervisor already owns the mutex")
        return handle

    def verify_window(self, process):
        process.verify()
        owner, text = w.DWORD(), ctypes.create_unicode_buffer(1024)
        if not self.u.IsWindow(HWND):
            raise RuntimeError("Exact game window closed")
        self.u.GetWindowThreadProcessId(HWND, ctypes.byref(owner))
        self.u.GetWindowTextW(HWND, text, len(text))
        if owner.value != GAME_PID or text.value != TITLE:
            raise RuntimeError("Exact game window owner/title changed")


class Process:
    def __init__(self, api, pid, expected_path=None):
        self.api, self.pid = api, int(pid)
        self.handle = api.k.OpenProcess(0x1000 | 0x100000, False, self.pid)
        if not self.handle:
            raise ctypes.WinError(ctypes.get_last_error())
        self.creation = self.creation_ticks()
        self.path = self.image()
        if expected_path and not same_path(self.path, expected_path):
            self.close()
            raise RuntimeError("Process executable mismatch")

    def code(self):
        value = w.DWORD()
        if not self.api.k.GetExitCodeProcess(self.handle, ctypes.byref(value)):
            raise ctypes.WinError(ctypes.get_last_error())
        return value.value

    def alive(self):
        return self.code() == 259

    def creation_ticks(self):
        values = [w.FILETIME() for _ in range(4)]
        if not self.api.k.GetProcessTimes(self.handle, *(ctypes.byref(x) for x in values)):
            raise ctypes.WinError(ctypes.get_last_error())
        return values[0].dwLowDateTime | values[0].dwHighDateTime << 32

    def created_utc(self):
        return dt.datetime(1601, 1, 1, tzinfo=dt.timezone.utc) + dt.timedelta(microseconds=self.creation // 10)

    def image(self):
        text, size = ctypes.create_unicode_buffer(32768), w.DWORD(32768)
        if not self.api.k.QueryFullProcessImageNameW(self.handle, 0, text, ctypes.byref(size)):
            raise ctypes.WinError(ctypes.get_last_error())
        return text.value

    def verify(self):
        if not self.alive() or self.creation_ticks() != self.creation or not same_path(self.image(), self.path):
            raise RuntimeError("Pinned process identity changed or exited")

    def close(self):
        if self.handle:
            self.api.k.CloseHandle(self.handle)
            self.handle = None


def check_ready(worker, document):
    if (document.get("status") != "recording" or document.get("pid") != GAME_PID or
        document.get("hwnd") != HWND or document.get("title") != TITLE or
        document.get("maximum_seconds") != MAX_SECONDS or
        not same_path(document.get("output", ""), worker["output"]) or
        not same_path(document.get("stop_file", ""), worker["stop"])):
        raise ValueError("Audio ready receipt does not match the exact target/paths")
    utc(document["started_utc"])
    return document


def validate_audio(receipt, expected_start=None):
    """Streaming retained-file integrity checks, never an audio/listening claim."""
    receipt = scoped(receipt)
    row = read(receipt)
    if (row.get("status") != "completed_capture" or row.get("error") or
        (row.get("hwnd"), row.get("pid"), row.get("title")) != (HWND, GAME_PID, TITLE)):
        raise ValueError("Audio worker has no successful exact-target final receipt")
    if expected_start and utc(row["process_start_utc"]) != utc(expected_start):
        raise ValueError("Final receipt game process start changed")
    output, timing = scoped(row["output"]), scoped(row["packet_timing_csv"])
    if not same_path(receipt, str(output) + ".json"):
        raise ValueError("Audio receipt/output binding mismatch")
    frames, packets = int(row["frames"]), int(row["packets"])
    if frames < 1 or packets < 1 or output.stat().st_size != row["bytes"]:
        raise ValueError("Audio file is empty or has an incorrect size")
    with wave.open(str(output), "rb") as wav:
        if ((wav.getnchannels(), wav.getsampwidth(), wav.getframerate(), wav.getnframes()) !=
            (2, 2, 44100, frames) or wav.getcomptype() != "NONE"):
            raise ValueError("Final WAV header/frame count mismatch")
    if output.stat().st_size != 44 + frames * 4:
        raise ValueError("Final PCM length mismatch")
    if digest(output) != row["sha256"] or digest(timing) != row["packet_timing_sha256"]:
        raise ValueError("Final WAV/packet CSV hash mismatch")
    total = count = silent = discontinuities = timestamps = 0
    last_elapsed, first_utc, last_utc = -1., None, None
    with timing.open(encoding="utf-8-sig", newline="") as stream:
        for item in csv.DictReader(stream):
            length, flags = int(item["frames"]), int(item["flags"])
            elapsed = float(item["host_elapsed_seconds"])
            if (int(item["packet_index"]) != count or int(item["frame_offset"]) != total or
                length < 1 or elapsed < last_elapsed):
                raise ValueError("Packet order/frame offsets/timing mismatch")
            if flags & 2:
                silent += length
            discontinuities += bool(flags & 1)
            timestamps += bool(flags & 4)
            first_utc = first_utc or item["host_utc"]
            last_utc, last_elapsed = item["host_utc"], elapsed
            utc(last_utc)
            total += length
            count += 1
    if (total, count, silent, discontinuities, timestamps) != (
        frames, packets, row["silent_frames"], row["discontinuities"], row["timestamp_errors"]):
        raise ValueError("Packet totals/flags disagree with the final receipt")
    return dict(receipt=str(receipt.relative_to(EVIDENCE)), output=str(output.relative_to(EVIDENCE)),
                status="validated_final", validated_utc=now().isoformat(),
                started_utc=row["started_utc"], ended_utc=row["ended_utc"],
                frames=frames, packets=packets, wav_bytes=row["bytes"],
                wav_sha256=row["sha256"], packet_csv=str(timing.relative_to(EVIDENCE)),
                packet_csv_sha256=row["packet_timing_sha256"], first_packet_host_utc=first_utc,
                last_packet_host_utc=last_utc, discontinuities=discontinuities,
                timestamp_errors=timestamps, stop_requested=row["stop_requested"],
                nonzero_samples_reported=row["nonzero_samples"],
                scope="WAV/CSV integrity and worker-reported samples; no audition/native timing or video coverage claim")


class StopRequested(Exception):
    pass


def handover(current, start, ready, overlap, stop, finalize, cancelled):
    """Order is intentional: preserve prior capture until replacement is ready."""
    if cancelled():
        raise StopRequested()
    replacement = start()
    ready(replacement)
    overlap(replacement, OVERLAP_SECONDS)
    if cancelled():
        raise StopRequested()
    stop(current, "rollover after replacement readiness and overlap")
    finalize(current)
    return replacement


class Supervisor:
    def __init__(self, adopt_base, adopt_pid):
        self.api, self.workers = Win(), []
        self.mutex = self.api.mutex()
        self.report = read(REPORT)
        self.expected_start = self.report["target"]["process_start_utc"]
        self.game = Process(self.api, GAME_PID)
        if Path(self.game.path).name.lower() != "crosvm.exe" or self.game.created_utc() != utc(self.expected_start):
            raise RuntimeError("Pinned crosvm process start/name mismatch")
        self.api.verify_window(self.game)
        if STOP.exists():
            raise StopRequested("Global supervisor stop already exists")
        self.binary = {"exe_sha256": digest(EXE), "assembly_sha256": digest(DLL),
                       "source_sha256": digest(SOURCE)}
        worker = paths(adopt_base)
        launch = read(worker["launcher"])
        if launch["worker_pid"] != int(adopt_pid):
            raise ValueError("Adopted worker PID differs from retained launcher")
        for key in self.binary:
            if launch.get(key) != self.binary[key]:
                raise ValueError("In-use audio binary/source hash differs from launcher")
        command = launch["command"]
        options = dict(zip(command[1::2], command[2::2]))
        if (len(command) != 15 or not same_path(command[0], EXE) or
            options.get("--hwnd") != str(HWND) or options.get("--pid") != str(GAME_PID) or
            options.get("--title") != TITLE or options.get("--seconds") != str(MAX_SECONDS)):
            raise ValueError("Adopted command differs from exact authorized capture")
        for option, key in [("--output", "output"), ("--stop-file", "stop"), ("--ready-file", "ready")]:
            if not same_path(options.get(option, ""), worker[key]):
                raise ValueError("Adopted command path mismatch")
        worker["pid"] = int(adopt_pid)
        worker["_process"] = Process(self.api, adopt_pid, EXE)
        ready = check_ready(worker, read(worker["ready"]))
        if abs((worker["_process"].created_utc() - utc(ready["started_utc"])).total_seconds()) > 30:
            raise ValueError("Adopted ready receipt is from a different worker lifetime")
        if Path(worker["stop"]).exists() or Path(worker["receipt"]).exists():
            raise ValueError("Adopted worker is already stopping/finalized")
        self.activate(worker, ready)
        self.workers.append(worker)
        self.current = worker
        self.status, self.failure = "starting", ""
        self.segments = {}
        self.state()

    def activate(self, worker, ready):
        worker["started_utc"] = ready["started_utc"]
        age = (now() - utc(ready["started_utc"])).total_seconds()
        if age < -5 or age > MAX_SECONDS:
            raise ValueError("Worker start time is outside its bounded lifetime")
        worker["_rotate_at"] = time.monotonic() + max(0, ROTATE_SECONDS - age)
        worker["rollover_due_utc"] = (utc(ready["started_utc"]) + dt.timedelta(seconds=ROTATE_SECONDS)).isoformat()
        worker["maximum_end_utc"] = (utc(ready["started_utc"]) + dt.timedelta(seconds=MAX_SECONDS)).isoformat()
        worker["process_creation_filetime"] = worker["_process"].creation

    def view(self, worker):
        return {key: value for key, value in worker.items() if not key.startswith("_")}

    def state(self):
        write(STATE, dict(schema_version=1, supervisor_pid=os.getpid(), status=self.status,
                         error=self.failure, heartbeat_utc=now().isoformat(),
                         global_stop_file=str(STOP.resolve()), target=self.report["target"],
                         current_worker=self.view(self.current),
                         workers=[self.view(x) for x in self.workers],
                         policy=dict(rollover_seconds=ROTATE_SECONDS, overlap_target_seconds=OVERLAP_SECONDS,
                                     maximum_worker_seconds=MAX_SECONDS, stop_poll_seconds=POLL_SECONDS,
                                     no_forced_kills=True), binary=self.binary))

    def guard(self):
        if STOP.exists():
            raise StopRequested()
        self.api.verify_window(self.game)
        for worker in self.workers:
            if not worker.get("finalized"):
                worker["_process"].verify()

    def report_update(self):
        self.report["reviewed_utc"] = now().isoformat()
        self.report["status"] = ("audio_supervision_error" if self.failure else
                                 "exact_process_audio_supervised_partial_coverage")
        self.report["supervisor"] = dict(pid=os.getpid(), state=str(STATE.relative_to(EVIDENCE)),
            global_stop_file=str(STOP.relative_to(EVIDENCE)), current_worker=self.view(self.current),
            binary=self.binary, rollover_seconds=ROTATE_SECONDS, overlap_target_seconds=OVERLAP_SECONDS,
            stop_poll_seconds=POLL_SECONDS, no_forced_kills=True,
            scope="Exact crosvm process tree only; separate host audio; no audition, microphone or whole-PC fallback")
        self.report["supervised_final_segments"] = sorted(self.segments.values(), key=lambda x: utc(x["started_utc"]))
        third = self.report.get("third_campaign_segment", {})
        for record in self.segments.values():
            if third.get("started_utc") and utc(third["started_utc"]) == utc(record["started_utc"]):
                third.update(status="Finalized and validated by supervisor",
                             final_receipt=record["receipt"], final_frames=record["frames"],
                             final_packets=record["packets"], final_hash=record["wav_sha256"])
        if third.get("started_utc") and "final_receipt" not in third:
            third["status"] = "Adopted by supervisor; current status is in supervisor/state"
        bounds = list(self.report["supervised_final_segments"])
        if not self.current.get("finalized"):
            bounds.append(dict(started_utc=self.current["started_utc"], ended_utc=None,
                               output=str(Path(self.current["output"]).relative_to(EVIDENCE)), status="provisional"))
        bounds.sort(key=lambda x: utc(x["started_utc"]))
        joins = []
        for left, right in zip(bounds, bounds[1:]):
            if left.get("ended_utc"):
                delta = (utc(right["started_utc"]) - utc(left["ended_utc"])).total_seconds()
                joins.append(dict(prior=left["output"], next=right["output"],
                                  receipt_bound_gap_seconds=max(0, delta),
                                  receipt_bound_overlap_seconds=max(0, -delta),
                                  scope="Audio-only receipt bounds, not a native/audible continuity or video gap measurement"))
        self.report["audio_segment_joins"] = joins
        write(REPORT, self.report)

    def history(self):
        retained = [record.get("receipt") for record in self.report.get("supervised_final_segments", [])]
        for key in ("campaign_companion", "campaign_rollover"):
            name = self.report.get(key, {}).get("final_receipt")
            if name:retained.append(name)
        seen = set()
        for name in retained:
            if not name:continue
            path = scoped(EVIDENCE / name)
            key = os.path.normcase(str(path))
            if key in seen:continue
            seen.add(key)
            record = validate_audio(path, self.expected_start)
            self.segments[record["receipt"]] = record
            event("historical_audio_validated", **record)
        self.report_update()

    def start_worker(self):
        self.guard()
        if any(digest(path) != self.binary[key] for path, key in (
            (EXE, "exe_sha256"), (DLL, "assembly_sha256"), (SOURCE, "source_sha256"))):
            raise RuntimeError("Pinned audio binary/source changed; no worker launched")
        worker = paths(AUDIO / (now().strftime("%Y%m%dT%H%M%S_%f") + "_Campaign"))
        if any(Path(value).exists() for key, value in worker.items() if key != "base"):
            raise FileExistsError("Fresh capture paths already exist")
        args = [str(EXE), "--hwnd", str(HWND), "--pid", str(GAME_PID), "--title", TITLE,
                "--seconds", str(MAX_SECONDS), "--output", worker["output"],
                "--stop-file", worker["stop"], "--ready-file", worker["ready"]]
        with open(worker["stdout"], "xb") as out, open(worker["stderr"], "xb") as err:
            process = subprocess.Popen(args, stdin=subprocess.DEVNULL, stdout=out, stderr=err,
                                       creationflags=HIDDEN, close_fds=True)
        worker["pid"] = process.pid
        worker["_popen"] = process
        self.workers.append(worker)  # Track an owned child even if a later identity query fails.
        worker["_process"] = Process(self.api, process.pid, EXE)
        write(worker["launcher"], dict(worker_pid=process.pid, command=args, **self.binary,
              stop_file=worker["stop"], ready_file=worker["ready"], receipt=worker["receipt"],
              supervisor_pid=os.getpid()))
        self.status = "replacement_starting"
        self.state()
        event("audio_worker_launched", worker=self.view(worker))
        return worker

    def wait_ready(self, worker):
        deadline = time.monotonic() + READY_TIMEOUT
        while time.monotonic() < deadline:
            self.guard()
            if Path(worker["ready"]).is_file():
                try:
                    value = read(worker["ready"])
                except json.JSONDecodeError:
                    time.sleep(.1)
                    continue
                self.activate(worker, check_ready(worker, value))
                event("replacement_ready", worker=self.view(worker))
                return
            time.sleep(.1)
        raise TimeoutError("Replacement audio activation did not become ready")

    def wait_overlap(self, worker, duration):
        self.status = "overlap"
        self.state()
        deadline = time.monotonic() + duration
        while time.monotonic() < deadline:
            self.guard()
            time.sleep(min(.1, max(0, deadline - time.monotonic())))

    def stop_worker(self, worker, reason):
        process = worker.get("_process")
        alive = process.alive() if process else worker["_popen"].poll() is None
        if worker.get("finalized") or not alive:
            return
        if process:
            process.verify()
        try:
            with open(worker["stop"], "x", encoding="utf-8") as stream:
                json.dump(dict(utc=now().isoformat(), reason=reason, supervisor_pid=os.getpid()), stream)
        except FileExistsError:
            pass
        worker["stop_reason"] = reason
        event("audio_stop_requested", pid=worker["pid"], stop_file=worker["stop"], reason=reason)

    def finalize(self, worker):
        deadline = time.monotonic() + FINALIZE_TIMEOUT
        process = worker.get("_process")
        alive = lambda: process.alive() if process else worker["_popen"].poll() is None
        while alive() and time.monotonic() < deadline:
            time.sleep(.1)
        if alive():
            raise TimeoutError("Audio stop not finalized; no forced kill: " + str(worker["pid"]))
        code = process.code() if process else worker["_popen"].poll()
        if code != 0:
            raise RuntimeError("Audio worker exited with an API/error status: " + str(worker["pid"]))
        record = validate_audio(worker["receipt"], self.expected_start)
        worker["finalized"] = True
        self.segments[record["receipt"]] = record
        event("audio_finalized", **record)

    def run(self):
        try:
            self.history()
            self.status = "recording"
            self.state()
            self.report_update()
            event("supervisor_ready", supervisor_pid=os.getpid(), worker=self.view(self.current))
            while True:
                self.guard()
                if time.monotonic() >= self.current["_rotate_at"]:
                    self.current = handover(self.current, self.start_worker, self.wait_ready,
                                            self.wait_overlap, self.stop_worker, self.finalize,
                                            STOP.exists)
                    self.status = "recording"
                    self.report_update()
                self.state()
                time.sleep(POLL_SECONDS)
        except StopRequested:
            self.status = "stopping"
        except Exception as error:
            self.failure = str(error)
            self.status = "error_stopping"
            event("supervisor_error", error=self.failure)
        finally:
            self.state()
            for worker in self.workers:
                if worker.get("finalized"):
                    continue
                try:
                    self.stop_worker(worker, "global stop or supervisor error")
                    self.finalize(worker)
                except Exception as error:
                    self.failure += "; " + str(error)
            self.status = "error" if self.failure else "stopped"
            self.report_update()
            self.report["supervisor"]["final_status"] = self.status
            self.report["supervisor"]["error"] = self.failure
            write(REPORT, self.report)
            self.state()
            event("supervisor_finished", status=self.status, error=self.failure)
            for worker in self.workers:
                if worker.get("_process"):
                    worker["_process"].close()
            self.game.close()
            self.api.k.ReleaseMutex(self.mutex)
            self.api.k.CloseHandle(self.mutex)
        return 1 if self.failure else 0


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=("start", "run", "stop", "status"))
    parser.add_argument("--adopt-base", type=Path)
    parser.add_argument("--adopt-pid", type=int)
    args = parser.parse_args()
    if args.command == "status":
        print(json.dumps(read(STATE)))
        return 0
    if args.command == "stop":
        try:
            with STOP.open("x", encoding="utf-8") as stream:
                json.dump(dict(utc=now().isoformat(), reason="operator global stop"), stream)
        except FileExistsError:
            pass
        print(json.dumps(dict(stop_file=str(STOP.resolve()), status="stop_requested",
                              note="Supervisor polls within5 seconds; graceful file finalization can take longer.")))
        return 0
    if not args.adopt_base or not args.adopt_pid:
        parser.error("Explicit --adopt-base and --adopt-pid required")
    if args.command == "run":
        return Supervisor(args.adopt_base, args.adopt_pid).run()
    if STOP.exists():
        raise RuntimeError("Global supervisor stop exists; refusing a new start")
    stamp = now().strftime("%Y%m%dT%H%M%S_%f")
    out, err = AUDIO / (stamp + "_Supervisor.stdout.txt"), AUDIO / (stamp + "_Supervisor.stderr.txt")
    command = [sys.executable, str(Path(__file__).resolve()), "run", "--adopt-base",
               str(scoped(args.adopt_base)), "--adopt-pid", str(args.adopt_pid)]
    with out.open("xb") as stdout, err.open("xb") as stderr:
        process = subprocess.Popen(command, stdin=subprocess.DEVNULL, stdout=stdout, stderr=stderr,
                                   creationflags=HIDDEN, close_fds=True)
    write(LAUNCHER, dict(supervisor_pid=process.pid, command=command, stdout=str(out),
                        stderr=str(err), global_stop_file=str(STOP.resolve()),
                        script_sha256=digest(Path(__file__))))
    deadline = time.monotonic() + 30
    while time.monotonic() < deadline and process.poll() is None:
        try:
            value = read(STATE)
            if value.get("supervisor_pid") == process.pid and value.get("status") == "recording":
                print(json.dumps(dict(supervisor_pid=process.pid, global_stop_file=str(STOP.resolve()),
                                      current_worker=value["current_worker"], state=str(STATE),
                                      launcher=str(LAUNCHER))))
                return 0
        except (FileNotFoundError, json.JSONDecodeError):
            pass
        time.sleep(.1)
    raise RuntimeError("Supervisor not ready; inspect launcher/state/stderr; no process was force-stopped")


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except Exception as error:
        print(json.dumps(dict(status="error", error=str(error))))
        raise SystemExit(1)
