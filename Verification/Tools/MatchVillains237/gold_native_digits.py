"""Reviewed native Big Heist digit descriptors; offline screenshot use only.

This bank has no label reader, input, fallback or acceptance thresholds. The
caller must first verify a reviewed bright Gold Moves label and apply its
unchanged digit-distance and alternative-value-margin gates.
"""
from __future__ import annotations

import hashlib
from pathlib import Path

import numpy as np
from PIL import Image

from read_hud import glyph


ROOT = Path(__file__).resolve().parents[3]
SCREENS = ROOT / ("Verification/Evidence/MatchVillains237/ADBBlueStacks/"
                  "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens")
COUNTER_BOX = (75, 175, 198, 256)
ANCHOR_BOX = (78, 121, 205, 157)
SOURCES = (
    (27, "20261109T124703_126727000_BS_L010_A01_TutorialRedRight_after.png", "064f5fa59dc031c981833e9ea53f21ce8db353df792ceb1b903af6c5446dd173"),
    (26, "20261109T124855_761570400_BS_L010_A02_RightRedV3_after.png", "c5a69599680ed481b0eb991693a615f4eb7709056f0e1ed648696200032b8851"),
    (25, "20261109T124937_710776700_BS_L010_A03_TopTNT_after.png", "c8e215ff395c80b853970054ccc1d2485d53381a39140dae0582c2db2ca73133"),
    (24, "20261109T125036_955573800_BS_L010_A04_RedIntoOrb_after.png", "98b2ea144f9ecd5ca9535f10716f96aed8834175b9d39135c09407027fc80aad"),
    (23, "20261109T125122_823162500_BS_L010_A05_OrbTNT_after.png", "66edd6a0c5e2757c2809c1dfc4d9cdcefa27094da9fe33634cb9af64bf823f12"),
    (22, "20261109T125215_930924300_BS_L010_A06_RocketV_Col3_after.png", "72b953f7b4e5af9c6d5fc48196a82452884b79b4e29376d6e6d43d276051e8dc"),
    (21, "20261109T125306_260563600_BS_L010_A07_RocketV_LeftRed_after.png", "0672bc70b90c1f00155a7bd9380e8b5bf0d1015b75c54233d0e43a83fe99f42a"),
    (20, "20261109T125337_192763400_BS_L010_A08_RocketV_Col6_after.png", "457bde615c03a08fe6654096379dac4172c199a5b34495d3a9f47709064e4d93"),
    (19, "20261109T125447_493585800_BS_L010_A09_RedV4_after.png", "5fd73a037e531d416dc88c67894e1145d0dac7defaf37516ca83b13b0d1f7f67"),
    (18, "20261109T125536_363657200_BS_L010_A10_RocketV_LeftCol2_after.png", "4905e4910dd41c701223d90db42286a545d02e343beb3ac961c133a85bdcce0d"),
)


def counter_faces(picture):
    """Return enclosed light glyph faces; touching navy outlines stay outside.

    Uses the existing dark-stroke RGB cutoffs. Only enclosed components with
    the existing glyph size minima survive; the light panel background is
    connected to the crop edge and is excluded.
    """
    if picture.size != (900, 1600):
        raise ValueError("Gold counter requires reviewed native geometry")
    rgb = np.asarray(picture.crop(COUNTER_BOX))
    light = ~((rgb[..., 0] < 150) & (rgb[..., 1] < 110) & (rgb[..., 2] < 170))
    seen = np.zeros_like(light)
    components = []
    for yy, xx in zip(*np.where(light)):
        if seen[yy, xx]:
            continue
        stack, cells = [(int(yy), int(xx))], []
        seen[yy, xx] = True
        while stack:
            y, x = stack.pop()
            cells.append((y, x))
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (-1, 1), (1, -1), (-1, -1)):
                ny, nx = y+dy, x+dx
                if (0 <= ny < light.shape[0] and 0 <= nx < light.shape[1]
                        and light[ny, nx] and not seen[ny, nx]):
                    seen[ny, nx] = True
                    stack.append((ny, nx))
        ys, xs = zip(*cells)
        if min(xs) == 0 or max(xs) == light.shape[1]-1 or min(ys) == 0 or max(ys) == light.shape[0]-1:
            continue
        if len(cells) < 60 or max(ys)-min(ys) < 20 or max(xs)-min(xs) < 6:
            continue
        component = np.zeros_like(light)
        for y, x in cells:
            component[y, x] = True
        components.append((min(xs), component))
    components.sort(key=lambda item: item[0])
    mask = np.zeros_like(light)
    for _, component in components:
        mask |= component
    return mask, [component for _, component in components]


class GoldNativeDigits:
    allow_fallback = False

    def __init__(self):
        self.bank = {str(n): [] for n in range(10)}
        self.sources = []
        pictures = []
        for value, filename, expected in SOURCES:
            path = SCREENS / filename
            if hashlib.sha256(path.read_bytes()).hexdigest() != expected:
                raise ValueError("Pinned Gold numeric source changed")
            picture = Image.open(path).convert("RGB")
            if picture.size != (900, 1600):
                raise ValueError("Pinned Gold numeric source geometry changed")
            pictures.append((value, filename, expected, picture))
        anchors = [np.asarray(pictures[i][3].crop(ANCHOR_BOX), dtype=np.float32)/255
                   for i in (0, 7)]
        for value, filename, expected, picture in pictures:
            label = np.asarray(picture.crop(ANCHOR_BOX), dtype=np.float32)/255
            if min(float(np.abs(label-a).mean()) for a in anchors) > .045:
                raise ValueError("Gold numeric source lacks a reviewed bright Gold label")
            _, components = counter_faces(picture)
            if len(components) != len(str(value)):
                raise ValueError("Reviewed Gold counter does not have its declared glyph count")
            for digit, part in zip(str(value), components):
                feature = glyph(part)
                if feature is None:
                    raise ValueError("Reviewed Gold numeric strokes unavailable")
                self.bank[digit].append(feature)
            self.sources.append(dict(file=str(SCREENS/filename), sha256=expected,
                                     reviewed_moves=value, descriptor="enclosed_light_counter_faces"))
        if any(not variants for variants in self.bank.values()):
            raise ValueError("Reviewed Gold numeric bank must contain all ten digits")

    def ranked(self, feature):
        return sorted((min(float(np.abs(feature-template).mean()) for template in variants), digit)
                      for digit, variants in self.bank.items())
