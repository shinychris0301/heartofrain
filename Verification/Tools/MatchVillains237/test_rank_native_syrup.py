"""Synthetic screenshot-corner planning tests, not game rules or device tests."""
import unittest
import numpy as np
from rank_native_syrup import prioritize


class RankingTests(unittest.TestCase):
    def hsv(self,covered):
        picture = np.zeros((360,360,3),dtype=np.float32)
        for r,c in covered:
            x,y=50+90*c,50+90*r
            for dx,dy in ((-38,-38),(38,-38),(-38,38),(38,38)):
                picture[y+dy-1:y+dy+2,x+dx-1:x+dx+2]=[225,200,150]
        return picture
    def test_power_reaching_uncovered_edge_precedes_covered_lane(self):
        g=dict(x0=50,y0=50,dx=90,dy=90);b=[["B"]*3 for _ in range(3)]
        covered={(r,c) for r in range(3) for c in range(2)}
        vertical=dict(action="known_power_tap",from_cell=[1,0],power_types=["RocketV"],confidence=.99)
        horizontal=dict(action="known_power_tap",from_cell=[1,1],power_types=["RocketH"],confidence=.95)
        self.assertEqual(prioritize(self.hsv(covered),b,g,[vertical,horizontal])[0],horizontal)
        self.assertEqual(horizontal["syrup_expansion_priority"]["potential_uncovered_cells"],[[1,2]])
    def test_ordinary_crossing_paint_boundary_precedes_deep_center_match(self):
        g=dict(x0=50,y0=50,dx=90,dy=90);b=[["B"]*3 for _ in range(3)]
        a=dict(action="ordinary_swap",from_cell=[0,0],to_cell=[1,0],matched_cells=[[0,0],[1,0]],confidence=.99)
        c=dict(action="ordinary_swap",from_cell=[1,1],to_cell=[1,2],matched_cells=[[1,0],[1,1],[1,2]],confidence=.95)
        self.assertEqual(prioritize(self.hsv({(r,k) for r in range(3) for k in range(2)}),b,g,[a,c])[0],c)
    def test_outside_mask_is_never_a_new_floor_opportunity(self):
        g=dict(x0=50,y0=50,dx=90,dy=90);b=[["#","B"],["B","B"]]
        a=dict(action="known_power_tap",from_cell=[1,0],power_types=["RocketV"],confidence=.99)
        prioritize(self.hsv({(1,0)}),b,g,[a])
        self.assertEqual(a["syrup_expansion_priority"]["potential_uncovered_cells"],[])
    def test_mixed_board_keeps_crate_contacts_when_floor_already_looks_covered(self):
        g=dict(x0=50,y0=50,dx=90,dy=90);b=[["PH","C"],["PV","B"]]
        a=dict(action="known_power_tap",from_cell=[0,0],power_types=["RocketH"],confidence=.9)
        v=dict(action="known_power_tap",from_cell=[1,0],power_types=["RocketV"],confidence=.99)
        self.assertEqual(prioritize(self.hsv({(0,0),(0,1),(1,0),(1,1)}),b,g,[v,a])[0],a)


if __name__ == "__main__":unittest.main()
