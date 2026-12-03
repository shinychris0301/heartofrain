"""Offline appearance/authorization regression; no guest calls."""
import unittest
from unittest.mock import patch

from PIL import Image, ImageEnhance

import play_native_moves as core
from native_blockers import EVIDENCE, KnownBlockers
from native_vacant_wells import KnownVacantWells, TEMPLATES


class NativeVacantWellsTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.blockers = KnownBlockers()
        cls.bank = KnownVacantWells(cls.blockers)
        cls.path = EVIDENCE/TEMPLATES[1].file
        cls.picture = Image.open(cls.path).convert("RGB")
        cls.geometry = dict(rows=8,cols=9,x0=90,y0=548,dx=90,dy=90,radius=29)
        cls.vacant = {(1,3),(2,2),(2,3),(2,6),(5,3),(5,5),(6,2),(6,3)}

    def test_current_scene_vacant_cells_pass_and_other_cells_reject(self):
        for r in range(8):
            for c in range(9):
                result = self.bank.classify(self.picture,90+90*c,548+90*r)
                self.assertEqual(result["accepted"],(r,c) in self.vacant,(r,c,result))

    def test_dim_wells_do_not_become_accepted_empty_cells(self):
        for factor in (.5,.8):
            picture=ImageEnhance.Brightness(self.picture).enhance(factor)
            for r,c in self.vacant:
                self.assertFalse(self.bank.classify(picture,90+90*c,548+90*r)["accepted"])

    def test_unsupported_size_nonfinite_and_edge_queries_reject(self):
        for picture,x,y,size in ((self.picture.resize((450,800)),180,320,45),
                                  (self.picture,float("nan"),700,90),
                                  (self.picture,270,700,float("inf")),
                                  (self.picture,20,700,90),
                                  (self.picture,270,700,200)):
            self.assertFalse(self.bank.classify(picture,x,y,size)["accepted"])

    def test_source_geometry_change_blocks_bank_creation(self):
        with patch.object(self.blockers,"_picture",return_value=Image.new("RGB",(450,800))):
            with self.assertRaises(ValueError):KnownVacantWells(self.blockers)

    def test_both_opt_ins_required_for_factory(self):
        for blockers,empty in ((False,False),(True,False),(False,True)):
            with patch.object(core,"KnownVacantWells",side_effect=AssertionError("must not instantiate")):
                inspector=core.NativeInspector(self.geometry,self.path,allow_blockers=blockers,allow_empty=empty,
                                               blockers=self.blockers)
                self.assertIsNone(inspector.vacant_wells)

    def test_full_board_adds_no_candidate_and_never_targets_well(self):
        baseline=core.NativeInspector(self.geometry,self.path,unknown=self.vacant,
                    allow_blockers=True,blockers=self.blockers,allow_powers=True,allow_orbs=True,
                    objective="obstacles")(self.path)
        with patch.object(self.bank,"classify",wraps=self.bank.classify) as classify:
            current=core.NativeInspector(self.geometry,self.path,allow_blockers=True,allow_empty=True,
                        blockers=self.blockers,vacant_wells=self.bank,allow_powers=True,allow_orbs=True,
                        objective="obstacles")(self.path)
            self.assertEqual(classify.call_count,len(self.vacant))
        self.assertEqual(current["candidates"],baseline["candidates"])
        self.assertEqual(len(current["cells"]),72)
        self.assertEqual({(c["row"],c["col"]) for c in current["cells"] if c.get("vacant_well")},self.vacant)
        for move in current["candidates"]:
            self.assertNotIn(tuple(move["from_cell"]),self.vacant)
            if "to_cell"in move:self.assertNotIn(tuple(move["to_cell"]),self.vacant)
            self.assertFalse(set(map(tuple,move.get("matched_cells",[])))&self.vacant)

    def test_no_opt_in_retains_unknown_abstention(self):
        for blockers,empty in ((True,False),(False,True)):
            inspector=core.NativeInspector(self.geometry,self.path,allow_blockers=blockers,allow_empty=empty,
                                           blockers=self.blockers)
            with self.assertRaises(core.StopNative):inspector(self.path)

    def test_non_strict_vacant_result_stops_inspection(self):
        with patch.object(self.bank,"classify",return_value=dict(accepted=True,accepted_tier="fallback",confidence=.99)):
            inspector=core.NativeInspector(self.geometry,self.path,allow_blockers=True,allow_empty=True,
                                            blockers=self.blockers,vacant_wells=self.bank)
            with self.assertRaises(core.StopNative):inspector(self.path)

    def test_l022_outer_frame_variant_keeps_authored_mask_and_candidate_set(self):
        path=EVIDENCE/TEMPLATES[-1].file
        geometry=dict(rows=11,cols=9,x0=90,y0=418,dx=90,dy=90,radius=29)
        excluded={(r,c)for r in (9,10)for c in (0,1,4,7,8)}
        options=dict(excluded=excluded,allow_blockers=True,blockers=self.blockers,
                     allow_powers=True,allow_orbs=True,objective="obstacles")
        baseline=core.NativeInspector(geometry,path,unknown={(7,0)},**options)(path)
        current=core.NativeInspector(geometry,path,allow_empty=True,vacant_wells=self.bank,**options)(path)
        self.assertEqual(current["candidates"],baseline["candidates"])
        self.assertEqual({(c["row"],c["col"])for c in current["cells"]if c.get("vacant_well")},{(7,0)})
        self.assertEqual(sum(c["symbol"]!="#"for c in current["cells"]),89)


if __name__=="__main__":unittest.main()
