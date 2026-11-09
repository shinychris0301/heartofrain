"""Offline WGC adapter guards; no window/device/input APIs are invoked."""
import csv
import datetime as dt
import importlib.util
import pathlib
import tempfile
import types
from unittest import mock

ROOT = pathlib.Path(__file__).resolve().parents[3]
spec = importlib.util.spec_from_file_location("wgc_adapter_under_test", pathlib.Path(__file__).with_name("windows_observe.py"))
m = importlib.util.module_from_spec(spec)
spec.loader.exec_module(m)


def run():
    checks = 0
    def rejected(call):
        nonlocal checks
        try:
            call()
        except (RuntimeError, ValueError, TypeError):
            checks += 1
            return
        raise AssertionError("Expected guarded rejection")

    with tempfile.TemporaryDirectory(dir=ROOT / ".verification-cache/MatchVillains237") as temp:
        m.OUT = pathlib.Path(temp)
        m.WGC_EXE = m.OUT / "WindowCapture.exe"
        m.WGC_EXE.write_bytes(b"isolated-executable")
        m.WGC_DLL = m.OUT / "WindowCapture.dll"
        m.WGC_DLL.write_bytes(b"isolated-assembly")
        target = types.SimpleNamespace(hwnd=71796, pid=10536, title="Match Villains - SloppyMartyr160", verify=lambda: (567, 934))
        rejected(lambda: m.configure_capture(target, "wgc"))
        m.configure_capture(target, "wgc", "2026-11-08T14:38:22.1918593Z")
        checks += 1
        sid = "20261108T225722_986788400"
        paths = m.wgc_paths(sid)
        data = dict(status="recording", hwnd=target.hwnd, expected_pid=target.pid, expected_title=target.title,
                    expected_process_start_utc=target.process_start, client_size=[567, 934], worker_pid=123,
                    helper_assembly_sha256=m.file_sha(m.WGC_DLL),
                    crop=dict(X=0, Y=0, Width=567, Height=934, FrameWidth=568, FrameHeight=935),
                    output=str(paths["output"]), timing_sidecar=str(paths["timing"]), stop_file=str(paths["stop"]))
        m.validate_wgc_binding(target, data, (567, 934), paths)
        checks += 1
        for field, value in [("hwnd", 1), ("expected_pid", 1), ("expected_title", "wrong"),
                             ("expected_process_start_utc", "2026-01-01T00:00:00Z"),
                             ("client_size", [1, 2]), ("helper_assembly_sha256", "wrong"),
                             ("output", str(m.OUT / "other.mkv"))]:
            bad = dict(data)
            bad[field] = value
            rejected(lambda bad=bad: m.validate_wgc_binding(target, bad, (567, 934), paths))
        bad = dict(data)
        bad["crop"] = dict(data["crop"], X=2)
        rejected(lambda: m.validate_wgc_binding(target, bad, (567, 934), paths))

        def progress(index2=3, qpc2=2.0, age=0.0, old=False, partial=False):
            stamp = (dt.datetime.now(dt.timezone.utc) - dt.timedelta(seconds=30 if old else 0)).isoformat()
            lines = ["sample_index,capture_start_monotonic,capture_end_monotonic,capture_end_utc,capture_start_elapsed_seconds,capture_end_elapsed_seconds,pipe_written_elapsed_seconds,encoded_time_seconds,wgc_qpc_seconds,wgc_age_seconds",
                     f"2,0,1,{stamp},0,1,1,0,1,{age}", f"{index2},1,2,{stamp},1,2,2,.1,{qpc2},{age}"]
            paths["timing"].write_text("\n".join(lines) + "\n" + ("4,partial" if partial else ""))
        progress(partial=True)
        assert m.read_wgc_progress(paths["timing"])["sample_index"] == 3
        checks += 1
        for kwargs in [dict(old=True), dict(index2=5), dict(qpc2=1.0), dict(age=3.0)]:
            progress(**kwargs)
            rejected(lambda: m.read_wgc_progress(paths["timing"]))
        progress()
        paths["output"].write_bytes(b"isolated-mkv")
        paths["ready"].write_text(__import__("json").dumps(data))
        state = dict(session=sid, status="recording", hwnd=target.hwnd, expected_pid=target.pid, expected_title=target.title,
                     recording_backend=m.WGC_BACKEND, client_size=[567, 934], frames_reported=True,
                     native_ready_receipt=paths["ready"].name, native_ready_sha256=m.file_sha(paths["ready"]), native_worker_pid=123)
        m.state_path(target).write_text(__import__("json").dumps(state))
        with mock.patch.object(m, "wgc_worker_alive", return_value=True):
            assert m.active_recording_receipt(target, (567, 934)) == sid
            checks += 1
            paths["stop"].write_text("stop")
            rejected(lambda: m.active_recording_receipt(target, (567, 934)))
            paths["stop"].unlink()
        with mock.patch.object(m, "wgc_worker_alive", return_value=False):
            rejected(lambda: m.active_recording_receipt(target, (567, 934)))
        with mock.patch.object(m, "background_only_enabled", return_value=True):
            old = types.SimpleNamespace(capture_backend="printwindow")
            rejected(lambda: m.interact(old, "click", [1, 1], "guard", 0, "post-child"))
        with mock.patch.object(m.subprocess, "run", return_value=types.SimpleNamespace(returncode=1)):
            rejected(lambda: m.capture_wgc(target, "no_fallback"))
    print(f"PASS: {checks} isolated WGC guard assertions; no window/device/input APIs")


if __name__ == "__main__":
    run()

