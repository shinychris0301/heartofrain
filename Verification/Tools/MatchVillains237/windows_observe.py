"""Explicit-window Windows host observation; this is not ADB/device capture.

Requires a confirmed HWND, exact owner PID and exact title. No desktop capture,
window activation, typing, login automation or installation actions. Optional
SendInput uses foreground/owner/client-point/occlusion guards for ordinary mouse input.
Recording feeds verified PrintWindow BGRA frames to FFmpeg rawvideo; no desktop source.
Rawvideo: https://ffmpeg.org/ffmpeg-formats.html#rawvideo
SendInput: https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-sendinput
"""
from __future__ import annotations

import argparse
from contextlib import contextmanager
import csv
import ctypes as ct
from ctypes import wintypes as wt
import datetime as dt
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess
import sys
import time
import zlib
import uuid

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "Verification/Evidence/MatchVillains237/Windows"
BACKGROUND_POLICY = ROOT / "Verification/Evidence/MatchVillains237/Setup/BackgroundOnlyInput.json"
HIDDEN = getattr(subprocess, "CREATE_NO_WINDOW", 0)
WGC_EXE = ROOT / ".verification-cache/MatchVillains237/WindowCapture/WindowCapture.exe"
WGC_DLL = WGC_EXE.with_suffix(".dll")
WGC_BACKEND = "Windows Graphics Capture BGRA piped to FFmpeg rawvideo"
PRINTWINDOW_BACKEND = "PrintWindow BGRA piped to FFmpeg rawvideo"
WM_MOUSEMOVE, WM_LBUTTONDOWN, WM_LBUTTONUP = 0x200, 0x201, 0x202
MOUSE_MOVE_ABSOLUTE = 0x0001 | 0x8000 | 0x4000
MOUSE_LEFTDOWN, MOUSE_LEFTUP = 0x0002, 0x0004


def background_only_enabled():
    if not BACKGROUND_POLICY.exists():
        return False
    try:
        policy=json.loads(BACKGROUND_POLICY.read_text(encoding="utf-8-sig"))
        if type(policy.get("enabled")) is not bool:
            raise ValueError("enabled must be boolean")
        return policy["enabled"]
    except Exception as error:
        raise RuntimeError("Input preference is unreadable; input blocked: "+str(BACKGROUND_POLICY)) from error


def ensure_input_method_allowed(method):
    if background_only_enabled() and method!="post-child":
        raise RuntimeError("BackgroundOnlyInput.json blocks global/legacy input; use explicit post-child, no foreground fallback")


def configure_capture(target, capture_backend="printwindow", process_start=None):
    if capture_backend not in ("printwindow", "wgc"):
        raise ValueError("An explicit known capture backend is required")
    if capture_backend == "wgc":
        if not process_start or dt.datetime.fromisoformat(process_start.replace("Z", "+00:00")).utcoffset() is None:
            raise ValueError("WGC requires explicit timezone-qualified --process-start")
        if not WGC_EXE.is_file() or not WGC_DLL.is_file():
            raise RuntimeError("Released exact-window WGC companion is missing; no fallback")
    target.capture_backend, target.process_start = capture_backend, process_start
    return target


def file_sha(path):
    with Path(path).open("rb") as handle:
        return hashlib.file_digest(handle, "sha256").hexdigest()


def same_utc(left, right):
    try:
        # Native DateTime retains seven decimal places; Python compares UTC instants to microseconds.
        return dt.datetime.fromisoformat(left.replace("Z", "+00:00")) == dt.datetime.fromisoformat(right.replace("Z", "+00:00"))
    except (AttributeError, TypeError, ValueError):
        return False


def wgc_paths(session):
    if not re.fullmatch(r"\d{8}T\d{6}_\d{9}", session):
        raise ValueError("Canonical WGC session ID required")
    return {"output": OUT / (session + ".mkv"), "timing": OUT / (session + "_frames.csv"),
            "ready": OUT / ("WGCReady_" + session + ".json"),
            "receipt": OUT / ("WGCNativeSession_" + session + ".json"),
            "stop": OUT / ("StopVideo_" + session)}


def validate_wgc_binding(target, data, expected_size, paths=None):
    if ((data.get("hwnd"), data.get("expected_pid"), data.get("expected_title")) != (target.hwnd, target.pid, target.title)
        or not same_utc(data.get("expected_process_start_utc"), getattr(target, "process_start", None))
        or data.get("client_size") != list(expected_size)
        or data.get("helper_assembly_sha256") != file_sha(WGC_DLL)):
        raise RuntimeError("WGC exact owner/start/client/helper binding failed")
    crop = data.get("crop", {})
    if (crop.get("Width"), crop.get("Height")) != tuple(expected_size) or any(type(crop.get(k)) is not int for k in ("X", "Y", "Width", "Height", "FrameWidth", "FrameHeight")):
        raise RuntimeError("WGC native crop is missing or mismatched")
    if min(crop["X"], crop["Y"]) < 0 or crop["X"] + crop["Width"] > crop["FrameWidth"] or crop["Y"] + crop["Height"] > crop["FrameHeight"]:
        raise RuntimeError("WGC client crop leaves verified surface")
    if paths is not None:
        for key, field in (("output", "output"), ("timing", "timing_sidecar"), ("stop", "stop_file")):
            if os.path.normcase(os.path.abspath(data.get(field, ""))) != os.path.normcase(str(paths[key].resolve())):
                raise RuntimeError("WGC explicit source/control path changed")


def read_wgc_progress(path):
    # Open/read the handle. Directory size/mtime may lag while the native writer remains open.
    with Path(path).open("rb") as handle:
        handle.seek(0, 2); size = handle.tell(); handle.seek(max(0, size - 16384))
        raw = handle.read()
    complete = raw[:raw.rfind(b"\n") + 1].decode("utf-8-sig").splitlines()
    rows = [next(csv.reader([line])) for line in complete if line and not line.startswith("sample_index")]
    if len(rows) < 2:
        raise RuntimeError("WGC has insufficient flushed timing progress")
    # When the tail begins inside a row, only validate the two final complete records.
    before, last = rows[-2:]
    if len(before) != 10 or len(last) != 10 or int(last[0]) != int(before[0]) + 1 or float(last[8]) <= float(before[8]):
        raise RuntimeError("WGC live sample index/QPC did not advance")
    elapsed = (dt.datetime.now(dt.timezone.utc) - dt.datetime.fromisoformat(last[3])).total_seconds()
    if not -2 <= elapsed <= 8 or not -.1 <= float(last[9]) <= 2 or int(last[0]) < 2:
        raise RuntimeError("WGC actual timing progress is stale/invalid")
    return {"sample_index": int(last[0]), "wgc_qpc_seconds": float(last[8]), "capture_end_utc": last[3],
            "capture_age_seconds": elapsed, "capture_end_elapsed_seconds": float(last[5])}


def wgc_worker_alive(pid):
    if type(pid) is not int or pid<=0:return False
    kernel=ct.WinDLL("kernel32",use_last_error=True)
    kernel.OpenProcess.argtypes=[wt.DWORD,wt.BOOL,wt.DWORD];kernel.OpenProcess.restype=wt.HANDLE
    kernel.GetExitCodeProcess.argtypes=[wt.HANDLE,ct.POINTER(wt.DWORD)];kernel.GetExitCodeProcess.restype=wt.BOOL
    kernel.QueryFullProcessImageNameW.argtypes=[wt.HANDLE,wt.DWORD,wt.LPWSTR,ct.POINTER(wt.DWORD)];kernel.QueryFullProcessImageNameW.restype=wt.BOOL
    kernel.CloseHandle.argtypes=[wt.HANDLE];kernel.CloseHandle.restype=wt.BOOL
    handle=kernel.OpenProcess(0x1000,False,pid)  # Query only, never terminate/write/input privileges.
    if not handle:return False
    try:
        code=wt.DWORD();length=wt.DWORD(32768);name=ct.create_unicode_buffer(length.value)
        return bool(kernel.GetExitCodeProcess(handle,ct.byref(code)) and code.value==259 and
                    kernel.QueryFullProcessImageNameW(handle,0,name,ct.byref(length)) and
                    os.path.normcase(name.value)==os.path.normcase(str(WGC_EXE.resolve())))
    finally:kernel.CloseHandle(handle)


def active_recording_receipt(target,expected_size,session=None):
    path=state_path(target)
    state=json.loads(path.read_text(encoding="utf-8-sig")) if path.is_file() else {}
    if (state.get("status")!="recording" or
        (state.get("hwnd"),state.get("expected_pid"),state.get("expected_title"))!=(target.hwnd,target.pid,target.title) or
        state.get("recording_backend")!=(WGC_BACKEND if getattr(target,"capture_backend","printwindow")=="wgc" else PRINTWINDOW_BACKEND) or
        state.get("client_size")!=list(expected_size) or state.get("frames_reported") is not True):
        raise RuntimeError("Exact target/size has no active selected-backend recording receipt")
    sid=state.get("session","")
    if not re.fullmatch(r"\d{8}T\d{6}_\d{9}",sid) or session is not None and sid!=session:
        raise RuntimeError("Recording session missing or changed")
    if getattr(target,"capture_backend","printwindow")=="wgc":
        paths=wgc_paths(sid)
        if paths["stop"].exists() or paths["receipt"].exists() or not paths["output"].is_file():
            raise RuntimeError("Selected WGC recording has stopped/finalized")
        native=json.loads(paths["ready"].read_text(encoding="utf-8"))
        validate_wgc_binding(target,native,expected_size,paths)
        if state.get("native_worker_pid")!=native.get("worker_pid") or not wgc_worker_alive(native.get("worker_pid")):
            raise RuntimeError("Selected exact WGC recorder process is no longer alive")
        if state.get("native_ready_receipt")!=paths["ready"].name or state.get("native_ready_sha256")!=file_sha(paths["ready"]):
            raise RuntimeError("Selected WGC ready receipt changed")
        progress=read_wgc_progress(paths["timing"])
        previous=getattr(target,"_wgc_last_progress",None)
        if previous and previous[0]==sid and progress["sample_index"]<previous[1]:
            raise RuntimeError("Selected WGC progress regressed")
        target._wgc_last_progress=(sid,progress["sample_index"])
        return sid
    progress=OUT/(sid+"_progress.txt")
    if ((OUT/("StopVideo_"+sid)).exists() or not progress.is_file() or time.time()-progress.stat().st_mtime>8 or
        not any(int(n)>0 for n in re.findall(r"(?m)^frame=(\d+)$",progress.read_text(errors="replace"))) or
        state.get("file")!=sid+".mkv" or not (OUT/(sid+".mkv")).is_file()):
        raise RuntimeError("Recording is stopped/stale or output identity changed")
    return sid


def utc():
    return dt.datetime.now(dt.timezone.utc).isoformat()


def unique():
    return dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%S") + "_" + str(time.time_ns())[-9:]


def log(target, data):
    OUT.mkdir(parents=True, exist_ok=True)
    raw = (json.dumps({"utc": utc(), "capture_kind": "Windows host per-window capture; not ADB",
                       "hwnd": target.hwnd, "expected_pid": target.pid, "expected_title": target.title,
                       **data}, ensure_ascii=False) + "\n").encode()
    fd = os.open(str(OUT / "Actions.jsonl"), os.O_WRONLY | os.O_CREAT | os.O_APPEND, 0o666)
    try:
        os.write(fd, raw)
    finally:
        os.close(fd)


class BITMAPINFOHEADER(ct.Structure):
    _fields_ = [("biSize", wt.DWORD), ("biWidth", wt.LONG), ("biHeight", wt.LONG),
                ("biPlanes", wt.WORD), ("biBitCount", wt.WORD), ("biCompression", wt.DWORD),
                ("biSizeImage", wt.DWORD), ("biXPelsPerMeter", wt.LONG), ("biYPelsPerMeter", wt.LONG),
                ("biClrUsed", wt.DWORD), ("biClrImportant", wt.DWORD)]


class BITMAPINFO(ct.Structure):
    _fields_ = [("bmiHeader", BITMAPINFOHEADER), ("bmiColors", wt.DWORD * 1)]


class MOUSEINPUT(ct.Structure):
    _fields_ = [("dx", wt.LONG), ("dy", wt.LONG), ("mouseData", wt.DWORD), ("dwFlags", wt.DWORD),
                ("time", wt.DWORD), ("dwExtraInfo", ct.c_size_t)]


class INPUTUNION(ct.Union):
    _fields_ = [("mi", MOUSEINPUT)]


class INPUT(ct.Structure):
    _fields_ = [("type", wt.DWORD), ("data", INPUTUNION)]


class MouseDispatchError(RuntimeError):
    def __init__(self, accepted, expected, button_may_be_down):
        super().__init__(f"SendInput accepted {accepted}/{expected} mouse events; outcome requires observation")
        self.button_may_be_down = button_may_be_down


def absolute_point(x, y, bounds):
    left, top, width, height = bounds
    if width < 2 or height < 2 or not (left <= x < left + width and top <= y < top + height):
        raise ValueError("Confirmed client point falls outside the virtual screen")
    return round((x - left) * 65535 / (width - 1)), round((y - top) * 65535 / (height - 1))


class WindowsAPI:
    def __init__(self):
        self.u = ct.WinDLL("user32", use_last_error=True)
        self.g = ct.WinDLL("gdi32", use_last_error=True)
        signatures = [
            (self.u, "IsWindow", [wt.HWND], wt.BOOL),
            (self.u, "IsWindowVisible", [wt.HWND], wt.BOOL),
            (self.u, "IsIconic", [wt.HWND], wt.BOOL),
            (self.u, "GetWindowThreadProcessId", [wt.HWND, ct.POINTER(wt.DWORD)], wt.DWORD),
            (self.u, "GetWindowTextLengthW", [wt.HWND], ct.c_int),
            (self.u, "GetWindowTextW", [wt.HWND, wt.LPWSTR, ct.c_int], ct.c_int),
            (self.u, "GetClientRect", [wt.HWND, ct.POINTER(wt.RECT)], wt.BOOL),
            (self.u, "GetForegroundWindow", [], wt.HWND),
            (self.u, "GetDC", [wt.HWND], wt.HDC),
            (self.u, "ReleaseDC", [wt.HWND, wt.HDC], ct.c_int),
            (self.u, "PrintWindow", [wt.HWND, wt.HDC, wt.UINT], wt.BOOL),
            (self.u, "PostMessageW", [wt.HWND, wt.UINT, wt.WPARAM, wt.LPARAM], wt.BOOL),
            (self.u, "ClientToScreen", [wt.HWND, ct.POINTER(wt.POINT)], wt.BOOL),
            (self.u, "MapWindowPoints", [wt.HWND, wt.HWND, ct.POINTER(wt.POINT), wt.UINT], ct.c_int),
            (self.u, "WindowFromPoint", [wt.POINT], wt.HWND),
            (self.u, "GetAncestor", [wt.HWND, wt.UINT], wt.HWND),
            (self.u, "IsChild", [wt.HWND, wt.HWND], wt.BOOL),
            (self.u, "GetClassNameW", [wt.HWND, wt.LPWSTR, ct.c_int], ct.c_int),
            (self.u, "GetSystemMetrics", [ct.c_int], ct.c_int),
            (self.u, "SendInput", [wt.UINT, ct.POINTER(INPUT), ct.c_int], wt.UINT),
            (self.g, "CreateCompatibleDC", [wt.HDC], wt.HDC),
            (self.g, "DeleteDC", [wt.HDC], wt.BOOL),
            (self.g, "DeleteObject", [wt.HANDLE], wt.BOOL),
            (self.g, "SelectObject", [wt.HDC, wt.HANDLE], wt.HANDLE),
            (self.g, "CreateDIBSection", [wt.HDC, ct.POINTER(BITMAPINFO), wt.UINT,
                                          ct.POINTER(ct.c_void_p), wt.HANDLE, wt.DWORD], wt.HANDLE),
        ]
        for library, name, args, result in signatures:
            function = getattr(library, name)
            function.argtypes, function.restype = args, result
        # Process-local DPI context; no window is activated, resized or moved.
        if hasattr(self.u, "SetProcessDpiAwarenessContext"):
            self.u.SetProcessDpiAwarenessContext.argtypes = [ct.c_void_p]
            self.u.SetProcessDpiAwarenessContext.restype = wt.BOOL
            self.u.SetProcessDpiAwarenessContext(ct.c_void_p(-4))

    def identity(self, hwnd):
        if not self.u.IsWindow(hwnd):
            raise RuntimeError("Explicit window no longer exists")
        pid = wt.DWORD()
        self.u.GetWindowThreadProcessId(hwnd, ct.byref(pid))
        title = ct.create_unicode_buffer(self.u.GetWindowTextLengthW(hwnd) + 1)
        self.u.GetWindowTextW(hwnd, title, len(title))
        return pid.value, title.value

    def visible(self, hwnd):
        return bool(self.u.IsWindowVisible(hwnd)) and not self.u.IsIconic(hwnd)

    def foreground(self):
        return self.u.GetForegroundWindow()

    def owner_pid(self,hwnd):
        pid=wt.DWORD()
        if hwnd:self.u.GetWindowThreadProcessId(hwnd,ct.byref(pid))
        return pid.value

    def map_point(self,source,destination,x,y):
        point=wt.POINT(x,y)
        ct.set_last_error(0)
        result=self.u.MapWindowPoints(source,destination,ct.byref(point),1)
        if result==0 and ct.get_last_error()!=0:
            raise RuntimeError("Cannot map parent/render-child client point")
        return point.x,point.y

    def class_name(self,hwnd):
        value=ct.create_unicode_buffer(256)
        if not self.u.GetClassNameW(hwnd,value,len(value)):
            raise RuntimeError("Cannot read render-child class")
        return value.value

    def root(self,hwnd):
        return int(self.u.GetAncestor(hwnd,2) or 0)

    def is_child(self,parent,child):
        return bool(self.u.IsChild(parent,child))

    def descendants(self,parent):
        found=[]
        callback_type=ct.WINFUNCTYPE(wt.BOOL,wt.HWND,wt.LPARAM)
        callback=callback_type(lambda hwnd,param:found.append(int(hwnd)) or True)
        self.u.EnumChildWindows.argtypes=[wt.HWND,callback_type,wt.LPARAM]
        self.u.EnumChildWindows.restype=wt.BOOL
        self.u.EnumChildWindows(parent,callback,0)
        return found

    def size(self, hwnd):
        rect = wt.RECT()
        if not self.u.GetClientRect(hwnd, ct.byref(rect)):
            raise RuntimeError("Cannot read confirmed window client bounds")
        return rect.right - rect.left, rect.bottom - rect.top

    def pixels(self, hwnd, width, height):
        source = self.u.GetDC(hwnd)
        memory = bitmap = old = None
        try:
            if not source:
                raise RuntimeError("Cannot obtain confirmed window device context")
            memory = self.g.CreateCompatibleDC(source)
            if not memory:
                raise RuntimeError("Cannot create window capture buffer")
            info = BITMAPINFO()
            info.bmiHeader = BITMAPINFOHEADER(ct.sizeof(BITMAPINFOHEADER), width, -height,
                                             1, 32, 0, width * height * 4, 0, 0, 0, 0)
            bits = ct.c_void_p()
            bitmap = self.g.CreateDIBSection(source, ct.byref(info), 0, ct.byref(bits), None, 0)
            if not bitmap or not bits:
                raise RuntimeError("Cannot allocate confirmed window bitmap")
            old = self.g.SelectObject(memory, bitmap)
            ct.memset(bits, 0, width * height * 4)
            if not self.u.PrintWindow(hwnd, memory, 3):  # PW_CLIENTONLY | PW_RENDERFULLCONTENT
                raise RuntimeError("PrintWindow failed; no desktop fallback is permitted")
            return ct.string_at(bits, width * height * 4)
        finally:
            if old and memory:
                self.g.SelectObject(memory, old)
            if bitmap:
                self.g.DeleteObject(bitmap)
            if memory:
                self.g.DeleteDC(memory)
            if source:
                self.u.ReleaseDC(hwnd, source)

    def post(self, hwnd, message, x, y, held=False):
        if not self.u.PostMessageW(hwnd, message, 1 if held else 0, (y << 16) | x):
            raise RuntimeError("Window-local input message was rejected")

    def client_to_screen(self, hwnd, x, y):
        point = wt.POINT(x, y)
        if not self.u.ClientToScreen(hwnd, ct.byref(point)):
            raise RuntimeError("Cannot map confirmed client point to screen")
        return point.x, point.y

    def point_owned(self, hwnd, x, y):
        hit = self.u.WindowFromPoint(wt.POINT(x, y))
        return bool(hit and (self.u.GetAncestor(hit, 2) or hit) == hwnd
                    and (hit == hwnd or self.u.IsChild(hwnd, hit)))

    def virtual_bounds(self):
        return tuple(self.u.GetSystemMetrics(metric) for metric in (76, 77, 78, 79))

    def send_mouse(self, events):
        ensure_input_method_allowed("sendinput")  # Re-read persistent user preference before EVERY global batch, including cleanup.
        batch = (INPUT * len(events))()
        for index, (x, y, flags) in enumerate(events):
            batch[index].type = 0  # INPUT_MOUSE; keyboard input is deliberately unsupported.
            batch[index].data.mi = MOUSEINPUT(x, y, 0, flags, 0, 0)
        return int(self.u.SendInput(len(batch), batch, ct.sizeof(INPUT)))


class Target:
    def __init__(self, api, hwnd, pid, title):
        if hwnd <= 0 or pid <= 0 or not title:
            raise ValueError("Explicit positive HWND/PID and nonempty exact title are required")
        self.api, self.hwnd, self.pid, self.title = api, hwnd, pid, title

    def verify(self, foreground=False):
        if self.api.identity(self.hwnd) != (self.pid, self.title):
            raise RuntimeError("Confirmed window owner PID/title changed; operation blocked")
        if not self.api.visible(self.hwnd):
            raise RuntimeError("Confirmed window is hidden/minimized; operation blocked")
        if foreground and self.api.foreground() != self.hwnd:
            raise RuntimeError("Confirmed game window does not own foreground; input/recording blocked")
        size = self.api.size(self.hwnd)
        if not all(1 <= value <= 8192 for value in size):
            raise RuntimeError("Confirmed window client dimensions are invalid")
        return size

    def point(self, x, y, foreground=True):
        width, height = self.verify(foreground)
        if not (0 <= x < width and 0 <= y < height):
            raise ValueError("Coordinates must fit confirmed window client area")

    def post(self, message, x, y, held=False):
        self.point(x, y)
        self.api.post(self.hwnd, message, x, y, held)

    def screen_point(self, x, y):
        self.point(x, y)
        screen = self.api.client_to_screen(self.hwnd, x, y)
        if not self.api.point_owned(self.hwnd, *screen):
            raise RuntimeError("Confirmed client point is covered by a different window; SendInput blocked")
        absolute = absolute_point(*screen, self.api.virtual_bounds())
        self.verify(foreground=True)
        return absolute

    def send_click(self, x, y):
        point = self.screen_point(x, y)
        accepted = self.api.send_mouse([(*point, MOUSE_MOVE_ABSOLUTE), (0, 0, MOUSE_LEFTDOWN), (0, 0, MOUSE_LEFTUP)])
        if accepted != 3:
            raise MouseDispatchError(accepted, 3, accepted == 2)

    def send_drag_start(self, x, y):
        point = self.screen_point(x, y)
        accepted = self.api.send_mouse([(*point, MOUSE_MOVE_ABSOLUTE), (0, 0, MOUSE_LEFTDOWN)])
        if accepted != 2:
            raise MouseDispatchError(accepted, 2, False)

    def send_drag_move(self, x, y):
        point = self.screen_point(x, y)
        accepted = self.api.send_mouse([(*point, MOUSE_MOVE_ABSOLUTE)])
        if accepted != 1:
            raise MouseDispatchError(accepted, 1, True)

    def send_drag_end(self, x, y):
        point = self.screen_point(x, y)
        accepted = self.api.send_mouse([(*point, MOUSE_MOVE_ABSOLUTE), (0, 0, MOUSE_LEFTUP)])
        if accepted != 2:
            raise MouseDispatchError(accepted, 2, True)


class PostChildTarget(Target):
    """Exact owned render-child messages; deliberately no global pointer or focus path."""
    input_method="post-child"
    def __init__(self,api,hwnd,pid,title,size,child=None,session=None):
        super().__init__(api,hwnd,pid,title)
        self.expected_size=tuple(size);self.child=child;self.session=session
        self.parent_origin=None;self.child_geometry=None;self.last_child_point=None

    def child_identity(self):
        if (self.api.identity(self.hwnd)!=(self.pid,self.title) or self.api.identity(self.child)[0]!=self.pid or
            self.api.class_name(self.child)!="CROSVM_1" or not self.api.is_child(self.hwnd,self.child) or
            self.api.root(self.child)!=self.hwnd):
            raise RuntimeError("Exact render-child PID/class/root identity changed")

    def verify(self,foreground=False):
        if background_only_enabled() and getattr(self,"capture_backend","printwindow")!="wgc":
            raise RuntimeError("Background input requires explicit WGC screenshots AND recording; PrintWindow input blocked")
        size=Target.verify(self,foreground=False)
        if size!=self.expected_size:
            raise RuntimeError("Background parent client resized; input blocked")
        fg=int(self.api.foreground() or 0)
        if fg==self.hwnd or self.api.is_child(self.hwnd,fg) or self.api.owner_pid(fg)==self.pid:
            raise RuntimeError("Game became foreground; background input stopped without activation")
        origin=self.api.client_to_screen(self.hwnd,0,0)
        if self.parent_origin is None:self.parent_origin=origin
        if origin!=self.parent_origin:
            raise RuntimeError("Background parent position changed")
        if self.child is None:
            matches=[child for child in self.api.descendants(self.hwnd)
                     if self.api.identity(child)[0]==self.pid and self.api.class_name(child)=="CROSVM_1"
                     and self.api.root(child)==self.hwnd and self.api.is_child(self.hwnd,child)]
            if len(matches)!=1:
                raise RuntimeError("Expected one exact CROSVM_1 render descendant; no fallback")
            self.child=matches[0]
        self.child_identity()
        child_size=self.api.size(self.child)
        offset=self.api.map_point(self.child,self.hwnd,0,0)
        edge=self.api.map_point(self.child,self.hwnd,*child_size)
        shape=dict(child_offset_in_parent=offset,child_edge_in_parent=edge,child_client_size=child_size,
                   parent_origin_in_child=self.api.map_point(self.hwnd,self.child,0,0))
        # The real render child extends4px beyond the parent's right/bottom client edge.
        # Verify/pin its authoritative mapping and overlap; each input still must fit BOTH clients.
        if (not all(0<n<=8192 for n in child_size) or
            max(0,offset[0])>=min(size[0],edge[0]) or max(0,offset[1])>=min(size[1],edge[1])):
            raise RuntimeError("Render-child bounds do not overlap expected parent client")
        if self.child_geometry is None:self.child_geometry=shape
        if shape!=self.child_geometry:
            raise RuntimeError("Render-child bounds/mapping changed")
        self.session=active_recording_receipt(self,self.expected_size,self.session)
        return size

    def point(self,x,y,foreground=False):
        width,height=self.verify()
        if not(0<=x<width and 0<=y<height):raise ValueError("Point leaves parent client")
        size=self.child_geometry["child_client_size"]
        point=self.api.map_point(self.hwnd,self.child,x,y)
        if not(0<=point[0]<size[0] and 0<=point[1]<size[1]):
            raise ValueError("Mapped point leaves exact render child")
        return point

    def post(self,message,x,y,held=False):
        ensure_input_method_allowed("post-child")
        point=self.point(x,y)
        self.api.post(self.child,message,*point,held)
        self.last_child_point=point

    def release_child(self):
        # Release only, even after minimization/resize/focus stop; never re-map or send a new down/move.
        self.child_identity()
        if self.last_child_point is not None:
            self.api.post(self.child,WM_LBUTTONUP,*self.last_child_point)

    def screen_point(self,*args):
        raise RuntimeError("Global pointer transport is forbidden for post-child")

    def backend_evidence(self):
        return dict(transport=self.input_method,child_hwnd=self.child,child_class="CROSVM_1",
                    child_geometry=self.child_geometry,global_pointer_key_focus_calls=False,
                    preference_file=str(BACKGROUND_POLICY),background_only=background_only_enabled())


def validate_bgra(width, height, raw):
    if len(raw) != width * height * 4:
        raise RuntimeError("Window bitmap size does not match verified client bounds")
    sample_step = max(1, width * height // 100000)
    colors = {raw[i:i + 3] for i in range(0, len(raw), sample_step * 4)}
    if len(colors) < 8 or max(max(color) for color in colors) - min(min(color) for color in colors) < 12:
        raise RuntimeError("PrintWindow returned a blank/near-uniform image; capture rejected")


def png_bgra(width, height, raw):
    validate_bgra(width, height, raw)
    rgba = bytearray(len(raw))
    rgba[0::4], rgba[1::4], rgba[2::4] = raw[2::4], raw[1::4], raw[0::4]
    rgba[3::4] = b"\xff" * (width * height)
    rows = b"".join(b"\0" + rgba[y * width * 4:(y + 1) * width * 4] for y in range(height))

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff)

    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(rows, 6)) + chunk(b"IEND", b""))


def wgc_command(target, output, receipt):
    if getattr(target,"capture_backend",None)!="wgc" or not getattr(target,"process_start",None):
        raise RuntimeError("Explicit WGC configuration required")
    return [str(WGC_EXE),"--hwnd",str(target.hwnd),"--pid",str(target.pid),"--title",target.title,
            "--process-start",target.process_start,"--output",str(output),"--receipt",str(receipt)]


def capture_wgc(target,label,action_id=None):
    size=target.verify()
    stem=unique()+"_"+re.sub(r"[^A-Za-z0-9_-]","_",label)[:60]
    path=OUT/"Screens"/(stem+".png");receipt=path.with_suffix(".wgc.json")
    path.parent.mkdir(parents=True,exist_ok=True)
    log(target,{"phase":"capture_begin","action_id":action_id,"capture_backend":"wgc","native_receipt":str(receipt.relative_to(OUT))})
    result=subprocess.run(wgc_command(target,path,receipt),stdin=subprocess.DEVNULL,stdout=subprocess.PIPE,stderr=subprocess.PIPE,
                          creationflags=HIDDEN,timeout=22)
    if result.returncode or not receipt.is_file():
        raise RuntimeError("Exact-window WGC capture failed; inspect native receipt, no fallback: "+str(receipt))
    native=json.loads(receipt.read_text(encoding="utf-8"));validate_wgc_binding(target,native,size)
    if (native.get("status")!="captured" or native.get("error") or native.get("sha256")!=file_sha(path)
        or os.path.normcase(native.get("output",""))!=os.path.normcase(str(path.resolve())) or target.verify()!=size):
        raise RuntimeError("WGC captured image/identity/hash verification failed")
    frames=native.get("frames",[])
    if len(frames)<3 or any(b["qpc_seconds"]<=a["qpc_seconds"] for a,b in zip(frames,frames[1:])):
        raise RuntimeError("WGC captured image lacks advancing compositor timestamps")
    log(target,{"phase":"capture","action_id":action_id,"file":str(path.relative_to(OUT)),"width":size[0],"height":size[1],
                "sha256":native["sha256"],"capture_backend":"wgc","native_receipt":str(receipt.relative_to(OUT)),
                "native_receipt_sha256":file_sha(receipt),"expected_process_start_utc":target.process_start,
                "helper_assembly_sha256":native["helper_assembly_sha256"],"verified_client_crop":native["crop"],
                "wgc_last_frame_qpc_seconds":frames[-1]["qpc_seconds"],"sampling_uncertainty":native["freshness_qualification"]})
    return str(path)


def capture(target, label, action_id=None):
    if getattr(target,"capture_backend","printwindow")=="wgc":
        return capture_wgc(target,label,action_id)
    width, height = target.verify()
    raw = target.api.pixels(target.hwnd, width, height)
    if target.verify() != (width, height):
        raise RuntimeError("Confirmed client bounds changed during PrintWindow; capture rejected")
    png = png_bgra(width, height, raw)
    name = unique() + "_" + re.sub(r"[^A-Za-z0-9_-]", "_", label)[:60] + ".png"
    path = OUT / "Screens" / name
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(png)
    log(target, {"phase": "capture", "action_id": action_id, "file": str(path.relative_to(OUT)),
                 "width": width, "height": height, "sha256": hashlib.sha256(png).hexdigest()})
    return str(path)


def interact(target, action, values, label, wait, input_method="post"):
    ensure_input_method_allowed(input_method)
    if background_only_enabled() and getattr(target,"capture_backend","printwindow")!="wgc":
        raise RuntimeError("Background gameplay requires WGC for screenshot and recording; no fallback")
    aid = unique()
    log(target, {"phase": "before", "action_id": aid, "action": action, "values": values,
                 "label": label, "input_method": input_method})
    held = False
    last = values[:2]
    try:
        if input_method not in ("post", "sendinput", "post-child"):
            raise ValueError("Unknown explicit input method")
        if input_method=="post-child" and not isinstance(target,PostChildTarget):
            raise RuntimeError("post-child requires the exact background render-child target")
        if action == "click" and len(values) != 2 or action == "drag" and len(values) not in (4, 5):
            raise ValueError("click requires x y; drag requires x1 y1 x2 y2 [50..3000ms]")
        duration = values[4] if action == "drag" and len(values) == 5 else 250
        if action == "drag" and not 50 <= duration <= 3000:
            raise ValueError("Drag duration must be 50..3000ms")
        for offset in range(0, 2 if action == "click" else 4, 2):
            target.point(*values[offset:offset + 2])
        before = capture(target, label + "_before", aid)
        log(target, {"phase": "before_capture", "action_id": aid, "file": before})
        if input_method == "sendinput" and action == "click":
            target.send_click(*last)  # One atomic move/down/up SendInput batch.
        else:
            if input_method == "sendinput":
                target.send_drag_start(*last)
            else:
                target.post(WM_MOUSEMOVE, *last)
                target.post(WM_LBUTTONDOWN, *last, held=True)
            held = True
            log(target, {"phase": "button_down_dispatched", "action_id": aid, "point": last,
                         "input_method": input_method,
                         **(target.backend_evidence() if input_method=="post-child" else {})})
            if action == "drag":
                steps = max(2, duration // 20)
                for step in range(1, steps + 1):
                    time.sleep(duration / steps / 1000)
                    last = [round(values[0] + (values[2] - values[0]) * step / steps),
                            round(values[1] + (values[3] - values[1]) * step / steps)]
                    if input_method == "sendinput":
                        target.send_drag_move(*last)
                    else:
                        target.post(WM_MOUSEMOVE, *last, held=True)
            if input_method == "sendinput":
                target.send_drag_end(*last)
            else:
                target.post(WM_LBUTTONUP, *last)
            held = False
        log(target, {"phase": "dispatch_result", "action_id": aid,
                     "input_method": input_method,
                     "result": "Mouse events accepted; gameplay result requires observation"})
        time.sleep(wait)
        after = capture(target, label + "_after", aid)
        log(target, {"phase": "after", "action_id": aid, "file": after})
        print(json.dumps({"action_id": aid, "file": after}))
    except Exception as exc:
        if isinstance(exc, MouseDispatchError):
            held = held or exc.button_may_be_down
        log(target, {"phase": "error", "action_id": aid, "input_method": input_method, "error": str(exc)})
        raise
    finally:
        if held:
            try:
                if input_method == "sendinput":
                    # On interruption release the held button only. Never move the cursor or
                    # send another down event after focus/occlusion changes.
                    if target.api.send_mouse([(0, 0, MOUSE_LEFTUP)]) != 1:
                        raise RuntimeError("Held mouse-button release was not accepted")
                else:
                    if input_method=="post-child":target.release_child()
                    else:
                        target.verify()
                        target.api.post(target.hwnd, WM_LBUTTONUP, *last)
                log(target, {"phase": "button_release_cleanup", "action_id": aid,
                             "input_method": input_method, "no_move_or_button_down": True})
            except Exception as exc:
                log(target, {"phase": "button_release_cleanup_failed", "action_id": aid, "error": str(exc)})


def state_path(target):
    return OUT / ("VideoState_" + str(target.hwnd) + "_" + str(target.pid) + ".json")


class SessionOwnershipError(RuntimeError):
    pass


def atomic_state_json(path, state, retry_seconds=3.0):
    """Complete unique temporary file; retry Windows readers that deny rename briefly."""
    temp=path.with_name(path.name+f".{os.getpid()}.{uuid.uuid4().hex}.tmp")
    deadline=time.monotonic()+retry_seconds
    try:
        with temp.open("x",encoding="utf-8") as handle:
            json.dump(state,handle,indent=2);handle.flush();os.fsync(handle.fileno())
        attempts=0
        while True:
            try:
                os.replace(temp,path)
                return attempts
            except PermissionError:
                attempts+=1
                if time.monotonic()>=deadline:raise
                time.sleep(min(.02*2**min(attempts,4),.2,max(0,deadline-time.monotonic())))
    finally:
        if temp.exists():
            try:temp.unlink()
            except PermissionError:pass  # Retain a complete orphan instead of masking publication failure.


@contextmanager
def state_publication_lock(target,timeout=3.0):
    path=state_path(target).with_suffix(".publish.lock")
    with path.open("a+b") as handle:
        handle.seek(0,2)
        if handle.tell()==0:handle.write(b"\0");handle.flush()
        deadline=time.monotonic()+timeout;locked=False
        while not locked:
            try:
                handle.seek(0)
                if os.name=="nt":
                    import msvcrt
                    msvcrt.locking(handle.fileno(),msvcrt.LK_NBLCK,1)
                else:
                    import fcntl
                    fcntl.flock(handle,fcntl.LOCK_EX|fcntl.LOCK_NB)
                locked=True
            except OSError:
                if time.monotonic()>=deadline:raise TimeoutError("State publication lock timed out")
                time.sleep(.03)
        try:yield
        finally:
            handle.seek(0)
            if os.name=="nt":msvcrt.locking(handle.fileno(),msvcrt.LK_UNLCK,1)
            else:fcntl.flock(handle,fcntl.LOCK_UN)


def save_state(target,state,claim=False):
    OUT.mkdir(parents=True,exist_ok=True)
    session=state["session"]
    if not re.fullmatch(r"\d{8}T\d{6}_\d{9}",session):raise ValueError("Canonical publication session required")
    own=OUT/("VideoSession_"+session+".json")
    with state_publication_lock(target):
        current=json.loads(state_path(target).read_text(encoding="utf-8")) if state_path(target).exists() else {}
        previous=json.loads(own.read_text(encoding="utf-8")) if own.exists() else {}
        active=state.get("status") in ("starting","recording")
        if previous.get("status") in ("stopped","error") and active:
            raise SessionOwnershipError("Finalized session cannot be republished as active")
        same=current.get("session") in (None,session)
        can_claim=claim and current.get("status") not in ("starting","recording") and session>current.get("session","")
        publish_shared=same or can_claim
        state["publication_writer_pid"]=os.getpid()
        state["shared_state_publication"]="owned" if publish_shared else "skipped_other_session_owner"
        retries=atomic_state_json(own,state)
        if publish_shared:retries+=atomic_state_json(state_path(target),state)
        if retries:log(target,{"phase":"state_publication_retry","session":session,"permission_retries":retries})
        if not publish_shared and active:
            raise SessionOwnershipError("Shared recording state belongs to another session; old worker fenced")
        return publish_shared


def publish_failure_state(target,state,error):
    state.update(status="error",error=str(error))
    if isinstance(error,PermissionError) or "publication" in str(error).lower():
        state.update(wrapper_failure_kind="state_publication",wrapper_publication_error=str(error))
    try:save_state(target,state)
    except Exception as secondary:
        # A fresh immutable receipt avoids renaming the contested shared file. Native stop is requested by the caller first.
        fallback=OUT/("PublicationFailure_"+state["session"]+"_"+unique()+".json")
        failure={**state,"publication_secondary_error":str(secondary),"failure_receipt_utc":utc(),"shared_state_not_updated":True}
        with fallback.open("x",encoding="utf-8") as handle:json.dump(failure,handle,indent=2)
        log(target,{"phase":"video_publication_failure","session":state["session"],"receipt":fallback.name,
                    "error":str(error),"secondary_error":str(secondary)})


def ffmpeg_command(executable, width, height, video, progress, fps=15):
    # The sole input is verified client-only PrintWindow pixel data, never a desktop DC.
    return [str(executable), "-hide_banner", "-loglevel", "warning", "-f", "rawvideo",
            "-pixel_format", "bgra", "-video_size", f"{width}x{height}", "-framerate", str(fps),
            "-i", "pipe:0", "-an", "-vf", "pad=ceil(iw/2)*2:ceil(ih/2)*2",
            "-c:v", "libx264", "-preset", "ultrafast", "-crf", "20", "-pix_fmt", "yuv420p",
            "-progress", str(progress), "-n", str(video)]


class FrameTimings:
    """Stream host sampling intervals; encoded position is not an Android timestamp."""
    FIELDS = ["sample_index", "capture_start_monotonic", "capture_end_monotonic", "capture_end_utc",
              "capture_start_elapsed_seconds", "capture_end_elapsed_seconds", "pipe_written_elapsed_seconds",
              "encoded_time_seconds"]

    def __init__(self, path, started, fps, flush_frames=64, flush_seconds=1.0):
        self.path, self.started, self.fps = path, started, fps
        self.flush_frames, self.flush_seconds = flush_frames, flush_seconds
        self.rows, self.pending, self.last_flush, self.last_end = 0, 0, started, started
        self.handle = path.open("x", encoding="utf-8", newline="", buffering=65536)
        self.writer = csv.writer(self.handle)
        self.writer.writerow(self.FIELDS)
        self.handle.flush()

    def record(self, index, capture_start, capture_end, capture_end_utc, pipe_written):
        if index != self.rows or not self.last_end <= capture_start <= capture_end <= pipe_written:
            raise RuntimeError("Host frame timing order is inconsistent; sidecar association stopped")
        self.writer.writerow([index, f"{capture_start:.9f}", f"{capture_end:.9f}", capture_end_utc,
                              f"{capture_start - self.started:.9f}", f"{capture_end - self.started:.9f}",
                              f"{pipe_written - self.started:.9f}", f"{index / self.fps:.9f}"])
        self.rows += 1
        self.pending += 1
        self.last_end = capture_end
        if self.pending >= self.flush_frames or pipe_written - self.last_flush >= self.flush_seconds:
            self.handle.flush()
            self.pending, self.last_flush = 0, pipe_written

    def close(self):
        self.handle.close()  # Flush final partial batch on normal stop or worker error.


def wgc_state(target,session,native):
    paths=wgc_paths(session)
    validate_wgc_binding(target,native,target.verify(),paths)
    if native.get("status")!="recording" or native.get("recording_backend")!=WGC_BACKEND:
        raise RuntimeError("Native WGC ready receipt is not recording")
    return {"session":session,"status":"recording","capture_kind":"Windows host WGC exact HWND client frames; not ADB",
            "recording_backend":WGC_BACKEND,"capture_backend":"wgc","nominal_fps":15,
            "sampling_note":"Host compositor samples; not Android frame timestamps",
            "sampling_uncertainty":"Use host readback/QPC CSV intervals. Encoded time can drift; Android presentation/effect timing and pixel-content freshness are not independently guaranteed.",
            "content_quality":"Bounded WGC smoke passed; actual campaign game frames require review",
            "hwnd":target.hwnd,"expected_pid":target.pid,"expected_title":target.title,
            "expected_process_start_utc":target.process_start,"client_size":native["client_size"],
            "verified_client_crop":native["crop"],"helper_assembly_sha256":native["helper_assembly_sha256"],
            "file":paths["output"].name,"timing_sidecar":paths["timing"].name,
            "native_ready_receipt":paths["ready"].name,"native_ready_sha256":file_sha(paths["ready"]),
            "native_final_receipt":paths["receipt"].name,"native_worker_pid":native["worker_pid"],
            "native_stop_file":paths["stop"].name,"sampled_frames":native["sampled_frames"],
            "sampling_started_utc":native["sampling_started_utc"],"ready_utc":native["ready_utc"],"frames_reported":True}


def finalize_wgc(target,state,wrapper_error=None):
    paths=wgc_paths(state["session"])
    native=json.loads(paths["receipt"].read_text(encoding="utf-8"))
    validate_wgc_binding(target,native,state["client_size"],paths)
    ready=json.loads(paths["ready"].read_text(encoding="utf-8"))
    if state["native_ready_sha256"]!=file_sha(paths["ready"]) or native["helper_assembly_sha256"]!=ready["helper_assembly_sha256"]:
        raise RuntimeError("Final WGC helper/ready binding changed")
    count=0;previous=None;last=None
    with paths["timing"].open(encoding="utf-8",newline="") as handle:
        for row in csv.DictReader(handle):
            if int(row["sample_index"])!=count or previous is not None and float(row["wgc_qpc_seconds"])<=previous:
                raise RuntimeError("Final WGC timing sequence/QPC is inconsistent")
            previous=float(row["wgc_qpc_seconds"]);last=row;count+=1
    if (count!=native.get("sampled_frames") or file_sha(paths["timing"])!=native.get("timing_sha256")
        or file_sha(paths["output"])!=native.get("sha256") or paths["output"].stat().st_size!=native.get("bytes")):
        raise RuntimeError("Final WGC artifact count/hash/bytes mismatch")
    state.update(status="stopped" if native.get("status")=="stopped" and native.get("ffmpeg_exit_code")==0 and not native.get("error") and not wrapper_error else "error",
                 error=wrapper_error or native.get("error",""),sampled_frames=count,timing_sidecar_rows=count,timing_sidecar_sha256=native["timing_sha256"],
                 bytes=native["bytes"],sha256=native["sha256"],ffmpeg_exit_code=native.get("ffmpeg_exit_code"),
                 forced_owned_process_stop=native.get("forced_stop",False),native_final_receipt_sha256=file_sha(paths["receipt"]),
                 sampling_started_monotonic=native.get("sampling_started_monotonic"),ended_utc=native["ended_utc"],
                 late_capture_intervals=native.get("late_capture_intervals",0),duplicate_compositor_timestamps_discarded=native.get("duplicate_compositor_timestamps_discarded",0),
                 host_last_capture_elapsed_seconds=float(last["capture_end_elapsed_seconds"]) if last else 0)
    state["native_finalization_status"]=native.get("status")
    save_state(target,state);log(target,{"phase":"video_end",**state});return state


def monitor_wgc(target,state):
    paths=wgc_paths(state["session"]);error=None
    try:
        while not paths["receipt"].exists():
            if paths["stop"].exists():
                deadline=time.monotonic()+40
                while not paths["receipt"].exists() and time.monotonic()<deadline:time.sleep(.1)
                if not paths["receipt"].exists():raise RuntimeError("WGC owned stop requested; native final receipt still pending")
                break
            target.verify()
            progress=read_wgc_progress(paths["timing"])
            state.update(sampled_frames=progress["sample_index"]+1,heartbeat_utc=utc(),wgc_progress=progress)
            save_state(target,state);time.sleep(.5)
    except Exception as exc:
        error=str(exc);paths["stop"].write_text("Wrapper error stop: "+error,encoding="utf-8")
        publish_failure_state(target,state,exc)
        log(target,{"phase":"video_error_gap","session":state["session"],"error":error})
        deadline=time.monotonic()+40
        while not paths["receipt"].exists() and time.monotonic()<deadline:time.sleep(.1)
    if paths["receipt"].exists():
        deadline=time.monotonic()+3
        while True:
            try:finalize_wgc(target,state,error);break
            except json.JSONDecodeError:
                if time.monotonic()>deadline:raise
                time.sleep(.05)
            except Exception as exc:
                state.update(ended_utc=utc());publish_failure_state(target,state,"WGC final verification failed: "+str(exc))
                log(target,{"phase":"video_error_gap","session":state["session"],"error":state["error"]});break
    else:
        publish_failure_state(target,state,error or "Native WGC final receipt absent; no forced kill")


def video_worker_wgc(target,executable,session,fps):
    paths=wgc_paths(session);target.verify()
    if any(p.exists() for p in paths.values()):raise RuntimeError("WGC fresh-session paths already exist")
    startup={"session":session,"status":"starting","capture_kind":"Windows host WGC exact HWND client frames; not ADB",
             "recording_backend":WGC_BACKEND,"capture_backend":"wgc","hwnd":target.hwnd,"expected_pid":target.pid,
             "expected_title":target.title,"expected_process_start_utc":target.process_start,"client_size":list(target.verify()),
             "file":paths["output"].name,"timing_sidecar":paths["timing"].name,"nominal_fps":fps,
             "native_final_receipt":paths["receipt"].name,"native_ready_receipt":paths["ready"].name,
             "native_stop_file":paths["stop"].name,"worker_pid":os.getpid(),"frames_reported":False,"started_utc":utc()}
    save_state(target,startup,claim=True)
    cmd=wgc_command(target,paths["output"],paths["receipt"])+["--fps",str(fps),"--seconds","3600","--stop",str(paths["stop"]),
        "--ready",str(paths["ready"]),"--timing",str(paths["timing"]),"--ffmpeg",str(executable)]
    with (OUT/(session+"_native_worker.log")).open("xb") as errors:
        child=subprocess.Popen(cmd,stdin=subprocess.DEVNULL,stdout=errors,stderr=errors,creationflags=HIDDEN)
    try:
        deadline=time.monotonic()+25
        while not paths["ready"].exists():
            if child.poll() is not None:raise RuntimeError("Native WGC exited before readiness; retained native receipt/log")
            if time.monotonic()>deadline:raise RuntimeError("Native WGC readiness timeout; stop requested")
            time.sleep(.05)
        native=json.loads(paths["ready"].read_text(encoding="utf-8"));state=wgc_state(target,session,native)
        state.update(nominal_fps=fps,worker_pid=os.getpid())
        # Prove sustained actual CSV advancement, rather than trusting the initial ready snapshot.
        first=read_wgc_progress(paths["timing"]);time.sleep(.3);second=read_wgc_progress(paths["timing"])
        if second["sample_index"]<=first["sample_index"]:
            time.sleep(1.1);second=read_wgc_progress(paths["timing"])
        if second["sample_index"]<=first["sample_index"]:raise RuntimeError("Native WGC did not show sustained flushed progress")
        state.update(wgc_progress=second,sampled_frames=second["sample_index"]+1);save_state(target,state)
        log(target,{"phase":"video_ready",**state});monitor_wgc(target,state)
    except Exception as exc:
        paths["stop"].write_text("WGC wrapper startup/error stop: "+str(exc),encoding="utf-8")
        startup.update(ended_utc=utc());publish_failure_state(target,startup,exc)
        log(target,{"phase":"video_error_gap","session":session,"error":str(exc),"native_final_receipt":paths["receipt"].name})


def video_adopt_wgc(target,session):
    paths=wgc_paths(session)
    if getattr(target,"capture_backend",None)!="wgc" or paths["stop"].exists() or paths["receipt"].exists():
        raise RuntimeError("Adoption requires explicitly selected active WGC source")
    native=json.loads(paths["ready"].read_text(encoding="utf-8"));state=wgc_state(target,session,native)
    first=read_wgc_progress(paths["timing"]);time.sleep(1.2);second=read_wgc_progress(paths["timing"])
    if second["sample_index"]<=first["sample_index"]:raise RuntimeError("WGC source progress did not advance during adoption")
    previous=json.loads(state_path(target).read_text()) if state_path(target).exists() else {}
    if previous.get("status") in ("starting","recording"):
        if previous.get("session")==session and previous.get("recording_backend")==WGC_BACKEND:
            print(json.dumps(previous));return
        raise RuntimeError("Another source is already marked active; adoption cannot replace it")
    state.update(wgc_progress=second,sampled_frames=second["sample_index"]+1,adopted_utc=utc())
    save_state(target,state,claim=True)
    cmd=[sys.executable,str(Path(__file__).resolve()),"--hwnd",str(target.hwnd),"--pid",str(target.pid),"--title",target.title,
         "--capture-backend","wgc","--process-start",target.process_start,"_wgc_monitor","--session",session]
    with (OUT/(session+"_adapter_monitor.log")).open("ab") as errors:
        child=subprocess.Popen(cmd,stdin=subprocess.DEVNULL,stdout=errors,stderr=errors,creationflags=HIDDEN)
    state["worker_pid"]=child.pid
    log(target,{"phase":"video_adopt",**state});print(json.dumps(state))


def video_worker(target, executable, session, fps=15):
    if getattr(target,"capture_backend","printwindow")=="wgc":
        return video_worker_wgc(target,executable,session,fps)
    state = {"session": session, "status": "starting", "capture_kind": "Windows host PrintWindow client frames; not ADB",
             "recording_backend": "PrintWindow BGRA piped to FFmpeg rawvideo", "nominal_fps": fps,
             "sampling_note": "Host samples at a nominal rate; not native Android frame timings",
             "sampling_uncertainty": "Use host capture intervals in the CSV for timing. Nominal encoded time can drift from wall time; Android presentation timestamps are unknown, and sampling gaps/call durations limit precision.",
             "legacy_crosvm_game_capture": "gdigrab Android region was black in root smoke; legacy evidence retained",
             "content_quality": "Requires visual review of actual encoded game frames",
             "hwnd": target.hwnd, "expected_pid": target.pid, "expected_title": target.title,
             "sampled_frames": 0, "late_capture_intervals": 0}
    video, progress = OUT / (session + ".mkv"), OUT / (session + "_progress.txt")
    timing_path = OUT / (session + "_frames.csv")
    state["file"] = video.name
    state["timing_sidecar"] = timing_path.name
    save_state(target, state,claim=True)
    child = None
    timings = None
    stop = OUT / ("StopVideo_" + session)
    try:
        width, height = target.verify()
        state["client_size"] = [width, height]
        with (OUT / (session + "_ffmpeg.log")).open("ab") as errors:
            child = subprocess.Popen(ffmpeg_command(executable, width, height, video, progress, fps),
                                     stdin=subprocess.PIPE, stdout=subprocess.DEVNULL, stderr=errors, creationflags=HIDDEN)
            started = time.monotonic()
            state["sampling_started_utc"] = utc()
            state["sampling_started_monotonic"] = started
            timings = FrameTimings(timing_path, started, fps)
            next_frame = started
            while child.poll() is None and not stop.exists():
                now = time.monotonic()
                if now < next_frame:
                    time.sleep(min(0.03, next_frame - now))
                    continue
                if target.verify() != (width, height):
                    raise RuntimeError("Confirmed client resized during recording; stream stopped")
                capture_start = time.monotonic()
                raw = target.api.pixels(target.hwnd, width, height)
                capture_end = time.monotonic()
                capture_end_utc = utc()
                if target.verify() != (width, height):
                    raise RuntimeError("Confirmed client owner/bounds changed during recorded frame")
                validate_bgra(width, height, raw)
                if child.stdin.write(raw) != len(raw):
                    raise RuntimeError("FFmpeg accepted only part of a raw client frame")
                child.stdin.flush()
                pipe_written = time.monotonic()
                timings.record(state["sampled_frames"], capture_start, capture_end, capture_end_utc, pipe_written)
                state["sampled_frames"] += 1
                next_frame += 1 / fps
                after_frame = time.monotonic()
                if after_frame - next_frame > 1 / fps:
                    state["late_capture_intervals"] += 1
                    next_frame = after_frame
                if state["status"] == "starting":
                    reported = progress.read_text(errors="replace") if progress.exists() else ""
                    if any(int(value) > 0 for value in re.findall(r"(?m)^frame=(\d+)$", reported)):
                        state.update(status="recording", frames_reported=True, ready_utc=utc())
                        save_state(target, state)
                        log(target, {"phase": "video_ready", "session": session,
                                     "note": "FFmpeg reports frames; captured content requires visual review"})
                    elif time.monotonic() - started > 25:
                        raise RuntimeError("Per-window FFmpeg did not report frames within 25 seconds")
            if child.poll() is not None and not stop.exists():
                raise RuntimeError("Per-window FFmpeg exited unexpectedly")
            state["status"] = "stopped"
    except Exception as exc:
        state.update(status="error", error=str(exc))
        log(target, {"phase": "video_error_gap", "session": session, "error": str(exc)})
    finally:
        if timings is not None:
            try:
                timings.close()
                state["timing_sidecar_rows"] = timings.rows
                state["host_last_capture_elapsed_seconds"] = timings.last_end - timings.started
            except Exception as exc:
                state["timing_sidecar_error"] = str(exc)
        if child is not None and child.poll() is None:
            try:
                child.stdin.close()  # EOF ends rawvideo. Never write text commands into BGRA bytes.
                child.wait(timeout=12)
            except Exception:
                child.terminate()  # Only the exact child process created by this worker.
                child.wait(timeout=5)
                state["forced_owned_process_stop"] = True
        if child is not None:
            state["ffmpeg_exit_code"] = child.poll()
        if video.exists():
            state.update(bytes=video.stat().st_size, sha256=hashlib.sha256(video.read_bytes()).hexdigest())
        if timing_path.exists():
            state["timing_sidecar_sha256"] = hashlib.sha256(timing_path.read_bytes()).hexdigest()
        state["ended_utc"] = utc()
        save_state(target, state)
        log(target, {"phase": "video_end", **state})


def video_start(target, executable, label, fps=15):
    target.verify()
    capture(target, label + "_recording_preflight")  # Reject blank PrintWindow; no desktop fallback.
    if state_path(target).exists():
        previous = json.loads(state_path(target).read_text())
        if previous.get("status") in ("starting", "recording"):
            raise RuntimeError("A window recording is already marked active")
    session = unique()
    command = [sys.executable, str(Path(__file__).resolve()), "--hwnd", str(target.hwnd), "--pid", str(target.pid),
               "--title", target.title, "--ffmpeg", str(executable), "--fps", str(fps),
               "--capture-backend",getattr(target,"capture_backend","printwindow")]
    if getattr(target,"capture_backend","printwindow")=="wgc":command += ["--process-start",target.process_start]
    command += ["_video_worker", "--session", session]
    with (OUT / (session + "_worker.log")).open("ab") as errors:
        child = subprocess.Popen(command, stdin=subprocess.DEVNULL, stdout=errors, stderr=errors,
                                 creationflags=HIDDEN | getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0))
    deadline = time.monotonic() + 30
    while time.monotonic() < deadline:
        if state_path(target).exists():
            state = json.loads(state_path(target).read_text())
            if state.get("session") == session:
                if state.get("status") == "recording":
                    print(json.dumps(state))
                    return
                if state.get("status") == "error":
                    raise RuntimeError("Per-window recording failed; inspect worker receipt")
        if child.poll() is not None:
            raise RuntimeError("Window recording worker exited before readiness")
        time.sleep(0.2)
    (OUT / ("StopVideo_" + session)).write_text(utc())
    raise RuntimeError("Window recording readiness timed out; stop requested")


def video_stop(target):
    state = json.loads(state_path(target).read_text())
    if state.get("recording_backend")==WGC_BACKEND:
        if getattr(target,"capture_backend",None)!="wgc" or not same_utc(state.get("expected_process_start_utc"),target.process_start):
            raise RuntimeError("Stopping WGC requires explicitly matching WGC target/start identity")
        paths=wgc_paths(state["session"])
        if state.get("status") in ("starting","recording"):
            paths["stop"].write_text(utc(),encoding="utf-8")
            deadline=time.monotonic()+45
            while time.monotonic()<deadline:
                current=json.loads(state_path(target).read_text())
                if current.get("session")!=state["session"]:raise RuntimeError("Recording session changed while stopping")
                if current.get("status") not in ("starting","recording"):
                    print(json.dumps(current));return
                time.sleep(.1)
            raise RuntimeError("WGC stop requested; native/wrapper finalization still pending, no forced kill")
        print(json.dumps(state));return
    if state.get("status") in ("starting", "recording"):
        (OUT / ("StopVideo_" + state["session"])).write_text(utc())
        deadline = time.monotonic() + 25
        while time.monotonic() < deadline:
            state = json.loads(state_path(target).read_text())
            if state.get("status") not in ("starting", "recording"):
                break
            time.sleep(0.2)
        else:
            raise RuntimeError("Owned worker stop requested; final receipt is still pending")
    print(json.dumps(state))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--hwnd", required=True, type=lambda value: int(value, 0))
    parser.add_argument("--pid", required=True, type=int)
    parser.add_argument("--title", required=True)
    parser.add_argument("--ffmpeg", type=Path, default=shutil.which("ffmpeg"))
    parser.add_argument("--input-method", choices=["post", "sendinput", "post-child"], default="post")
    parser.add_argument("--child-hwnd",type=lambda value:int(value,0),help="Optional exact CROSVM_1 descendant; otherwise resolve uniquely")
    parser.add_argument("--width",type=int,default=567)
    parser.add_argument("--height",type=int,default=934)
    parser.add_argument("--capture-backend",choices=["printwindow","wgc"],default="printwindow")
    parser.add_argument("--process-start",help="Explicit UTC crosvm process start required for exact-window WGC")
    parser.add_argument("--fps", type=int, choices=[15, 30], default=15)
    parser.add_argument("action", choices=["capture", "click", "drag", "video-start", "video-stop", "video-adopt", "_video_worker", "_wgc_monitor"])
    parser.add_argument("values", nargs="*", type=int)
    parser.add_argument("--label", default="window_observation")
    parser.add_argument("--wait", type=float, default=2)
    parser.add_argument("--session", default="")
    args = parser.parse_args()
    if not 0 <= args.wait <= 60:
        parser.error("wait must be 0..60 seconds")
    if args.action in ("click","drag"):
        try:ensure_input_method_allowed(args.input_method)
        except RuntimeError as error:parser.error(str(error))
    target=(PostChildTarget(WindowsAPI(),args.hwnd,args.pid,args.title,(args.width,args.height),args.child_hwnd,args.session or None)
            if args.action in ("click","drag") and args.input_method=="post-child"
            else Target(WindowsAPI(), args.hwnd, args.pid, args.title))
    configure_capture(target,args.capture_backend,args.process_start)
    if args.action == "capture":
        print(json.dumps({"file": capture(target, args.label)}))
    elif args.action in ("click", "drag"):
        interact(target, args.action, args.values, args.label, args.wait, args.input_method)
    elif args.action == "video-stop":
        video_stop(target)
    elif args.action == "video-adopt":
        video_adopt_wgc(target,args.session)
    elif args.action == "_wgc_monitor":
        state=json.loads((OUT/("VideoSession_"+args.session+".json")).read_text())
        state["worker_pid"]=os.getpid();save_state(target,state)
        monitor_wgc(target,state)
    else:
        if not args.ffmpeg or not Path(args.ffmpeg).is_file():
            parser.error("installed FFmpeg executable is required")
        if args.action == "video-start":
            video_start(target, args.ffmpeg, args.label, args.fps)
        else:
            if not re.fullmatch(r"\d{8}T\d{6}_\d{9}", args.session):
                parser.error("worker session identifier is invalid")
            video_worker(target, args.ffmpeg, args.session, args.fps)


if __name__ == "__main__":
    main()
