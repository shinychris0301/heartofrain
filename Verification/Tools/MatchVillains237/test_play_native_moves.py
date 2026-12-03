"""Offline state/counter/appearance regressions. No device or window calls."""
import copy
import datetime as dt
import json
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch

from PIL import Image

import play_native_moves as M


MOVE = dict(from_cell=[0,0], to_cell=[1,0], from_pixel=[90,508], to_pixel=[90,598],
            matched_cells=[[0,0],[0,1],[0,2]], swap_colors=["B","G"], confidence=.99)


def scene(moves, matrix="A", **changes):
    return dict(moves=moves, matrix=[matrix], picture=None, candidates=[copy.deepcopy(MOVE)],
                has_crates=True, **changes)


class FakeAdapter:
    def __init__(self, scenes):
        self.scenes = list(scenes)
        self.captures, self.states, self.requests = [], {}, []
        self.failure = None

    def capture(self, label):
        if not self.scenes:
            raise M.StopNative("No further fake capture")
        path = str(len(self.captures))
        self.captures.append(label)
        self.states[path] = self.scenes.pop(0)
        return path

    def swipe(self, move, label, expected):
        self.requests.append((copy.deepcopy(move), expected))
        if self.failure:
            raise self.failure
        return {"action_id": "fake", "file": "fake_after"}


class FakeReader:
    def __init__(self, adapter):
        self.adapter = adapter

    def read(self, path):
        s = self.adapter.states[path]
        return dict(status=s.get("status", "read"), moves=s["moves"])


class NativeStateTests(unittest.TestCase):
    def test_shapes_guidance_does_not_require_or_infer_a_modeled_goal(self):
        states=[scene(29)]*4+[scene(28,"B")]*2
        for sample in states:sample["has_crates"]=False
        player,adapter,_=self.player(states);player.objective="shapes"
        self.assertEqual(player.run(29,1,"test")["accepted"],1)
        self.assertTrue(M.planning_targets_remain(dict(has_crates=False,has_violets=False),"shapes"))
    def test_orb_gem_swap_needs_both_opt_ins_and_exact_checked_endpoints(self):
        geometry=dict(x0=90,y0=508,dx=90,dy=90)
        move=dict(action="known_power_gem_swap",from_cell=[0,1],to_cell=[0,0],
                  from_pixel=[180,508],to_pixel=[90,508],power_types=["Orb"],from_gem_color="G")
        sample=dict(cells=[dict(row=0,col=1,symbol="G",confidence=.99),
                           dict(row=0,col=0,power=dict(type="Orb",accepted=True,accepted_tier="strict"))])
        for powers,orbs in ((False,False),(True,False),(False,True)):
            with self.assertRaises(M.StopNative):M.authorize_candidate(move,sample,geometry,powers,orbs)
        M.authorize_candidate(move,sample,geometry,True,True)
        sample["cells"][0]["symbol"]="R"
        with self.assertRaises(M.StopNative):M.authorize_candidate(move,sample,geometry,True,True)

    def test_native_orb_opt_in_still_rejects_orb_taps_and_double_orb(self):
        geometry=dict(x0=90,y0=508,dx=90,dy=90)
        sample=dict(cells=[dict(row=0,col=c,power=dict(type="Orb",accepted=True,accepted_tier="strict")) for c in (0,1)])
        for move in (dict(action="known_power_tap",from_cell=[0,0],from_pixel=[90,508],power_types=["Orb"]),
                     dict(action="known_power_combo",from_cell=[0,0],to_cell=[0,1],from_pixel=[90,508],
                          to_pixel=[180,508],power_types=["Orb","Orb"])):
            with self.assertRaises(M.StopNative):M.authorize_candidate(move,sample,geometry,True,True)
    def test_declared_syrup_can_plan_without_crates(self):
        states = [scene(29)]*4 + [scene(28,"B")]*2
        for s in states:s["has_crates"] = False
        player,adapter,_ = self.player(states);player.objective = "syrup"
        self.assertEqual(player.run(29,1,"test")["accepted"],1)
        self.assertEqual(len(adapter.requests),1)

    def test_reusing_after_pair_keeps_fresh_pretransport_and_after_pairs(self):
        states = ([scene(29,"A")]*4 + [scene(28,"B")]*2
                  + [scene(28,"B")]*2 + [scene(27,"C")]*2
                  + [scene(27,"C")]*2 + [scene(26,"D")]*2)
        player,adapter,rows = self.player(states);player.reuse_after = True
        self.assertEqual(player.run(29,3,"test")["accepted"],3)
        self.assertEqual(len(adapter.captures),14)
        self.assertEqual(sum(r["phase"]=="planning_reuses_checked_after_pair" for r in rows),2)

    def test_cached_after_never_authorizes_a_changed_current_scene(self):
        player,adapter,_ = self.player([scene(29,"A")]*4+[scene(28,"B")]*2+[scene(28,"C")]*2)
        player.reuse_after = True
        result = player.run(29,3,"test")
        self.assertEqual(result["accepted"],1)
        self.assertEqual(len(adapter.requests),1)

    def test_rotation_discards_cached_planning_pair(self):
        player,adapter,rows = self.player([scene(29,"A")]*4+[scene(28,"B")]*2
                                          +[scene(28,"B")]*4+[scene(27,"C")]*2)
        adapter.rotate_before_action = lambda _: (None if not adapter.requests else
                                                  {"previous_session":"one","next_session":"two","inputs_during_gap":0})
        player.reuse_after = player.rotate = True
        self.assertEqual(player.run(29,2,"test")["accepted"],2)
        self.assertEqual(len(adapter.captures),12)
        self.assertTrue(any(r["phase"]=="recording_rotated_before_input" for r in rows))

    def test_rotation_failure_prevents_capture_and_gameplay(self):
        player,adapter,_ = self.player([])
        def failure(_):raise M.StopNative("Source ended abnormally")
        adapter.rotate_before_action = failure;player.rotate = True
        self.assertEqual(player.run(29,3,"test")["observer_requests"],0)
        self.assertEqual(adapter.captures,[])

    def test_ordinary_match_precedes_zero_contact_isolated_power(self):
        zero = {"native_planning_score":0}
        positive = {"native_planning_score":12}
        ordinary = copy.deepcopy(MOVE)
        self.assertEqual(M.merge_actions([positive,zero],[ordinary]),[positive,ordinary,zero])

    def test_air_power_precedes_remote_zero_contact_rocket(self):
        board = [["PV","B","PF"],["B","B","C"]]
        rocket = dict(action="known_power_tap",from_cell=[0,0],power_types=["RocketV"],confidence=.99)
        flyer = dict(action="known_power_tap",from_cell=[0,2],power_types=["Flyer"],confidence=.90)
        self.assertEqual(M.rank_power_actions([rocket,flyer],board)[0],flyer)

    def power_scene(self, moves=29, kind="RocketV", tier="strict"):
        s = scene(moves)
        s["cells"] = [dict(row=0,col=0,power=dict(type=kind,accepted=True,accepted_tier=tier))]
        s["candidates"] = [dict(action="known_power_tap",from_cell=[0,0],from_pixel=[90,508],power_types=[kind])]
        return s

    def test_known_power_requires_opt_in(self):
        player, adapter, _ = self.player([self.power_scene()]*2)
        player.geometry = dict(x0=90,y0=508,dx=90,dy=90)
        self.assertEqual(player.run(29,1,"test")["observer_requests"],0)
        self.assertEqual(adapter.requests,[])

    def test_opted_in_strict_native_power_accepts_exact_decrement(self):
        player, adapter, _ = self.player([self.power_scene()]*4 + [scene(28,"B")]*2)
        player.geometry = dict(x0=90,y0=508,dx=90,dy=90);player.allow_powers = True
        self.assertEqual(player.run(29,1,"test")["accepted"],1)
        self.assertEqual(adapter.requests[0][0]["action"],"known_power_tap")

    def test_unvalidated_or_fallback_power_never_dispatches(self):
        for kind,tier in (("Orb","strict"),("RocketV","fallback_high_margin")):
            player, adapter, _ = self.player([self.power_scene(kind=kind,tier=tier)]*2)
            player.geometry = dict(x0=90,y0=508,dx=90,dy=90);player.allow_powers = True
            self.assertEqual(player.run(29,1,"test")["observer_requests"],0)
            self.assertEqual(adapter.requests,[])

    def test_power_type_change_during_pretransport_blocks_input(self):
        changed = self.power_scene();changed["cells"][0]["power"]["type"] = "Flyer"
        player, adapter, _ = self.player([self.power_scene()]*2 + [changed]*2)
        player.geometry = dict(x0=90,y0=508,dx=90,dy=90);player.allow_powers = True
        self.assertEqual(player.run(29,1,"test")["observer_requests"],0)
        self.assertEqual(adapter.requests,[])

    def test_nonadjacent_power_combo_and_bad_pixel_mapping_block(self):
        g = dict(x0=90,y0=508,dx=90,dy=90)
        s = self.power_scene()
        s["cells"].append(dict(row=0,col=2,power=dict(type="TNT",accepted=True,accepted_tier="strict")))
        combo = dict(action="known_power_combo",from_cell=[0,0],to_cell=[0,2],
                     from_pixel=[90,508],to_pixel=[270,508],power_types=["RocketV","TNT"])
        with self.assertRaises(M.StopNative):M.authorize_candidate(combo,s,g,True)
        tap = s["candidates"][0];tap["from_pixel"] = [91,508]
        with self.assertRaises(M.StopNative):M.authorize_candidate(tap,s,g,True)

    def test_potential_crate_contact_precedes_remote_power_heuristic(self):
        remote = dict(adjacent_crate_cells=[],heuristic_score=30,confidence=.99,from_cell=[0,0],to_cell=[0,1])
        contact = dict(adjacent_crate_cells=[[8,6]],heuristic_score=11,confidence=.95,from_cell=[6,5],to_cell=[6,6])
        self.assertEqual(M.prioritize_crate_contacts([remote,contact]),[contact,remote])

    def player(self, scenes):
        adapter = FakeAdapter(scenes)
        rows = []
        player = M.BoundedNativePlayer(adapter, FakeReader(adapter),
                                       lambda path: copy.deepcopy(adapter.states[path]), {}, rows.append,
                                       sleep=lambda _: None,
                                       stable=lambda a,b: a["matrix"] == b["matrix"])
        return player, adapter, rows

    def test_exact_decrement_with_two_stable_scenes(self):
        player, adapter, rows = self.player([scene(29)]*4 + [scene(28,"B")]*2)
        result = player.run(29,1,"test")
        self.assertEqual(result["accepted"],1)
        self.assertEqual(result["expected_next"],28)
        self.assertFalse(result["acceptance_unresolved"])
        self.assertEqual(len(adapter.requests),1)
        self.assertEqual(len(adapter.captures),6)

    def test_batch_is_limited_to_three_accepted_swaps(self):
        scenes = []
        for i, value in enumerate((29,28,27)):
            scenes += [scene(value,str(i))]*4 + [scene(value-1,str(i+1))]*2
        player, adapter, _ = self.player(scenes)
        self.assertEqual(player.run(29,3,"test")["accepted"],3)
        self.assertEqual(len(adapter.requests),3)
        with self.assertRaises(M.StopNative):
            player.run(26,4,"invalid")
        self.assertEqual(len(adapter.requests),3)

    def test_counter_abstention_before_input(self):
        player, adapter, _ = self.player([scene(None,status="unreadable")])
        result = player.run(29,1,"test")
        self.assertEqual(adapter.requests,[])
        self.assertEqual(result["accepted"],0)

    def test_unexpected_before_counter_blocks_input(self):
        player, adapter, _ = self.player([scene(28)])
        self.assertEqual(player.run(29,1,"test")["observer_requests"],0)
        self.assertEqual(adapter.requests,[])

    def test_pretransport_counter_change_blocks_input(self):
        player, adapter, _ = self.player([scene(29)]*2 + [scene(28)])
        self.assertEqual(player.run(29,1,"test")["observer_requests"],0)
        self.assertEqual(adapter.requests,[])

    def test_same_counter_changed_board_blocks_input(self):
        player, adapter, _ = self.player([scene(29,"A")]*2 + [scene(29,"B")]*2)
        self.assertEqual(player.run(29,1,"test")["accepted"],0)
        self.assertEqual(adapter.requests,[])

    def test_pretransport_candidate_disappearance_blocks_input(self):
        empty = scene(29);empty["candidates"] = []
        player, adapter, _ = self.player([scene(29)]*2 + [empty]*2)
        self.assertEqual(player.run(29,1,"test")["accepted"],0)
        self.assertEqual(adapter.requests,[])

    def test_ignored_action_stops_without_another_request(self):
        player, adapter, _ = self.player([scene(29)]*10)
        result = player.run(29,3,"test")
        self.assertEqual(len(adapter.requests),1)
        self.assertEqual(result["accepted"],0)
        self.assertTrue(result["acceptance_unresolved"])
        self.assertIsNone(result["expected_next"])

    def test_after_wrong_counter_can_settle_but_cannot_force_acceptance(self):
        player, adapter, _ = self.player([scene(29)]*4 + [scene(29),scene(28,"B"),scene(28,"B")])
        self.assertEqual(player.run(29,1,"test")["accepted"],1)
        self.assertEqual(len(adapter.requests),1)

    def test_two_move_decrement_is_not_accepted_as_one(self):
        player, adapter, _ = self.player([scene(29)]*4 + [scene(27,"B")]*6)
        result = player.run(29,3,"test")
        self.assertEqual(result["accepted"],0)
        self.assertEqual(len(adapter.requests),1)

    def test_observer_error_does_not_claim_zero_transport(self):
        player, adapter, _ = self.player([scene(29)]*4)
        adapter.failure = M.StopNative("Observer failed; transport may have completed")
        result = player.run(29,3,"test")
        self.assertEqual(result["observer_requests"],1)
        self.assertEqual(result["observer_completed_requests"],0)
        self.assertTrue(result["acceptance_unresolved"])
        self.assertIsNone(result["expected_next"])

    def test_unknown_cell_before_input_blocks_batch(self):
        player, adapter, _ = self.player([scene(29)])
        def unknown(_):raise M.StopNative("Unrecognized cell")
        player.inspect = unknown
        self.assertEqual(player.run(29,3,"test")["observer_requests"],0)
        self.assertEqual(adapter.requests,[])

    def test_power_candidate_is_never_dispatched(self):
        power = scene(29);power["candidates"][0]["swap_colors"] = ["PV","B"]
        player, adapter, _ = self.player([power]*2)
        self.assertEqual(player.run(29,3,"test")["observer_requests"],0)
        self.assertEqual(adapter.requests,[])

    def test_terminal_no_crates_requires_review(self):
        terminal = scene(29);terminal["has_crates"] = False
        player, adapter, _ = self.player([terminal]*2)
        self.assertEqual(player.run(29,3,"test")["observer_requests"],0)
        self.assertEqual(adapter.requests,[])


class AppearanceTests(unittest.TestCase):
    class Blockers:
        native_validated=True
        native_validation_evidence=[]
        allow_fallback=False
        def classify(self,picture,x,y,size):
            return dict(accepted=x==180,strict_feature_match=x==180,accepted_tier="strict",
                        native_validated=True,confidence=.96,family="Coin")

    def test_explicit_native_blocker_is_unswappable_even_if_it_looks_like_a_gem(self):
        sample=M.NativeInspector(self.geometry,self.source,powers=self.Powers(),allow_blockers=True,
                                 blockers=self.Blockers(),objective="obstacles")(self.source)
        self.assertEqual(sample["matrix"],["PV U B"])
        self.assertTrue(sample["has_blockers"])
        self.assertEqual(sample["candidates"],[])

    def test_unadmitted_legacy_family_cannot_fall_through_to_ordinary_gem(self):
        bank=self.Blockers();original=bank.classify
        def classify(*args):
            result=original(*args)
            if result["accepted"]:result.update(accepted=False,native_validated=False,family="GhostBox")
            return result
        bank.classify=classify
        with self.assertRaisesRegex(M.StopNative,"native family validation"):
            M.NativeInspector(self.geometry,self.source,powers=self.Powers(),allow_blockers=True,
                              blockers=bank,objective="obstacles")(self.source)

    def test_blocker_guidance_requires_native_admission_and_explicit_opt_in(self):
        with self.assertRaises(M.StopNative):M.NativeInspector(self.geometry,self.source,powers=self.Powers(),objective="obstacles")
        bank=self.Blockers();bank.native_validated=False
        with self.assertRaises(M.StopNative):
            M.NativeInspector(self.geometry,self.source,powers=self.Powers(),allow_blockers=True,blockers=bank)
    def test_double_crate_bank_is_only_an_unknown_cell_fallback(self):
        class Crates:
            native_validated=True
            allow_fallback=False
            calls=0
            def classify(self,*_):
                self.calls+=1
                return dict(accepted=True,accepted_tier="strict",native_validated=True,confidence=.96)
        bank=Crates()
        inspector=M.NativeInspector(self.geometry,self.source,powers=self.Powers(),double_crates=bank)
        self.assertEqual(inspector(self.source)["matrix"],["PV B B"])
        self.assertEqual(bank.calls,0)
        purple=self.directory/"purple.png";Image.new("RGB",(900,1600),(110,20,150)).save(purple)
        class NoPowers:
            allow_fallback=False
            def classify(self,*_):return dict(accepted=False,template_distance=1.)
        sample=M.NativeInspector(self.geometry,purple,powers=NoPowers(),double_crates=bank)(purple)
        self.assertEqual(sample["matrix"],["A A A"])
        self.assertEqual(sample["candidates"],[])
    def setUp(self):
        self.cache = (M.ROOT / ".verification-cache/MatchVillains237/NativeMoveTests").resolve()
        self.cache.mkdir(parents=True,exist_ok=True)
        self.tmp = tempfile.TemporaryDirectory(dir=self.cache)
        self.directory = Path(self.tmp.name).resolve()
        self.source = self.directory / "reference.png"
        Image.new("RGB",(900,1600),(0,60,255)).save(self.source)
        self.geometry = dict(rows=1,cols=3,x0=90,y0=508,dx=90,dy=90,radius=29)

    def tearDown(self):
        self.assertTrue(self.directory.is_relative_to(self.cache) and self.directory != self.cache)
        self.tmp.cleanup()

    class Powers:
        allow_fallback = False
        def classify(self,picture,x,y,size):
            return (dict(accepted=True,type="RocketV",symbol="PV",confidence=.99,template_distance=.01,accepted_tier="strict")
                    if x == 90 else dict(accepted=False,template_distance=1.))

    class Violets:
        allow_fallback = False
        native_validated = True
        def classify(self,picture,x,y,size):
            return dict(accepted=x==180,accepted_tier="strict",native_validated=True,confidence=.96)

    def test_native_violet_is_unswappable_even_when_ordinary_classifier_sees_blue(self):
        sample=M.NativeInspector(self.geometry,self.source,powers=self.Powers(),
                                 allow_violets=True,violets=self.Violets(),objective="violet")(self.source)
        self.assertEqual(sample["matrix"],["PV V B"])
        self.assertTrue(sample["has_violets"])
        self.assertEqual(sample["candidates"],[])

    def test_violet_opt_in_rejects_bank_without_native_validation(self):
        bank=self.Violets();bank.native_validated=False
        with self.assertRaises(M.StopNative):
            M.NativeInspector(self.geometry,self.source,powers=self.Powers(),allow_violets=True,violets=bank)
        with self.assertRaises(M.StopNative):
            M.NativeInspector(self.geometry,self.source,powers=self.Powers(),objective="violet")

    def test_mixed_violet_planning_stops_only_after_both_visible_appearances_are_gone(self):
        self.assertTrue(M.planning_targets_remain(dict(has_crates=True,has_violets=False),"violet"))
        self.assertTrue(M.planning_targets_remain(dict(has_crates=False,has_violets=True),"violet"))
        self.assertFalse(M.planning_targets_remain(dict(has_crates=False,has_violets=False),"violet"))

    def test_known_power_overrides_gem_color_and_is_unswappable(self):
        inspector = M.NativeInspector(self.geometry,self.source,powers=self.Powers())
        sample = inspector(self.source)
        self.assertEqual(sample["matrix"][0].split()[0],"PV")
        self.assertEqual(sample["candidates"],[])

    def test_inspector_power_opt_in_adds_only_known_native_actions(self):
        inspector = M.NativeInspector(self.geometry,self.source,powers=self.Powers(),allow_powers=True)
        self.assertEqual(inspector(self.source)["candidates"][0]["action"],"known_power_tap")
        powers = self.Powers();original = powers.classify
        def orb(*args):
            result = original(*args)
            if result["accepted"]:result.update(type="Orb",symbol="PO")
            return result
        powers.classify = orb
        self.assertEqual(M.NativeInspector(self.geometry,self.source,powers=powers,allow_powers=True)(self.source)["candidates"],[])

    def test_guarded_cli_routes_power_tap_and_combo_without_menu_actions(self):
        target = M.BlueStacksTarget("127.0.0.1:6610",1,r"C:\BlueStacks\HD-Player.exe",1,
                                    "dd089020-8abf-40bf-b4d5-b71fde84af1d",self.directory/"hold.json")
        adapter = M.GuardedCLI(target,self.directory/"adb.exe")
        with patch.object(adapter,"call",return_value={"action_id":"fake"}) as call:
            adapter.swipe(dict(action="known_power_tap",from_pixel=[90,508]),"test",29)
            self.assertEqual(call.call_args.args[0][:3],["tap",90,508])
            adapter.swipe(dict(action="known_power_combo",from_pixel=[90,508],to_pixel=[180,508]),"test",28)
            self.assertEqual(call.call_args.args[0][:6],["swipe",90,508,180,508,350])
            with self.assertRaises(M.StopNative):adapter.swipe(dict(action="menu"),"test",28)
            self.assertEqual(call.call_count,2)

    def test_strict_power_below_swap_confidence_stays_blocked(self):
        powers = self.Powers()
        original = powers.classify
        def classify(*args):
            result = original(*args)
            if result["accepted"]:result["confidence"] = .86
            return result
        powers.classify = classify
        inspector = M.NativeInspector(self.geometry,self.source,powers=powers)
        self.assertEqual(inspector(self.source)["matrix"][0].split()[0],"PV")
        self.assertEqual(inspector(self.source)["candidates"],[])

    def test_explicit_unknown_blocks_even_if_it_looks_like_a_gem(self):
        inspector = M.NativeInspector(self.geometry,self.source,unknown={(0,0)},powers=self.Powers())
        self.assertEqual(inspector(self.source)["matrix"][0].split()[0],"X")

    def test_changed_unknown_appearance_requires_new_review(self):
        inspector = M.NativeInspector(self.geometry,self.source,unknown={(0,0)},powers=self.Powers())
        p = self.directory / "changed.png"
        Image.new("RGB",(900,1600),(255,0,0)).save(p)
        with self.assertRaises(M.StopNative):inspector(p)

    def test_unknown_exclusion_overlap_and_caption_geometry_rejected(self):
        with self.assertRaises(M.StopNative):
            M.NativeInspector(self.geometry,self.source,unknown={(0,0)},excluded={(0,0)},powers=self.Powers())
        with self.assertRaises(M.StopNative):
            M.NativeInspector({**self.geometry,"y0":24},self.source,powers=self.Powers())

    def test_flat_empty_requires_opt_in_and_is_not_targeted(self):
        class NoPowers:
            allow_fallback = False
            def classify(self,*_):return dict(accepted=False,template_distance=1.)
        gray = self.directory / "gray.png"
        Image.new("RGB",(900,1600),(180,180,190)).save(gray)
        with self.assertRaises(M.StopNative):M.NativeInspector(self.geometry,gray,powers=NoPowers())(gray)
        sample = M.NativeInspector(self.geometry,gray,powers=NoPowers(),allow_empty=True)(gray)
        self.assertEqual(sample["matrix"],[". . ."])
        self.assertEqual(sample["candidates"],[])

    def test_painted_empty_bank_is_only_enabled_for_opted_in_syrup(self):
        class EmptyBank:
            def classify(self,*_):return dict(accepted=True,confidence=.96)
        class NoPowers:
            allow_fallback = False
            def classify(self,*_):return dict(accepted=False,template_distance=1.)
        painted=self.directory/"painted.png";Image.new("RGB",(900,1600),(90,25,80)).save(painted)
        with patch.object(M,"KnownEmptySyrup",return_value=EmptyBank()) as factory:
            inspector=M.NativeInspector(self.geometry,painted,powers=NoPowers(),allow_empty=True,objective="syrup")
            sample=inspector(painted)
            self.assertEqual(sample["matrix"],["E E E"])
            self.assertEqual(sample["candidates"],[])
            self.assertEqual(factory.call_count,1)
        inspector=M.NativeInspector(self.geometry,painted,powers=NoPowers(),allow_empty=True,objective="crate")
        self.assertIsNone(inspector.empty_syrup)

    def test_guarded_cli_rejects_capture_outside_bound_boot(self):
        target = M.BlueStacksTarget("127.0.0.1:6610",1,r"C:\BlueStacks\HD-Player.exe",1,
                                    "dd089020-8abf-40bf-b4d5-b71fde84af1d",self.directory/"hold.json")
        adapter = M.GuardedCLI(target,self.directory/"adb.exe")
        with patch.object(adapter,"call",return_value={"file":str(self.source)}), self.assertRaises(M.StopNative):
            adapter.capture("test")

    def test_guarded_cli_carries_an_explicit_dedicated_server_to_every_observer_call(self):
        target=M.BlueStacksTarget("127.0.0.1:6610",1,r"C:\BlueStacks\HD-Player.exe",1,
                                  "dd089020-8abf-40bf-b4d5-b71fde84af1d",self.directory/"hold.json")
        adapter=M.GuardedCLI(target,self.directory/"adb.exe",server_port=5041)
        self.assertEqual(adapter.prefix[-2:],["--adb-server-port","5041"])
        self.assertEqual(adapter.server_port,5041)
        with self.assertRaises(M.StopNative):M.GuardedCLI(target,self.directory/"adb.exe",server_port=0)

    def rotation_adapter(self,elapsed=20,status="recording"):
        hold = self.directory / "hold.json"
        boot = "dd089020-8abf-40bf-b4d5-b71fde84af1d"
        hold.write_text(json.dumps(dict(state="RELEASED",target_serial="127.0.0.1:6610",boot_id=boot,
                                        host_pid=1,guest_capture_allowed=True,guest_input_allowed=True)))
        target = M.BlueStacksTarget("127.0.0.1:6610",1,r"C:\BlueStacks\HD-Player.exe",1,boot,hold)
        adapter = M.GuardedCLI(target,self.directory/"adb.exe");adapter.out = self.directory/"source";adapter.out.mkdir()
        state = dict(bluestacks_target=target.record(),status=status,native_ready=True,pending={"file":"mock"},
                     health_utc=dt.datetime.now(dt.timezone.utc).isoformat(),session="20261109T090000_123456789",
                     segment_launch_monotonic=100.)
        (adapter.out/("VideoState_bluestacks_"+boot+".json")).write_text(json.dumps(state))
        return adapter

    def test_rotation_leaves_healthy_headroom_source_running(self):
        adapter = self.rotation_adapter()
        with patch.object(M.time,"monotonic",return_value=120.),patch.object(adapter,"call") as call:
            self.assertIsNone(adapter.rotate_before_action("test"))
        call.assert_not_called()

    def test_rotation_finalizes_before_starting_new_source(self):
        adapter = self.rotation_adapter()
        with patch.object(M.time,"monotonic",return_value=250.), \
                patch.object(adapter,"call",side_effect=[dict(status="stopped",pending=None),
                                                        dict(native_ready=True,session="new")]) as call:
            result = adapter.rotate_before_action("test")
        self.assertEqual(call.call_args_list[0].args[0],["video-stop"])
        self.assertEqual(call.call_args_list[1].args[0][0],"video-start")
        self.assertEqual(result["inputs_during_gap"],0)

    def test_rotation_does_not_restart_an_error_or_unfinalized_source(self):
        adapter = self.rotation_adapter(status="error")
        with patch.object(M.time,"monotonic",return_value=250.),patch.object(adapter,"call") as call, \
                self.assertRaises(M.StopNative):adapter.rotate_before_action("test")
        call.assert_not_called()
        p = adapter.out/("VideoState_bluestacks_"+adapter.target.boot_id+".json")
        state=json.loads(p.read_text());state["status"]="recording";p.write_text(json.dumps(state))
        with patch.object(M.time,"monotonic",return_value=250.), \
                patch.object(adapter,"call",return_value=dict(status="error",pending={"file":"unrecovered"})) as call, \
                self.assertRaises(M.StopNative):adapter.rotate_before_action("test")
        self.assertEqual(call.call_count,1)


class NativeArmadilloEvidenceTests(unittest.TestCase):
    def test_reviewed_actor_template_follows_recorded_drop_without_swapping_it(self):
        root = Path(__file__).resolve().parents[3]
        screens = root / ("Verification/Evidence/MatchVillains237/ADBBlueStacks/"
                          "Boot_2e610b82-875d-436e-8639-e27593ed64d9/Screens")
        first = screens / "20261111T151114_550464300_BS_L051_SelectRed_after.png"
        second = screens / "20261111T151325_785277400_BS_L051_CrateBatch1_1_after_retry_4.png"
        later_screens = root / ("Verification/Evidence/MatchVillains237/ADBBlueStacks/"
                                "Boot_aac4cef0-cadc-4f31-8864-59796380a4c5/Screens")
        animated = later_screens / "20261111T202935_867794300_BS_L051_CrateBatch4_3_before_4.png"
        geometry = dict(rows=9, cols=9, x0=90, y0=508, dx=90, dy=90, radius=29)
        inspector = M.NativeInspector(geometry, first, allow_powers=True,
                                      allow_empty=True, allow_native_vacancies=True,
                                      actor_reference=first, actor_cell=(0, 0))
        for path, expected in ((first, (0, 0)), (second, (1, 0)), (animated, (5, 0))):
            scene = inspector(path)
            actors = [(cell["row"], cell["col"]) for cell in scene["cells"]
                      if cell.get("reason") == "unique_reviewed_unswappable_actor"]
            self.assertEqual(actors, [expected])
            self.assertEqual(scene["matrix"][expected[0]].split()[expected[1]], "X")
            self.assertTrue(all(expected not in (tuple(move.get("from_cell", ())), tuple(move.get("to_cell", ())))
                                for move in scene["candidates"]))


if __name__ == "__main__":
    unittest.main()
