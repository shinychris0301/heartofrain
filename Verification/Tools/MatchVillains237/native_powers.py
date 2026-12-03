"""Strict appearance-only extension for a retained native Orb variant.

Only supplied screenshot files are read. No device/window APIs or inputs.
This module identifies/block-marks PO; automatic activation admission belongs
to the caller's separately reviewed rules and is not changed here.
"""
from __future__ import annotations

import hashlib
from pathlib import Path

from PIL import Image

from play_visual_moves import KnownPowers, patch_feature


ROOT = Path(__file__).resolve().parents[3]
EVIDENCE = ROOT / "Verification/Evidence/MatchVillains237"
ORB_FILE = ("ADBBlueStacks/Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/"
            "20261109T095834_297102600_BS_L005_A07_Thunderball_Green_before.png")
ORB_SHA256 = "bd0685c13de3df1b0ae1e43321f633e0b4078f92af11025f6fb585b3bd775016"
ORB_CENTER = (540, 958)
ORB_CELL_SIZE = 90


class NativePowers(KnownPowers):
    """Original strict bank plus one source-bound native Orb appearance."""
    native_blocking_types = frozenset(("Orb",))

    def __init__(self, allow_fallback=False):
        if allow_fallback:
            raise ValueError("NativePowers never permits fallback recognition")
        super().__init__(allow_fallback=False)
        path = EVIDENCE / ORB_FILE
        if hashlib.sha256(path.read_bytes()).hexdigest() != ORB_SHA256:
            raise ValueError("Pinned native Orb appearance source changed")
        picture = Image.open(path).convert("RGB")
        if picture.size != (900, 1600):
            raise ValueError("Pinned native Orb appearance geometry changed")
        self.native_orb_evidence = dict(type="Orb", file=ORB_FILE, sha256=ORB_SHA256,
                                       center=list(ORB_CENTER), cell_size=ORB_CELL_SIZE,
                                       variant="retained_native_stable_orb_on_magenta_floor",
                                       scope="Appearance blocking only; automatic activation not admitted here")
        self.templates.append(dict(kind="Orb", feature=patch_feature(picture, *ORB_CENTER, ORB_CELL_SIZE),
                                   evidence=self.native_orb_evidence))
        result = self.classify(picture, *ORB_CENTER, ORB_CELL_SIZE)
        if not result["accepted"] or result["accepted_tier"] != "strict" or result["type"] != "Orb":
            raise ValueError("Pinned native Orb no longer passes strict bank comparison")
        self.native_orb_reference_comparison = result
