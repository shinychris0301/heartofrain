"""Strict source-bound bright Moves-letter inspection for native screenshots.

Read-only: no counter, game state, capture or input. Five bright letter faces
are compared after translation/size normalization. Saturated plate-color and
letter-brightness comparisons retain theme and reject dimmed backgrounds.
"""
from __future__ import annotations

import hashlib
from pathlib import Path

import numpy as np
from PIL import Image


ROOT = Path(__file__).resolve().parents[3]
NATIVE = ROOT / "Verification/Evidence/MatchVillains237/ADBBlueStacks"
BOX = (78, 121, 205, 157)
SOURCES = (
    ("purple", "Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T073413_463063800_BS_L001_A01_Tutorial_GreenDown_after.png", "d5278afdcc97245327c3f1e766559f41f9eea6e6fb01efd136b454b5ffdb13d7"),
    ("gold", "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T124703_126727000_BS_L010_A01_TutorialRedRight_after.png", "064f5fa59dc031c981833e9ea53f21ce8db353df792ceb1b903af6c5446dd173"),
    ("gold", "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T125337_192763400_BS_L010_A08_RocketV_Col6_after.png", "457bde615c03a08fe6654096379dac4172c199a5b34495d3a9f47709064e4d93"),
    ("purple", "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T130723_109706200_BS_L011_Q01_NativeEmerald_1_before_6.png", "68c168a8817faa44ebb7327b83d44a14f5c62d318a034f3106c5c5995de98262"),
)


def _features(picture):
    if picture.size != (900, 1600):
        raise ValueError("Unsupported native label geometry")
    rgb = np.asarray(picture.crop(BOX))
    bright = ((rgb.min(axis=2) >= 200) & (rgb.max(axis=2) >= 230)
              & (np.ptp(rgb.astype(int), axis=2) < 60))
    seen = np.zeros_like(bright)
    letters = []
    for yy, xx in zip(*np.where(bright)):
        if seen[yy, xx]:
            continue
        stack, cells = [(int(yy), int(xx))], []
        seen[yy, xx] = True
        while stack:
            y, x = stack.pop()
            cells.append((y, x))
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (-1, 1), (1, -1), (-1, -1)):
                ny, nx = y+dy, x+dx
                if (0 <= ny < bright.shape[0] and 0 <= nx < bright.shape[1]
                        and bright[ny, nx] and not seen[ny, nx]):
                    seen[ny, nx] = True
                    stack.append((ny, nx))
        ys, xs = zip(*cells)
        width, height = max(xs)-min(xs)+1, max(ys)-min(ys)+1
        if 30 <= len(cells) <= 600 and 4 <= width <= 35 and 10 <= height <= 30:
            letters.append(cells)
    if len(letters) != 5:
        raise ValueError("Exactly five bright foreground letter components required")
    mask = np.zeros_like(bright)
    for cells in letters:
        for y, x in cells:
            mask[y, x] = True
    ys, xs = np.where(mask)
    feature = np.asarray(Image.fromarray(mask.astype(np.uint8)*255).crop(
        (int(xs.min()), int(ys.min()), int(xs.max()+1), int(ys.max()+1))).resize(
        (100, 28), Image.Resampling.BILINEAR), dtype=np.float32)/255
    plate = (np.ptp(rgb.astype(int), axis=2) > 50) & (rgb.min(axis=2) < 180)
    if int(plate.sum()) < 500:
        raise ValueError("Reviewed saturated plate background unavailable")
    return feature, np.median(rgb[plate], axis=0)/255, np.median(rgb[mask], axis=0)/255


class MovesLabelInspector:
    allow_fallback = False

    def __init__(self):
        self.templates = []
        self.rgb_templates = []
        self.module_sha256 = hashlib.sha256(Path(__file__).read_bytes()).hexdigest()
        for family, filename, expected in SOURCES:
            path = NATIVE/filename
            if hashlib.sha256(path.read_bytes()).hexdigest() != expected:
                raise ValueError("Pinned bright Moves-label source changed")
            picture = Image.open(path).convert("RGB")
            self.templates.append((family, filename, expected, _features(picture)))
            self.rgb_templates.append((family, filename, expected,
                                       np.asarray(picture.crop(BOX), dtype=np.float32)/255))

    def inspect_rgb(self, picture):
        """The same pinned bright RGB anchor gate used by the parent reader."""
        base = dict(accepted=False, family=None, module_sha256=self.module_sha256,
                    comparison="strict_rgb_plate",
                    qualification="Bright literal Moves appearance only; no state or freshness inference")
        if picture.size != (900, 1600):
            return {**base, "reason": "Unsupported native label geometry"}
        rgb = np.asarray(picture.crop(BOX), dtype=np.float32)/255
        scores = {}
        for family, filename, expected, template in self.rgb_templates:
            distance = float(np.abs(rgb-template).mean())
            if family not in scores or distance < scores[family][0]:
                scores[family] = (distance, filename, expected)
        ranked = sorted(scores.items(), key=lambda item: item[1][0])
        family, (distance, filename, expected) = ranked[0]
        margin = ranked[1][1][0]-distance
        accepted = distance <= .045 and margin >= .025
        return {**base, "accepted": accepted, "family": family if accepted else None,
                "score": round(distance, 6), "family_margin": round(margin, 6),
                "file": filename, "sha256": expected,
                "reason": "Strict pinned bright RGB label comparison" if accepted else "Pinned RGB label comparison ambiguous"}

    def inspect(self, picture):
        base = dict(accepted=False, family=None, module_sha256=self.module_sha256,
                    qualification="Bright literal Moves appearance only; no state or freshness inference")
        try:
            face, plate, brightness = _features(picture)
        except ValueError as error:
            return {**base, "reason": str(error)}
        family_scores = {}
        for family, filename, expected, (template, color, light) in self.templates:
            face_distance = float(np.abs(face-template).mean())
            plate_distance = float(np.abs(plate-color).mean())
            brightness_distance = float(np.abs(brightness-light).mean())
            metrics = dict(face_distance=face_distance, plate_distance=plate_distance,
                           brightness_distance=brightness_distance, file=filename, sha256=expected)
            score = max(face_distance, plate_distance, brightness_distance)
            if family not in family_scores or score < family_scores[family][0]:
                family_scores[family] = (score, metrics)
        ranked = sorted(family_scores.items(), key=lambda item: item[1][0])
        family, (score, metrics) = ranked[0]
        alternative = ranked[1][1][0]
        margin = alternative-score
        accepted = score <= .045 and margin >= .025
        return {**base, **{k:round(v, 6) if isinstance(v, float) else v for k,v in metrics.items()},
                "accepted": accepted, "family": family if accepted else None,
                "score": round(score, 6), "family_margin": round(margin, 6),
                "reason": "Strict bright-letter/color comparison" if accepted else "Bright letter/color comparison ambiguous"}
