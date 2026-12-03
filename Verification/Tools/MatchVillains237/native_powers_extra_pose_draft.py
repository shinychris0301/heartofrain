"""Offline proposal for two source-bound native power pose variants.

Strict appearance comparison only. No source bank, threshold, activation rule,
input, capture or live controller is changed by importing this draft.
"""
from __future__ import annotations

import hashlib

from PIL import Image

from native_powers import EVIDENCE
from native_powers_hint import HintPosePowers
from play_visual_moves import patch_feature


ADDITIONAL_POSES = (
    ("Orb", "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T120659_725872600_BS_L008_Q02_TempLeftExclusion_5_before_0.png",
     "a0edf10901f9c58cb74a83f0dbd7c23abe6ad21bdcf971ec2946cd144f62cc4a", (720, 1090), (7, 7),
     "reviewed_native_Orb_glow_tilt_and_neighbor_hint_context"),
    ("TNT", "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T133943_530346600_BS_L013_Q02_FullNative_Syrup_7_after_retry_4.png",
     "50b3e4e057614ac9621d3d66b141579c89ea8e13092939b81eff5bae694f9a2b", (90, 688), (3, 0),
     "reviewed_native_TNT_on_Syrup_adjacent_RocketH_context"),
)


class ExtraPosePowers(HintPosePowers):
    def __init__(self, allow_fallback=False):
        super().__init__(allow_fallback=allow_fallback)
        self.additional_pose_evidence = []
        for kind, filename, expected, center, cell, variant in ADDITIONAL_POSES:
            path = EVIDENCE/filename
            if hashlib.sha256(path.read_bytes()).hexdigest() != expected:
                raise ValueError("Pinned extra power pose source changed")
            picture = Image.open(path).convert("RGB")
            if picture.size != (900, 1600):
                raise ValueError("Pinned extra power pose geometry changed")
            evidence = dict(type=kind, file=filename, sha256=expected, center=list(center),
                            cell=list(cell), cell_size=90, variant=variant,
                            scope="Full-cell observed appearance only; no activation or animation-phase inference")
            self.templates.append(dict(kind=kind, feature=patch_feature(picture, *center, 90), evidence=evidence))
            self.additional_pose_evidence.append(evidence)
            result = self.classify(picture, *center, 90)
            if not result["accepted"] or result["accepted_tier"] != "strict" or result["type"] != kind:
                raise ValueError("Extra power pose fails strict type comparison")
