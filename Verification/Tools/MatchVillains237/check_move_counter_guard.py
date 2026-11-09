"""Offline counter restriction checks; no window, capture backend or input calls."""
from argparse import Namespace
import hashlib
import json
from pathlib import Path
from unittest.mock import patch

import play_visual_moves as play


class Reader:
    def __init__(self,moves,status="read"):self.moves=moves;self.status=status
    def read(self,path):return dict(status=self.status,moves=self.moves,file=str(path))


def run():
    checks=[]
    def check(name,result):
        if not result:raise AssertionError(name)
        checks.append(name)
    def rejects(name,call):
        try:call()
        except play.MoveCounterFailure:checks.append(name);return
        raise AssertionError(name)
    guard=play.MoveCounterGuard(2,Reader(2))
    check("initial_reviewed_counter_exact_match",guard.check("mock")["moves"]==2)
    for name,value,status,after in (
        ("old_higher_counter_rejected",8,"read",False),
        ("unexpected_lower_before_counter_rejected",1,"read",False),
        ("reader_abstention_rejected",None,"unreadable",False),
        ("unchanged_after_counter_rejected",2,"read",True),
        ("increased_after_counter_rejected",3,"read",True),
        ("negative_after_counter_rejected",-1,"read",True)):
        guard.reader=Reader(value,status);rejects(name,lambda:guard.check("mock",after))
    guard.reader=Reader(1)
    check("strict_decrement_allowed_after_action",guard.check("mock",True)["moves"]==1)
    guard.commit(1);check("accepted_stable_after_reduces_next_expected_counter",guard.expected==1)
    guard.reader=Reader(2);rejects("rollback_after_commit_rejected",lambda:guard.check("mock"))
    guard.reader=Reader(0);guard.check("mock",True);guard.commit(0)
    rejects("zero_counter_blocks_next_input_phase",lambda:guard.check("mock"))
    rejects("old_lower_state_cannot_impersonate_one_move_after_continue",lambda:play.MoveCounterGuard(5,Reader(2)).check("mock",True))

    root=Path(__file__).resolve().parents[3]
    screens=root/"Verification/Evidence/MatchVillains237/Windows/Screens"
    fresh=screens/"20261108T224114_833439900_L024_A2_BackgroundFreshnessProbe_4.png"
    old=screens/"20261108T222907_963327100_L024_A2_BG_A15_YellowFour_GhostFront_before.png"
    actual=play.MoveCounterGuard(2)
    check("retained_reviewed_two_moves_read",actual.check(fresh)["moves"]==2)
    rejects("retained_known_old_eight_moves_rejected",lambda:actual.check(old))
    class Target:
        def verify(self):return (567,934)
    sample=dict(path=str(fresh),matrix=["G R B"],sha256=hashlib.sha256(fresh.read_bytes()).hexdigest())
    with patch.object(play.observe,"capture",return_value=str(fresh)),patch.object(play,"record"), \
         patch.object(play,"stable_pair",return_value=True),patch.object(play.time,"sleep",return_value=None), \
         patch.object(play,"inspect",return_value=dict(sample)) as inspect:
        args=Namespace(min_confidence=.85,move_counter_guard=play.MoveCounterGuard(2,Reader(8)))
        rejects("stale_counter_stops_before_board_inspection",lambda:play.get_stable(Target(),args,{},set(),"mock","mock"))
        check("stale_sample_never_reaches_board_planner",inspect.call_count==0)
        args.move_counter_guard=play.MoveCounterGuard(2,Reader(1))
        play.get_stable(Target(),args,{},set(),"mock","mock",after_action=True)
        check("settled_after_phase_commits_strictly_lower_counter",args.move_counter_guard.expected==1)
        class DelayedReader:
            values=[2,1,1]
            def read(self,path):
                value=self.values.pop(0) if len(self.values)>1 else self.values[0]
                return dict(status="read",moves=value,file=str(path))
        args.move_counter_guard=play.MoveCounterGuard(2,DelayedReader())
        play.get_stable(Target(),args,{},set(),"mock","mock",after_action=True)
        check("after_phase_retries_wrong_counter_then_requires_two_correct_frames",args.move_counter_guard.expected==1)
        args.move_counter_guard=play.MoveCounterGuard(2,Reader(2));clock=[0.0]
        def tick():clock[0]+=.25;return clock[0]
        with patch.object(play.time,"monotonic",side_effect=tick):
            try:play.get_stable(Target(),args,{},set(),"mock","mock",after_action=True)
            except play.StopPlay:check("after_phase_timeout_keeps_expected_counter_uncommitted",args.move_counter_guard.expected==2)
            else:raise AssertionError("Unchanged after counter accepted")
    out=root/"Verification/Evidence/MatchVillains237/Setup/MoveCounterGuardValidation.json"
    out.write_text(json.dumps(dict(status="passed",checks=checks,
        source_fixtures=[dict(file=str(p.relative_to(root)),sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for p in (fresh,old)],
        qualification="Offline advisory screenshot restriction only; does not establish capture freshness, native state, game acceptance or completion"),indent=2)+"\n",encoding="utf-8")
    print(json.dumps(dict(status="passed",checks=len(checks),receipt=str(out))))


if __name__=="__main__":run()
