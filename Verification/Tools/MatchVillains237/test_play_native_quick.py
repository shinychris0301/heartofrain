"""Offline quick-controller restrictions; no device/window calls."""
import copy
import unittest

import play_native_moves as core
from play_native_quick import QuickPlayer
from test_play_native_moves import MOVE,scene


class Adapter:
    def __init__(self,frames,afters):
        self.frames=list(frames);self.afters=list(afters);self.states={};self.requests=[];self.captures=0
    def rotate_before_action(self,_):return None
    def capture(self,_):
        if not self.frames:raise core.StopNative("No fake frame")
        path="capture"+str(self.captures);self.captures+=1;self.states[path]=self.frames.pop(0);return path
    def swipe(self,move,label,expected):
        self.requests.append(copy.deepcopy(move));path="sdk_after"+str(len(self.requests))
        self.states[path]=self.afters.pop(0);return {"file":path,"action_id":str(len(self.requests))}
    def receipt_path(self,receipt):return receipt["file"]


class Reader:
    def __init__(self,adapter):self.adapter=adapter
    def read(self,path):
        d=self.adapter.states[path];return dict(status=d.get("status","read"),moves=d["moves"])


class QuickTests(unittest.TestCase):
    def test_shapes_guidance_still_requires_a_known_current_board(self):
        before=scene(29,"A");before["has_crates"]=False
        after=scene(28,"B");after["has_crates"]=False
        q,a,_=self.player([before,before],[after]);q.objective="shapes"
        self.assertEqual(q.run(29,1,"test")["accepted"],1)
        self.assertEqual(len(a.requests),1)
    def test_transient_unknown_needs_two_new_known_scenes_before_input(self):
        unknown=scene(29,"moving");unknown["unknown"]=True
        q,a,rows=self.player([unknown,scene(29,"A"),scene(29,"A")],[scene(28,"B")])
        def inspect(path):
            sample=copy.deepcopy(a.states[path])
            if sample.get("unknown"):raise core.StopNative("Unknown moving appearance")
            return sample
        q.inspect=inspect
        self.assertEqual(q.run(29,1,"test")["accepted"],1)
        self.assertEqual(a.captures,3)
        self.assertTrue(any(r["phase"]=="before_scene_rejected_no_input" for r in rows))
    def test_capture_guard_error_is_not_retried_as_a_scene_failure(self):
        q,a,rows=self.player([],[])
        attempts=[]
        def capture(_):
            attempts.append(True)
            raise core.StopNative("Target or source identity failed")
        a.capture=capture
        self.assertEqual(q.run(29,12,"test")["observer_requests"],0)
        self.assertEqual(len(attempts),1)
        self.assertFalse(any(r["phase"]=="before_scene_rejected_no_input" for r in rows))
    def test_violet_objective_accepts_visible_violets_without_crates(self):
        before=scene(29,"A");before.update(has_crates=False,has_violets=True)
        after=scene(28,"B");after.update(has_crates=False,has_violets=False)
        q,a,_=self.player([before,before],[after]);q.objective="violet"
        result=q.run(29,12,"test")
        self.assertEqual(result["accepted"],1)
        self.assertEqual(len(a.requests),1)
        self.assertFalse(result["acceptance_unresolved"])
    def test_one_old_counter_frame_is_rejected_before_two_correct_frames(self):
        q,a,rows=self.player([scene(14,"old"),scene(29,"A"),scene(29,"A")],[scene(28,"B")])
        self.assertEqual(q.run(29,1,"test")["accepted"],1)
        self.assertEqual(a.captures,3)
        self.assertTrue(any(r["phase"]=="before_counter_rejected_no_input" for r in rows))
    def test_wrong_counter_is_never_automatically_adopted(self):
        q,a,_=self.player([scene(28,"new")]*7,[])
        self.assertEqual(q.run(29,3,"test")["observer_requests"],0)
        self.assertEqual(a.requests,[])
    def player(self,frames,afters):
        a=Adapter(frames,afters);rows=[]
        q=QuickPlayer(a,Reader(a),lambda p:copy.deepcopy(a.states[p]),{},rows.append,sleep=lambda _:None,
                       stable=lambda x,y:x["matrix"]==y["matrix"])
        return q,a,rows
    def test_three_moves_reuse_observer_afters_but_require_new_before_frames(self):
        q,a,rows=self.player([scene(29,"A")]*2+[scene(28,"B"),scene(27,"C")],
                             [scene(28,"B"),scene(27,"C"),scene(26,"D")])
        r=q.run(29,3,"test")
        self.assertEqual(r["accepted"],3);self.assertEqual(a.captures,4)
        self.assertEqual(sum(x["phase"]=="current_pair_agrees_before_input" for x in rows),3)
    def test_changed_board_is_resampled_before_selecting_a_move(self):
        changed=scene(28,"C");changed["candidates"][0]["from_cell"]=[2,0]
        q,a,_=self.player([scene(29,"A")]*2+[changed,changed], [scene(28,"B"),scene(27,"D")])
        self.assertEqual(q.run(29,2,"test")["accepted"],2)
        self.assertEqual(a.requests[1]["from_cell"],[2,0])
    def test_wrong_before_counter_prevents_input(self):
        q,a,_=self.player([scene(28)],[])
        self.assertEqual(q.run(29,3,"test")["observer_requests"],0);self.assertEqual(a.requests,[])
    def test_no_debit_after_does_not_cause_a_second_request(self):
        q,a,_=self.player([scene(29)]*7,[scene(29)])
        r=q.run(29,3,"test")
        self.assertEqual(len(a.requests),1);self.assertEqual(r["accepted"],0)
        self.assertTrue(r["acceptance_unresolved"]);self.assertIsNone(r["expected_next"])
    def test_unknown_or_overlay_before_prevents_input(self):
        q,a,_=self.player([scene(None,status="unreadable")],[])
        self.assertEqual(q.run(29,3,"test")["observer_requests"],0)
    def test_unpermitted_power_remains_blocked(self):
        s=scene(29);s["candidates"][0]["swap_colors"]=["PO","B"]
        q,a,_=self.player([s,s],[])
        self.assertEqual(q.run(29,3,"test")["observer_requests"],0)
    def test_invalid_batch_size_stops_before_any_capture(self):
        q,a,_=self.player([],[])
        with self.assertRaises(core.StopNative):q.run(29,13,"test")
        self.assertEqual(a.captures,0)
    def test_twelve_moves_keep_each_individual_counter_and_stability_gate(self):
        frames=[scene(29,"s0")]*2+[scene(29-i,"s"+str(i)) for i in range(1,12)]
        afters=[scene(28-i,"s"+str(i+1)) for i in range(12)]
        q,a,rows=self.player(frames,afters)
        result=q.run(29,12,"test")
        self.assertEqual(result["accepted"],12)
        self.assertEqual(result["expected_next"],17)
        self.assertEqual(a.captures,13)
        self.assertEqual(sum(r["phase"]=="current_pair_agrees_before_input" for r in rows),12)
        self.assertEqual(sum(r["phase"]=="accepted_by_checked_observer_after" for r in rows),12)
    def test_counter_discontinuity_still_halts_an_extended_batch(self):
        frames=[scene(29,"s0")]*2+[scene(28,"s1"),scene(26,"unexpected")]*4
        q,a,_=self.player(frames,[scene(28,"s1"),scene(26,"unexpected")])
        result=q.run(29,12,"test")
        self.assertEqual(result["accepted"],1)
        self.assertEqual(len(a.requests),2)
        self.assertTrue(result["acceptance_unresolved"])
        self.assertIsNone(result["expected_next"])


if __name__ == "__main__":unittest.main()
