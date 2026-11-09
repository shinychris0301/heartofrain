"""Mock/offline transport checks. Never instantiate real WindowsAPI or deliver input."""
import contextlib
import io
import json
from pathlib import Path
import tempfile
from unittest.mock import patch

import windows_observe as observe
import play_visual_moves as play


SID="20261108T222526_378902600"


class FakeAPI:
    def __init__(self):
        self.fg=200;self.hidden=False;self.pid=10;self.cls="CROSVM_1";self.ancestor=100
        self.child_size=(503,898);self.parent_origin=(100,100);self.children=[101]
        self.messages=[];self.global_calls=0
    def identity(self,hwnd):return (10,"game") if hwnd==100 else (self.pid,"")
    def visible(self,hwnd):return not self.hidden
    def foreground(self):return self.fg
    def owner_pid(self,hwnd):return 10 if hwnd in (100,101,300) else 20
    def size(self,hwnd):return (567,934) if hwnd==100 else self.child_size
    def client_to_screen(self,hwnd,x,y):
        return (self.parent_origin[0]+x+(64 if hwnd!=100 else 0),self.parent_origin[1]+y+(36 if hwnd!=100 else 0))
    def map_point(self,source,dest,x,y):
        offset=64 if source==100 else -64;vertical=36 if source==100 else -36
        return x-offset,y-vertical
    def class_name(self,hwnd):return self.cls
    def root(self,hwnd):return self.ancestor
    def is_child(self,parent,child):return parent==100 and child in self.children
    def descendants(self,parent):return list(self.children)
    def post(self,hwnd,message,x,y,held=False):self.messages.append((hwnd,message,x,y,held))
    def send_mouse(self,*args):self.global_calls+=1;raise AssertionError("Global input called")
    def point_owned(self,*args):raise AssertionError("Background transport checked desktop occlusion")


def run():
    checks=[]
    def check(name,result):
        if not result:raise AssertionError(name)
        checks.append(name)
    def rejected(name,call):
        try:call()
        except (RuntimeError,ValueError):checks.append(name);return
        raise AssertionError(name)
    def target(api):
        result=observe.PostChildTarget(api,100,10,"game",(567,934),session=SID)
        result.capture_backend="wgc"
        return result
    logs=[]
    with tempfile.TemporaryDirectory() as folder:
        policy=Path(folder)/"BackgroundOnlyInput.json"
        with patch.object(observe,"BACKGROUND_POLICY",policy),patch.object(observe,"log",side_effect=lambda *a,**k:logs.append(a)):
            policy.write_text('{"enabled":true}')
            api=observe.WindowsAPI.__new__(observe.WindowsAPI)
            class Native:
                calls=0
                def SendInput(self,count,*args):self.calls+=1;return count
            api.u=Native()
            rejected("persistent_policy_blocks_every_native_global_batch",lambda:api.send_mouse([(0,0,0)]))
            check("native_global_api_not_called_when_blocked",api.u.calls==0)
            policy.write_text('{"enabled":false}')
            check("disabled_preference_keeps_original_global_driver",api.send_mouse([(0,0,0)])==1)
            policy.write_text('{"enabled":true}')
            rejected("policy_reread_blocks_later_cleanup_global_batch",lambda:api.send_mouse([(0,0,observe.MOUSE_LEFTUP)]))
            check("no_global_call_after_preference_enabled",api.u.calls==1)
            rejected("legacy_top_post_blocked_by_background_preference",lambda:observe.ensure_input_method_allowed("post"))
            observe.ensure_input_method_allowed("post-child")
            policy.write_text("invalid")
            rejected("malformed_preference_fails_closed",lambda:observe.ensure_input_method_allowed("sendinput"))
            policy.write_text('{"enabled":true}')
            with patch.object(observe,"active_recording_receipt",return_value=SID):
                fake=FakeAPI();t=target(fake);t.verify()
                check("unique_exact_render_child_resolved",t.child==101)
                check("root_to_child_mapping",t.point(133,277)==(69,241))
                fake.fg=201;t.verify();fake.fg=202;t.verify()
                check("switching_among_other_apps_allowed",True)
                rejected("mapped_point_outside_child_rejected",lambda:t.point(10,10))
                for name,change in (
                    ("minimized_hidden_parent_rejected",lambda a:setattr(a,"hidden",True)),
                    ("wrong_child_pid_rejected",lambda a:setattr(a,"pid",11)),
                    ("wrong_child_class_rejected",lambda a:setattr(a,"cls","subWin")),
                    ("wrong_child_root_rejected",lambda a:setattr(a,"ancestor",999)),
                    ("parent_foreground_rejected",lambda a:setattr(a,"fg",100)),
                    ("child_foreground_rejected",lambda a:setattr(a,"fg",101)),
                    ("owned_game_dialog_foreground_rejected",lambda a:setattr(a,"fg",300)),
                    ("duplicate_render_children_rejected",lambda a:setattr(a,"children",[101,102]))):
                    fake=FakeAPI();change(fake);rejected(name,lambda:target(fake).verify())
                    check(name+"_no_messages",not fake.messages)
                fake=FakeAPI();t=target(fake);t.verify();fake.child_size=(502,898)
                rejected("child_bounds_change_rejected",t.verify)
                fake=FakeAPI();fake.child_size=(507,902);t=target(fake);t.verify()
                check("real4px_child_overscan_pinned_with_per_point_validation",t.point(566,933)==(502,897))
                fake=FakeAPI();t=target(fake);t.verify();fake.parent_origin=(101,100)
                rejected("parent_position_change_rejected",t.verify)
                move=dict(action="ordinary_swap",from_pixel=[133,277],to_pixel=[186,277])
                fake=FakeAPI();t=target(fake)
                with patch.object(play.time,"sleep",side_effect=lambda _:setattr(fake,"fg",201 if fake.fg==200 else 200)):
                    play.dispatch(t,move,"offline","mock",350)
                check("helper_routes_all_drag_messages_only_to_child",all(m[0]==101 for m in fake.messages))
                check("helper_drag_maps_coordinates_without_global_input",fake.messages[0][2:4]==(69,241) and fake.global_calls==0)
                check("helper_one_down_one_up",sum(m[1]==observe.WM_LBUTTONDOWN for m in fake.messages)==1 and sum(m[1]==observe.WM_LBUTTONUP for m in fake.messages)==1)
                check("post_child350ms_uses_verified_manual17_step_cadence",sum(m[1]==observe.WM_MOUSEMOVE for m in fake.messages)==18)
                fake=FakeAPI();t=target(fake)
                with patch.object(observe,"capture",return_value="offline.png"),patch.object(observe.time,"sleep",return_value=None),contextlib.redirect_stdout(io.StringIO()):
                    observe.interact(t,"drag",[133,277,186,277,350],"mock",0,"post-child")
                check("manual_driver_routes_mapped_drag_only_to_child",fake.global_calls==0 and all(m[0]==101 for m in fake.messages) and fake.messages[-1][2:4]==(122,241))
                fake=FakeAPI();t=target(fake)
                with patch.object(play.time,"sleep",side_effect=lambda _:setattr(fake,"fg",100)):
                    rejected("foreground_change_stops_mid_drag",lambda:play.dispatch(t,move,"offline","mock",350))
                check("guard_failure_releases_only_same_child",[m[1] for m in fake.messages]==[observe.WM_MOUSEMOVE,observe.WM_LBUTTONDOWN,observe.WM_LBUTTONUP] and fake.global_calls==0)
                fake=FakeAPI();t=target(fake)
                with patch.object(play.time,"sleep",side_effect=lambda _:setattr(fake,"pid",11)):
                    rejected("child_owner_change_stops_mid_drag",lambda:play.dispatch(t,move,"offline","mock",350))
                check("no_release_to_reowned_child",[m[1] for m in fake.messages]==[observe.WM_MOUSEMOVE,observe.WM_LBUTTONDOWN])
                fake=FakeAPI();fake.fg=100;t=play.GuardedTarget(fake,100,10,"game",(567,934),SID)
                with patch.object(play,"recording_receipt",return_value=SID):
                    t.verify();fake.fg=200;rejected("default_foreground_guard_unchanged",t.verify)
            for entry,argv in ((observe.main,["observe","--hwnd","100","--pid","10","--title","game","drag","133","277","186","277"]),
                               (play.main,["play","--hwnd","100","--pid","10","--title","game"])):
                with patch("sys.argv",argv),patch.object(observe,"WindowsAPI",side_effect=AssertionError("Live API instantiated")),contextlib.redirect_stderr(io.StringIO()):
                    try:entry();raise AssertionError("Legacy CLI accepted")
                    except SystemExit as error:check("legacy_cli_blocked_before_api_"+argv[0],error.code==2)
            with patch.object(observe,"OUT",Path(folder)):
                fake=FakeAPI();t=observe.Target(fake,100,10,"game")
                state=dict(status="recording",hwnd=100,expected_pid=10,expected_title="game",recording_backend="PrintWindow BGRA piped to FFmpeg rawvideo",
                           client_size=[567,934],frames_reported=True,session=SID,file=SID+".mkv")
                observe.state_path(t).write_text(json.dumps(state));(Path(folder)/(SID+".mkv")).write_bytes(b"mock")
                (Path(folder)/(SID+"_progress.txt")).write_text("frame=1\n")
                check("background_live_recording_receipt_validated",observe.active_recording_receipt(t,(567,934),SID)==SID)
                (Path(folder)/("StopVideo_"+SID)).write_text("stop")
                rejected("pending_recording_stop_blocks_input",lambda:observe.active_recording_receipt(t,(567,934),SID))
    out=observe.ROOT/"Verification/Evidence/MatchVillains237/Setup/BackgroundBackendValidation.json"
    out.write_text(json.dumps(dict(status="passed",scope="Mock/offline only; production live max3 smoke pending",checks=checks,
                                  limitations="Mock API checks do not establish native reliability, hidden/minimized play or acceptance"),indent=2)+"\n",encoding="utf-8")
    print(json.dumps(dict(status="passed",checks=len(checks),receipt=str(out))))


if __name__=="__main__":run()
