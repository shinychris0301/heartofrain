"""One-shot, explicitly targeted child-window mouse-message experiment.

No SendInput, pointer movement, focus/activation or broadcast messages.
Queued messages are not evidence that the Android game accepted a move.
"""
import argparse
import ctypes
from ctypes import wintypes as w
import json
import time

import windows_observe as observe


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--hwnd",required=True,type=int)
    parser.add_argument("--pid",required=True,type=int)
    parser.add_argument("--title",required=True)
    parser.add_argument("--child",required=True,type=int)
    parser.add_argument("--child-class",required=True,choices=("CROSVM_1","subWin"))
    parser.add_argument("--from-point",required=True,nargs=2,type=int)
    parser.add_argument("--to-point",required=True,nargs=2,type=int)
    parser.add_argument("--label",required=True)
    parser.add_argument("--expected-size",required=True,nargs=2,type=int)
    args=parser.parse_args()
    api=observe.WindowsAPI()
    target=observe.Target(api,args.hwnd,args.pid,args.title)
    u=ctypes.WinDLL("user32",use_last_error=True)
    u.GetForegroundWindow.restype=w.HWND
    u.GetAncestor.argtypes=[w.HWND,w.UINT];u.GetAncestor.restype=w.HWND
    u.PostMessageW.argtypes=[w.HWND,w.UINT,w.WPARAM,w.LPARAM];u.PostMessageW.restype=w.BOOL
    u.MapWindowPoints.argtypes=[w.HWND,w.HWND,ctypes.POINTER(w.POINT),w.UINT]
    child=w.HWND(args.child)
    original_foreground=int(u.GetForegroundWindow() or 0)
    original_origin=None
    def verify():
        nonlocal original_origin
        if target.verify(foreground=False)!=tuple(args.expected_size) or u.IsIconic(w.HWND(args.hwnd)):
            raise RuntimeError("Parent is not the explicitly reviewed restored game size")
        pid=w.DWORD();u.GetWindowThreadProcessId(child,ctypes.byref(pid))
        cls=ctypes.create_unicode_buffer(256);u.GetClassNameW(child,cls,256)
        if pid.value!=args.pid or cls.value!=args.child_class or int(u.GetAncestor(child,2) or 0)!=args.hwnd:
            raise RuntimeError("Exact render-child identity/ancestry changed")
        if int(u.GetForegroundWindow() or 0)!=original_foreground or original_foreground==args.hwnd:
            raise RuntimeError("Foreground changed; background isolation trial stopped")
        points=(w.POINT*2)(w.POINT(*args.from_point),w.POINT(*args.to_point))
        u.MapWindowPoints(w.HWND(args.hwnd),child,points,2)
        rect=w.RECT();u.GetClientRect(child,ctypes.byref(rect))
        mapped=tuple((p.x,p.y) for p in points)
        if any(not(0<=x<rect.right and 0<=y<rect.bottom) for x,y in mapped):
            raise RuntimeError("Mapped board endpoints leave child bounds")
        identity=(mapped,rect.right,rect.bottom)
        if original_origin is None:original_origin=identity
        if original_origin!=identity:raise RuntimeError("Render-child geometry changed")
        return mapped
    mapped=verify()
    aid=observe.unique()
    before=observe.capture(target,args.label+"_before",aid)
    verify()
    observe.log(target,dict(phase="before",action_id=aid,action="drag",values=args.from_point+args.to_point+[350],
        label=args.label,input_method="post_child",child_hwnd=args.child,child_class=args.child_class,
        mapped_child_points=mapped,foreground_before=original_foreground,
        isolation="No global mouse/key/focus calls; game acceptance requires visible review"))
    held=False
    def post(message,x,y,buttons=0):
        if not u.PostMessageW(child,message,buttons,(y&65535)<<16|(x&65535)):
            raise ctypes.WinError(ctypes.get_last_error())
    try:
        start,end=mapped
        post(0x0200,*start);post(0x0201,*start,1);held=True
        for step in range(1,13):
            time.sleep(.350/12)
            verify()
            point=tuple(round(a+(b-a)*step/12) for a,b in zip(start,end))
            post(0x0200,*point,1)
        post(0x0202,*end);held=False
        observe.log(target,dict(phase="dispatch_result",action_id=aid,input_method="post_child",
            result="Window messages queued only; Android acceptance unverified",child_hwnd=args.child,
            foreground_after=int(u.GetForegroundWindow() or 0)))
    except Exception as error:
        observe.log(target,dict(phase="error",action_id=aid,input_method="post_child",error=str(error)))
        raise
    finally:
        if held:
            # Release only to the same verified child; never global input.
            pid=w.DWORD();u.GetWindowThreadProcessId(child,ctypes.byref(pid))
            if pid.value==args.pid and int(u.GetAncestor(child,2) or 0)==args.hwnd:
                post(0x0202,*mapped[-1])
    time.sleep(3)
    after=observe.capture(target,args.label+"_after",aid)
    print(json.dumps(dict(action_id=aid,before=str(before),after=str(after),child_hwnd=args.child,
        foreground_before=original_foreground,foreground_after=int(u.GetForegroundWindow() or 0),
        global_pointer_key_or_focus_input=False,game_acceptance="Requires screenshot/video review")))


if __name__=="__main__":
    main()
