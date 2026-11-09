"""Read-only Windows identity checks for an explicitly bound BlueStacks epoch.

Importing this module does not query Windows or Android. No focus/input APIs are used.
"""
from __future__ import annotations

import ctypes as ct
from ctypes import wintypes as wt
from dataclasses import dataclass
import json
import ntpath
from pathlib import Path, PureWindowsPath
import re
import socket
import struct


def process_identity(pid):
    kernel = ct.WinDLL("kernel32", use_last_error=True)
    kernel.OpenProcess.argtypes = [wt.DWORD, wt.BOOL, wt.DWORD]
    kernel.OpenProcess.restype = wt.HANDLE
    kernel.QueryFullProcessImageNameW.argtypes = [wt.HANDLE, wt.DWORD, wt.LPWSTR, ct.POINTER(wt.DWORD)]
    kernel.QueryFullProcessImageNameW.restype = wt.BOOL
    kernel.GetProcessTimes.argtypes = [wt.HANDLE] + [ct.POINTER(wt.FILETIME)] * 4
    kernel.GetProcessTimes.restype = wt.BOOL
    kernel.CloseHandle.argtypes = [wt.HANDLE]
    handle = kernel.OpenProcess(0x1000, False, pid)  # PROCESS_QUERY_LIMITED_INFORMATION
    if not handle:
        raise RuntimeError("Cannot inspect the explicitly bound BlueStacks process")
    try:
        image = ct.create_unicode_buffer(32768)
        size = wt.DWORD(len(image))
        times = [wt.FILETIME() for _ in range(4)]
        if not kernel.QueryFullProcessImageNameW(handle, 0, image, ct.byref(size)):
            raise RuntimeError("Cannot read the BlueStacks process image")
        if not kernel.GetProcessTimes(handle, *[ct.byref(value) for value in times]):
            raise RuntimeError("Cannot read the BlueStacks process creation time")
        created = (times[0].dwHighDateTime << 32) | times[0].dwLowDateTime
        return {"image": image.value, "creation_filetime": created}
    finally:
        kernel.CloseHandle(handle)


def listener_owners(port):
    """Return owners of exact IPv4 loopback listeners, without shelling out."""
    class TcpRow(ct.Structure):
        _fields_ = [(name, wt.DWORD) for name in
                    ("state", "local_address", "local_port", "remote_address", "remote_port", "pid")]

    api = ct.WinDLL("iphlpapi", use_last_error=True).GetExtendedTcpTable
    api.argtypes = [ct.c_void_p, ct.POINTER(wt.DWORD), wt.BOOL, wt.ULONG, wt.ULONG, wt.ULONG]
    api.restype = wt.DWORD
    size = wt.DWORD()
    code = api(None, ct.byref(size), False, 2, 5, 0)  # AF_INET, TCP_TABLE_OWNER_PID_ALL
    if code not in (0, 122):
        raise RuntimeError("Cannot inspect the local ADB listener")
    for _ in range(4):
        buffer = ct.create_string_buffer(size.value)
        code = api(buffer, ct.byref(size), False, 2, 5, 0)
        if code == 122:
            continue
        if code:
            raise RuntimeError("Cannot inspect the local ADB listener")
        count = wt.DWORD.from_buffer_copy(buffer.raw[:4]).value
        if 4 + count * ct.sizeof(TcpRow) > len(buffer):
            raise RuntimeError("Invalid local TCP table")
        owners = []
        for index in range(count):
            row = TcpRow.from_buffer_copy(buffer.raw, 4 + index * ct.sizeof(TcpRow))
            address = socket.inet_ntoa(struct.pack("<I", row.local_address))
            if row.state == 2 and address == "127.0.0.1" and socket.ntohs(row.local_port & 0xffff) == port:
                owners.append(row.pid)
        return owners
    raise RuntimeError("Local TCP table changed repeatedly; no target accepted")


@dataclass(frozen=True)
class BlueStacksTarget:
    serial: str
    host_pid: int
    host_image: str
    host_creation_filetime: int
    boot_id: str
    hold_file: Path

    def __post_init__(self):
        match = re.fullmatch(r"127\.0\.0\.1:([1-9][0-9]{0,4})", self.serial)
        if not match or not 1 <= int(match[1]) <= 65535:
            raise ValueError("BlueStacks requires an explicit 127.0.0.1:port serial")
        image = PureWindowsPath(self.host_image)
        if not image.is_absolute() or image.name.lower() != "hd-player.exe":
            raise ValueError("BlueStacks requires the absolute expected HD-Player.exe image")
        if type(self.host_pid) is not int or self.host_pid <= 0:
            raise ValueError("BlueStacks requires a positive explicit host PID")
        if type(self.host_creation_filetime) is not int or self.host_creation_filetime <= 0:
            raise ValueError("BlueStacks requires an exact positive process creation FILETIME")
        if not re.fullmatch(r"[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}", self.boot_id):
            raise ValueError("BlueStacks requires an explicit canonical guest boot UUID")

    def record(self):
        return {"kind": "bluestacks", "serial": self.serial, "host_pid": self.host_pid,
                "host_image": self.host_image, "host_creation_filetime": self.host_creation_filetime,
                "boot_id": self.boot_id}

    def require_released(self):
        try:
            hold = json.loads(self.hold_file.read_text(encoding="utf-8-sig"))
        except (OSError, ValueError):
            raise RuntimeError("BlueStacks private-authentication hold is missing or invalid") from None
        if (not isinstance(hold, dict) or hold.get("state") != "RELEASED" or hold.get("target_serial") != self.serial
                or hold.get("boot_id") != self.boot_id or hold.get("host_pid") != self.host_pid
                or hold.get("guest_capture_allowed") is not True or hold.get("guest_input_allowed") is not True):
            raise RuntimeError("BlueStacks private-authentication hold blocks guest access")

    def verify(self, raw_adb, *, cleanup=False):
        # A hold blocks even guest metadata probes. Only owned-recorder shutdown may bypass it.
        if not cleanup:
            self.require_released()
        actual = process_identity(self.host_pid)
        if (ntpath.normcase(ntpath.normpath(actual["image"])) != ntpath.normcase(ntpath.normpath(self.host_image))
                or actual["creation_filetime"] != self.host_creation_filetime):
            raise RuntimeError("Bound BlueStacks process identity changed; explicit revalidation required")
        if listener_owners(int(self.serial.rsplit(":", 1)[1])) != [self.host_pid]:
            raise RuntimeError("ADB listener does not uniquely belong to the bound BlueStacks process")
        if raw_adb("get-state", timeout=3).strip() != b"device":
            raise RuntimeError("Bound BlueStacks ADB transport is not ready")
        if raw_adb("shell", "cat", "/proc/sys/kernel/random/boot_id", timeout=3).decode().strip() != self.boot_id:
            raise RuntimeError("Bound BlueStacks guest boot changed; explicit revalidation required")
