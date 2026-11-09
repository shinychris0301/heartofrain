"""Offline policy for a proposed separate BlueStacks process-audio companion.

No audio, guest/ADB, screenshot, window or process queries occur in this module.
The caller supplies host metadata and recorder/auth JSON; tests use fake data.
"""
from __future__ import annotations

from dataclasses import dataclass
import datetime as dt
import ntpath
from pathlib import Path
import re

from bluestacks_target import BlueStacksTarget


def utc(value):
    parsed = dt.datetime.fromisoformat(value.replace("Z", "+00:00"))
    if parsed.tzinfo is None:
        raise ValueError("Audio policy requires timezone-aware host timestamps")
    return parsed


@dataclass(frozen=True)
class AudioBinding:
    serial: str
    host_pid: int
    host_image: str
    host_creation_filetime: int
    boot_id: str
    video_session: str
    video_worker_pid: int
    native_recording_pid: int

    def __post_init__(self):
        self.target()  # Configuration validation only; never verify()/guest calls.
        if not re.fullmatch(r"\d{8}T\d{6}_\d{9}", self.video_session):
            raise ValueError("Explicit canonical native video session required")
        if any(type(v) is not int or v <= 0 for v in (self.video_worker_pid, self.native_recording_pid)):
            raise ValueError("Explicit positive video worker/native PIDs required")

    def target(self):
        return BlueStacksTarget(self.serial, self.host_pid, self.host_image,
                               self.host_creation_filetime, self.boot_id, Path("unused-offline-hold"))


def validate_gate(binding, state, hold, actual_host, listener_pids, now, *, required_headroom=0.5):
    """Fail closed on metadata/lease loss; does not independently query guest focus.

    Recorder health is an attestation from observe.py's existing target/focus/
    owned-native-process checks. A short poll is not an atomic privacy guarantee.
    """
    if now.tzinfo is None or not 0.5 <= required_headroom <= 170:
        raise ValueError("Invalid policy clock/headroom")
    if (not isinstance(hold, dict) or hold.get("state") != "RELEASED"
            or hold.get("target_serial") != binding.serial or hold.get("boot_id") != binding.boot_id
            or hold.get("host_pid") != binding.host_pid
            or hold.get("guest_capture_allowed") is not True or hold.get("guest_input_allowed") is not True):
        raise ValueError("Private authentication/guest-access hold blocks audio")
    if (ntpath.normcase(ntpath.normpath(actual_host.get("image", ""))) !=
            ntpath.normcase(ntpath.normpath(binding.host_image))
            or actual_host.get("creation_filetime") != binding.host_creation_filetime
            or listener_pids != [binding.host_pid]):
        raise ValueError("Exact HD-Player host/listener identity changed")
    if not isinstance(state, dict) or state.get("bluestacks_target") != binding.target().record():
        raise ValueError("Video state belongs to a different host/guest epoch")
    if (state.get("session") != binding.video_session or state.get("host_pid") != binding.video_worker_pid
            or state.get("native_pid") != binding.native_recording_pid
            or state.get("status") != "recording" or state.get("native_ready") is not True
            or state.get("allow_store_capture") is not False):
        raise ValueError("Exact game video source is not live")
    segments, pending = state.get("segments"), state.get("pending")
    if not isinstance(segments, list) or not isinstance(pending, dict):
        raise ValueError("Native video pending segment is unavailable")
    name = f"MV237_{binding.video_session}_{len(segments)+1:04d}.mp4"
    if pending != {"remote": "/sdcard/Download/" + name, "file": "Video/" + name}:
        raise ValueError("Native recording pending path differs")
    age = (now - utc(state["health_utc"])).total_seconds()
    elapsed = (now - utc(state["segment_launch_utc"])).total_seconds()
    if not -0.1 <= age <= 3.0:
        raise ValueError("Game-video focus/epoch health is stale or future-dated")
    if not 0 <= elapsed <= 170 - required_headroom:
        raise ValueError("Native video lacks required audio headroom")
    return {"video_session": binding.video_session, "native_recording_pid": binding.native_recording_pid,
            "health_age_seconds": age, "native_cap_headroom_seconds": 170-elapsed,
            "scope": "Supplied host/process metadata and native-recorder health lease only; no direct guest/focus/audio validation"}
