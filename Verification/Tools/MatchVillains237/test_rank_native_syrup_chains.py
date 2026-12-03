"""Offline ranking counterexamples; no Android, gameplay or Unity validation."""
import copy
import unittest
from unittest.mock import patch

import numpy as np

from rank_native_syrup import prioritize as original
from rank_native_syrup_chains import prioritize


class ChainRankingTests(unittest.TestCase):
    geometry = dict(x0=50, y0=50, dx=90, dy=90)

    def hsv(self, rows, cols, covered):
        hsv = np.zeros((rows*90+50, cols*90+50, 3), dtype=np.float32)
        for r, c in covered:
            for dx, dy in ((-38,-38), (38,-38), (-38,38), (38,38)):
                x, y = 50+90*c+dx, 50+90*r+dy
                hsv[y-1:y+2, x-1:x+2] = [225,200,150]
        return hsv

    def tap(self, cell, kind):
        return dict(action="known_power_tap", from_cell=list(cell),
                    power_types=[kind], confidence=.95)

    def test_covered_rocket_contact_can_outweigh_isolated_lane(self):
        board = [["PH","PV","B","B"], ["B","B","B","B"],
                 ["B","B","B","PV"], ["B","B","B","B"]]
        hsv = self.hsv(4,4,{(0,0),(0,1),(2,3)})
        chain, isolated = self.tap((0,0),"RocketH"), self.tap((2,3),"RocketV")
        ranked = prioritize(hsv,board,self.geometry,[isolated,chain])
        self.assertIs(ranked[0],chain)
        self.assertEqual(chain["syrup_chain_priority"]["visibly_covered_power_contact_cells"],[[0,1]])

    def test_no_covered_contact_gets_no_invented_future_syrup_source(self):
        board = [["PH","PV","B"], ["B","B","B"], ["B","B","B"]]
        move = self.tap((0,0),"RocketH")
        prioritize(self.hsv(3,3,{(0,0)}),board,self.geometry,[move])
        self.assertEqual(move["syrup_chain_priority"]["bonus"],0)

    def test_mask_holes_never_become_opportunities(self):
        board = [["PH","PV","#"], ["B","#","B"], ["B","B","B"]]
        move = self.tap((0,0),"RocketH")
        prioritize(self.hsv(3,3,{(0,0),(0,1)}),board,self.geometry,[move])
        self.assertNotIn([1,1],move["syrup_chain_priority"]["extra_potential_uncovered_cells"])

    def test_orb_does_not_get_a_remote_footprint_or_activate_other_orb(self):
        board = [["PH","PO","B"], ["B","B","B"], ["B","B","B"]]
        move = self.tap((0,0),"RocketH")
        prioritize(self.hsv(3,3,{(0,0),(0,1)}),board,self.geometry,[move])
        self.assertEqual(move["syrup_chain_priority"]["visible_power_contact_cells"],[])
        self.assertEqual(move["syrup_chain_priority"]["bonus"],0)

    def test_contact_depth_is_bounded_at_two_links(self):
        board = [["PH","PV","B","B"], ["B","PH","PV","B"],
                 ["B","B","PH","PV"], ["B","B","B","B"]]
        move = self.tap((0,0),"RocketH")
        prioritize(self.hsv(4,4,{(0,0),(0,1),(1,1),(1,2),(2,2),(2,3)}),board,self.geometry,[move])
        self.assertEqual(move["syrup_chain_priority"]["visible_power_contact_cells"],[[0,1],[1,1]])

    def test_no_power_contact_preserves_original_order(self):
        board = [["PV","B","B"], ["B","PH","B"], ["B","B","B"]]
        moves = [self.tap((0,0),"RocketV"), self.tap((1,1),"RocketH")]
        hsv = self.hsv(3,3,{(0,0),(1,1)})
        before = original(hsv,board,self.geometry,copy.deepcopy(moves))
        after = prioritize(hsv,board,self.geometry,copy.deepcopy(moves))
        self.assertEqual([m["from_cell"] for m in before],[m["from_cell"] for m in after])
        self.assertTrue(all(m["syrup_chain_priority"]["bonus"]==0 for m in after))

    def test_candidate_membership_is_unchanged_and_no_ordinary_remote_effect(self):
        board = [["B","PV","B"], ["B","B","B"], ["B","B","B"]]
        move = dict(action="ordinary_swap",from_cell=[1,0],to_cell=[1,1],
                    matched_cells=[[1,0],[1,1],[1,2]],confidence=.95)
        ranked = prioritize(self.hsv(3,3,{(0,1),(1,0)}),board,self.geometry,[move])
        self.assertEqual(len(ranked),1)
        self.assertIs(ranked[0],move)
        self.assertEqual(move["syrup_chain_priority"]["visible_power_contact_cells"],[])

    def test_original_returned_membership_and_tie_order_own_fallthrough(self):
        board = [["B","B","B"], ["B","B","B"], ["B","B","B"]]
        first, second, omitted = [dict(action="ordinary_swap",from_cell=[0,c],
                                      confidence=.99-c*.01,
                                      syrup_expansion_priority=dict(score=0,
                                          potential_uncovered_cells=[],
                                          visible_covered_involvement=[])) for c in range(3)]
        # Inversion and omission stand in for any future baseline tie/filter
        # policy. The wrapper must honor the returned list, not re-sort inputs.
        with patch("rank_native_syrup_chains.original_prioritize",return_value=[second,first]):
            ranked = prioritize(self.hsv(3,3,set()),board,self.geometry,[first,second,omitted])
        self.assertEqual([id(move) for move in ranked],[id(second),id(first)])
        self.assertNotIn("syrup_chain_priority",omitted)

    def test_ordinary_endpoints_and_matched_cells_remain_identical(self):
        board = [["B","PV","B"], ["B","B","B"], ["B","B","B"]]
        move = dict(action="ordinary_swap",from_cell=[1,0],to_cell=[1,1],
                    matched_cells=[[1,0],[1,1],[1,2]],confidence=.95)
        before = copy.deepcopy(move)
        ranked = prioritize(self.hsv(3,3,{(0,1),(1,0)}),board,self.geometry,[move])
        self.assertIs(ranked[0],move)
        for key,value in before.items():
            self.assertEqual(move[key],value)

    def test_empty_baseline_returns_without_scanning_board_or_adding_candidates(self):
        with patch("rank_native_syrup_chains.original_prioritize",return_value=[]) as base:
            self.assertEqual(prioritize(None,None,None,[]),[])
        base.assert_called_once_with(None,None,None,[])


if __name__ == "__main__":
    unittest.main()
