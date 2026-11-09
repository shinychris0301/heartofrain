"""Read-only, occlusion-gated GDI copy of the explicitly visible game guest rectangle.
Never captures a full desktop/monitor buffer, activates windows, or dispatches input.
"""
from __future__ import annotations
import argparse
import ctypes as ct
from ctypes import wintypes as wt
import datetime as dt
import hashlib
import importlib.util
import json
from pathlib import Path
import time

ROOT=Path(__file__).resolve().parents[3]
spec=importlib.util.spec_from_file_location("visible_guest_observe",Path(__file__).with_name("windows_observe.py"))
obs=importlib.util.module_from_spec(spec)
spec.loader.exec_module(obs)
BACKEND="Windows visible guest rectangle GDI BitBlt; occlusion-gated; not WGC or ADB"


def intersects(a,b):
    return max(a[0],b[0])<min(a[2],b[2]) and max(a[1],b[1])<min(a[3],b[3])


class GuestRect:
    def __init__(self,hwnd,pid,title,start,origin):
        self.api=obs.WindowsAPI()
        self.hwnd,self.pid,self.title,self.start,self.origin=hwnd,pid,title,start,tuple(origin)
        self.d=ct.WinDLL("dwmapi",use_last_error=True)
        self.k=ct.WinDLL("kernel32",use_last_error=True)
        for lib,name,args,result in [
            (self.api.u,"GetTopWindow",[wt.HWND],wt.HWND),
            (self.api.u,"GetWindow",[wt.HWND,wt.UINT],wt.HWND),
            (self.api.u,"GetWindowRect",[wt.HWND,ct.POINTER(wt.RECT)],wt.BOOL),
            (self.api.g,"BitBlt",[wt.HDC,ct.c_int,ct.c_int,ct.c_int,ct.c_int,wt.HDC,ct.c_int,ct.c_int,wt.DWORD],wt.BOOL),
            (self.d,"DwmGetWindowAttribute",[wt.HWND,wt.DWORD,ct.c_void_p,wt.DWORD],ct.c_long),
            (self.d,"DwmFlush",[],ct.c_long),
            (self.k,"OpenProcess",[wt.DWORD,wt.BOOL,wt.DWORD],wt.HANDLE),
            (self.k,"GetProcessTimes",[wt.HANDLE,ct.POINTER(wt.FILETIME),ct.POINTER(wt.FILETIME),ct.POINTER(wt.FILETIME),ct.POINTER(wt.FILETIME)],wt.BOOL),
            (self.k,"CloseHandle",[wt.HANDLE],wt.BOOL),
        ]:
            f=getattr(lib,name);f.argtypes=args;f.restype=result

    def process_start(self):
        handle=self.k.OpenProcess(0x1000,False,self.pid)
        if not handle:raise RuntimeError("Cannot read pinned process identity")
        try:
            fields=[wt.FILETIME() for _ in range(4)]
            if not self.k.GetProcessTimes(handle,*[ct.byref(v) for v in fields]):
                raise RuntimeError("Cannot read pinned process start")
            ticks=(fields[0].dwHighDateTime<<32)|fields[0].dwLowDateTime
            unix=ticks-116444736000000000
            return dt.datetime.fromtimestamp(unix//10000000,dt.timezone.utc).strftime("%Y-%m-%dT%H:%M:%S")+f".{unix%10000000:07d}Z"
        finally:self.k.CloseHandle(handle)

    def cloak(self,hwnd):
        value=wt.DWORD()
        hr=self.d.DwmGetWindowAttribute(hwnd,14,ct.byref(value),ct.sizeof(value))
        if hr<0:raise RuntimeError("Cloak state uncertain; region capture rejected")
        return value.value

    def guard(self):
        if self.api.identity(self.hwnd)!=(self.pid,self.title) or self.process_start()!=self.start:
            raise RuntimeError("Pinned game HWND/PID/title/start changed")
        if not self.api.visible(self.hwnd) or self.cloak(self.hwnd)!=0:
            raise RuntimeError("Game hidden/minimized/cloaked")
        if self.api.size(self.hwnd)!=(567,934) or self.api.client_to_screen(self.hwnd,0,0)!=self.origin:
            raise RuntimeError("Pinned game client size/origin changed")
        x,y=self.origin
        guest=(x+64,y+36,x+567,y+934)
        higher=[];cloaked_intersections=0;seen=set()
        candidate=int(self.api.u.GetTopWindow(None) or 0)
        while candidate and candidate!=self.hwnd:
            if candidate in seen or len(seen)>10000:
                raise RuntimeError("Z-order enumeration unstable")
            seen.add(candidate)
            if self.api.u.IsWindowVisible(candidate) and not self.api.u.IsIconic(candidate):
                rect=wt.RECT()
                if not self.api.u.GetWindowRect(candidate,ct.byref(rect)):
                    raise RuntimeError("Visible higher-Z window bounds uncertain")
                bounds=(rect.left,rect.top,rect.right,rect.bottom)
                higher.append((candidate,*bounds))
                if intersects(guest,bounds):
                    cloak=self.cloak(candidate)
                    if cloak==0:
                        self.blocker=dict(hwnd=candidate,pid=self.api.owner_pid(candidate),window_class=self.api.class_name(candidate),screen_bounds=list(bounds),cloak=cloak)
                        raise RuntimeError("Visible higher-Z window intersects guest; capture rejected")
                    if cloak & ~7:raise RuntimeError("Unknown higher-window cloak flags")
                    cloaked_intersections+=1
            candidate=int(self.api.u.GetWindow(candidate,2) or 0)
        if candidate!=self.hwnd:raise RuntimeError("Pinned parent absent from top-level Z order")
        for row in range(5):
            for col in range(5):
                px=guest[0]+(guest[2]-guest[0]-1)*col//4
                py=guest[1]+(guest[3]-guest[1]-1)*row//4
                hit=int(self.api.u.WindowFromPoint(wt.POINT(px,py)) or 0)
                if not hit or self.api.root(hit)!=self.hwnd or self.api.owner_pid(hit)!=self.pid:
                    raise RuntimeError("Guest ownership point covered or uncertain")
        return dict(utc=obs.utc(),monotonic=time.perf_counter(),client_size=[567,934],client_origin=list(self.origin),
                    guest_screen_rect=list(guest),higher_visible_geometry=higher,
                    higher_visible_count=len(higher),known_cloaked_intersections=cloaked_intersections,
                    point_ownership_passed=25,foreground_hwnd=int(self.api.foreground() or 0))

    def pixels(self,bounds):
        x,y,right,bottom=bounds;w,h=right-x,bottom-y
        if (w,h)!=(503,898):raise RuntimeError("Only the approved 503x898 guest buffer may be allocated")
        source=self.api.u.GetDC(None)
        memory=bitmap=old=None
        try:
            if not source:raise RuntimeError("Cannot read visible display device context")
            memory=self.api.g.CreateCompatibleDC(source)
            if not memory:raise RuntimeError("Cannot allocate guest memory DC")
            info=obs.BITMAPINFO()
            info.bmiHeader=obs.BITMAPINFOHEADER(ct.sizeof(obs.BITMAPINFOHEADER),w,-h,1,32,0,w*h*4,0,0,0,0)
            bits=ct.c_void_p()
            bitmap=self.api.g.CreateDIBSection(source,ct.byref(info),0,ct.byref(bits),None,0)
            if not bitmap or not bits:raise RuntimeError("Cannot allocate guest-only DIB")
            old=self.api.g.SelectObject(memory,bitmap)
            ct.memset(bits,0,w*h*4)
            if not self.api.g.BitBlt(memory,0,0,w,h,source,x,y,0x00CC0020|0x40000000):
                raise RuntimeError("Guest-only BitBlt failed")
            return ct.string_at(bits,w*h*4)
        finally:
            if old and memory:self.api.g.SelectObject(memory,old)
            if bitmap:self.api.g.DeleteObject(bitmap)
            if memory:self.api.g.DeleteDC(memory)
            if source:self.api.u.ReleaseDC(None,source)


def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--hwnd",required=True,type=int);p.add_argument("--pid",required=True,type=int)
    p.add_argument("--title",required=True);p.add_argument("--process-start",required=True)
    p.add_argument("--origin",required=True,nargs=2,type=int)
    p.add_argument("--output",required=True,type=Path)
    args=p.parse_args()
    if (args.hwnd,args.pid,args.title)!=(71796,10536,"Match Villains - SloppyMartyr160"):
        p.error("This bounded experiment is restricted to the confirmed research game window")
    output=args.output.resolve();receipt=output.with_suffix(".json")
    if output.suffix.lower()!=".png" or output.exists() or receipt.exists():
        p.error("New PNG/receipt paths required")
    output.parent.mkdir(parents=True,exist_ok=True)
    report=dict(schema_version=1,backend=BACKEND,status="rejected",target=dict(hwnd=args.hwnd,pid=args.pid,title=args.title,process_start_utc=args.process_start),
                output=str(output),no_full_monitor_buffer=True,no_input_focus_or_window_changes=True,started_utc=obs.utc(),
                qualification="Before/after identity, Z-order, cloak, geometry and ownership guards. No atomic guarantee against a transient occluder between API calls; rejected buffers are never saved.")
    try:
        target=GuestRect(args.hwnd,args.pid,args.title,args.process_start,args.origin)
        if target.d.DwmFlush()<0:raise RuntimeError("DWM synchronization failed")
        before=target.guard();start=time.perf_counter()
        raw=target.pixels(before["guest_screen_rect"])
        end=time.perf_counter();after=target.guard()
        report.update(before=before,after=after,capture_start_monotonic=start,capture_end_monotonic=end,
                      raw_bgra_sha256=hashlib.sha256(raw).hexdigest(),raw_bytes=len(raw))
        if before["higher_visible_geometry"]!=after["higher_visible_geometry"] or before["guest_screen_rect"]!=after["guest_screen_rect"]:
            raise RuntimeError("Higher-Z geometry/order or pinned rectangle changed during capture; buffer discarded")
        report["before"]["higher_visible_geometry_sha256"]=hashlib.sha256(json.dumps(before.pop("higher_visible_geometry")).encode()).hexdigest()
        report["after"]["higher_visible_geometry_sha256"]=hashlib.sha256(json.dumps(after.pop("higher_visible_geometry")).encode()).hexdigest()
        png=obs.png_bgra(503,898,raw)
        with output.open("xb") as file:file.write(png)
        report.update(status="captured_guest_rectangle",png_sha256=hashlib.sha256(png).hexdigest(),png_bytes=len(png),width=503,height=898)
    except Exception as error:
        report["error"]=str(error)
        if "target" in locals() and hasattr(target,"blocker"):report["occlusion_blocker_metadata"]=target.blocker
    report["ended_utc"]=obs.utc()
    # Do not retain other applications' window metadata. Only a checksum and counts are needed.
    for key in ("before","after"):
        if isinstance(report.get(key),dict):report[key].pop("higher_visible_geometry",None)
    with receipt.open("x",encoding="utf-8") as file:json.dump(report,file,ensure_ascii=False,indent=2)
    print(json.dumps(dict(status=report["status"],output=str(output) if output.exists() else None,receipt=str(receipt),error=report.get("error"))))


if __name__=="__main__":
    main()

