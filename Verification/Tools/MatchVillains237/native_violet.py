"""Strict screenshot appearance bank for Violet planning blockers.

File/image reads only. No device/window APIs, input or game-file extraction.
V marks an unswappable planning appearance, never HP, floor, removal or refill.
Native acceptance remains disabled until retained native positives are pinned
and pass the same cross-scale feature checks in this module.
"""
from __future__ import annotations

import argparse
from dataclasses import dataclass
import hashlib
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image

from play_visual_moves import POWER_SOURCES, feature_distance, patch_feature


ROOT = Path(__file__).resolve().parents[3]
EVIDENCE = ROOT / "Verification/Evidence/MatchVillains237"
GPG = "Windows/Screens/"
NATIVE = "ADBBlueStacks/Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/"
L7 = "20261108T165203_140966300_L007_Dismiss_VioletsTutorial_after.png"
L8 = "20261108T170136_844263500_L008_Opening_ThreeFreeBoosters_Settled.png"
L9 = "20261108T171652_502450800_L009_PreLevelPlay_NoStockAids_after.png"

# Explicitly pinned public screenshot provenance, not extracted application art.
GPG_HASHES = {
    L7: "5240f5e5bec9e5829aaff1bff2693e21ab762d40a6db6c75ab44174112cc99c1",
    L8: "533dbc861eab85ef38a48bc0572d175f8e2488c345f2b1d243c82a4da8d0d452",
    L9: "10f23f6340d22c320db30a41d685bf0c7bb16e03e9ec6789d14446fe209149c9",
    "20261108T151725_487608800_L001_M05_GreenSquareFormation_after.png": "0ae4847dea3b4a6ecf9c87dab5df0266618eb57522e1eea1d54bb8f22098f5e0",
    "20261108T152031_447056500_L001_A08_SecondHorizontalFourMatch_after.png": "1849e51af88b738d6884df494a433cf16bd2385443757aaddd7b3222740b3960",
    "20261108T152154_907148000_L001_A09_FiveYellowVertical_after.png": "8bc71cd9709e08c7638d61a127f09b49345e349929f045a653d87f7c9256f2a4",
    "20261108T152356_270348200_L001_A10_BlueTMatch_after.png": "f8fe7aa43fb37097cd102dfb81317895ce7661e04730b37bb67b9ce51914b3bc",
    "20261108T153944_763058100_L002_A03_TapRemainingFlyer_after.png": "71392fb5307b50ce5810a05470688bec76dfa0df405075a6bb4ff31f05b8d6f7",
    "20261108T160135_534452400_L003_PreLevelPlay_NoBoosters_after.png": "ff52bba24ebbb97ff550e2d017c29d5cfc30c9f8f5cb84cffa980d4092c74d81",
    "20261108T163250_974123200_L005_A07_Settled.png": "871e70a3da635a4fb2e96f0d1029c74ddd5fc03af14ee5d771eb6360d4d69cc3",
    "20261108T164736_930872100_L006_B01_1_before_stability0.png": "77a8169770571a58495c3f0969bebada7e40d58f1628505ad7343b41b20835fc",
    "20261108T170754_854735700_L008_B01_AfterReview.png": "40118cbd8bdb08df1e0e1a8c788a258886e312853bfa3f7b49e1597f79bf76c6",
}


@dataclass(frozen=True)
class Sample:
    file: str
    sha256: str
    center: tuple[float, float]
    cell_size: float
    label: str

    def proof(self):
        return {"file": self.file, "sha256": self.sha256, "center": list(self.center),
                "cell_size": self.cell_size, "label": self.label}


def gpg_sample(name, x, y, label):
    # A new known-power source must be explicitly reviewed/pinned here first.
    return Sample(GPG + name, GPG_HASHES[name], (x, y), 52, label)


def grid_sample(name, r, c, y0, label):
    return gpg_sample(name, 106 + 52.5*c, y0 + 52.1*r, label)


VIOLET_SAMPLES = tuple(
    grid_sample(name, r, c, y0, "VioletAppearance")
    for name, y0, cells in ((L7, 277, ((3, 4), (6, 4))),
                            (L8, 277, ((0, 2), (9, 5))),
                            (L9, 251, ((2, 0), (10, 4))))
    for r, c in cells
)
ORDINARY_NEGATIVES = tuple(
    gpg_sample("20261108T151725_487608800_L001_M05_GreenSquareFormation_after.png", x, y, label)
    for label, x, y in (("B", 106, 303), ("B", 106, 407), ("R", 159, 303), ("R", 528, 511),
                        ("G", 265, 303), ("G", 212, 355), ("Y", 370, 303), ("Y", 106, 355),
                        ("C", 106, 563), ("C", 159, 616))
) + tuple(
    grid_sample("20261108T160135_534452400_L003_PreLevelPlay_NoBoosters_after.png", r, c, 303, "A")
    for r, c in ((5, 0), (5, 8), (6, 1), (7, 2), (8, 3), (8, 5))
)
POWER_NEGATIVES = tuple(gpg_sample(name, x, y, "Power:" + kind)
                        for kind, name, x, y in POWER_SOURCES)
NATIVE_POWER_NEGATIVES = tuple(
    Sample(NATIVE + name, sha, (x, y), 90, "Power:" + kind)
    for name, sha, cells in (
        ("20261109T074354_601999600_BS_L001_A07_LowerYellowH3_after.png",
         "43bfd7e4af6c9ce97ee65bd94f6beee9749fb7a87578c35c5f586a4fb7c8676a",
         (("LuckySnitch", 360, 1138), ("Flyer", 810, 1138))),
        ("20261109T075255_252624200_BS_L001_A13_RocketH_Up_Control_after.png",
         "3d70dfe5240adb81a95a687a8bab61d73aaac8c0b15657d4735eb219d8ad14ac",
         (("RocketV", 540, 688), ("TNT", 450, 778), ("TNT", 90, 868),
          ("RocketH", 360, 868), ("LuckySnitch", 810, 868),
          ("Flyer", 270, 958), ("Flyer", 720, 958))),
    ) for kind, x, y in cells
)
NEGATIVE_SAMPLES = ORDINARY_NEGATIVES + POWER_NEGATIVES + NATIVE_POWER_NEGATIVES

# Intentionally empty. Add only manually reviewed retained native Violet
# samples; construction must verify hashes, native geometry and strict matches.
# They validate cross-scale recognition; they do not enter the template bank.
NATIVE_VALIDATION_SAMPLES: tuple[Sample, ...] = tuple(
    Sample(NATIVE + "20261109T104608_801675000_BS_L007_VioletIntro_Dismiss_after.png",
           "b081ff1c48600a914f81ecd83a91bdc3d0db0b8950a3ec5981c53373be823114",
           (90 + 90*c, 460 + 90*r), 90, "VioletAppearance")
    for r, c in ((0, 0), (0, 8), (3, 4), (6, 0), (6, 4), (6, 8))
)


class KnownViolets:
    allow_fallback = False

    def __init__(self):
        self._pictures = {}
        self._verified_hashes = {}
        self.templates = [(sample, self._feature(sample)) for sample in VIOLET_SAMPLES]
        self.negatives = [(sample, self._feature(sample)) for sample in NEGATIVE_SAMPLES]
        self.native_validation_evidence = []
        for sample in NATIVE_VALIDATION_SAMPLES:
            picture = self._picture(sample)
            if picture.size != (900, 1600) or sample.label != "VioletAppearance":
                raise ValueError("Native Violet validation geometry/label is unreviewed")
            result = self._metrics(picture, *sample.center, sample.cell_size)
            if not result["strict_feature_match"]:
                raise ValueError("Pinned native Violet does not pass strict cross-scale comparison")
            self.native_validation_evidence.append({**sample.proof(), **result})
        self.native_validated = bool(self.native_validation_evidence)

    def _picture(self, sample):
        if sample.file in self._verified_hashes and self._verified_hashes[sample.file] != sample.sha256:
            raise ValueError("Conflicting Violet-bank source hash: " + sample.file)
        if sample.file not in self._pictures:
            path = EVIDENCE / sample.file
            if hashlib.sha256(path.read_bytes()).hexdigest() != sample.sha256:
                raise ValueError("Pinned Violet-bank source changed: " + sample.file)
            self._verified_hashes[sample.file] = sample.sha256
            self._pictures[sample.file] = Image.open(path).convert("RGB")
        return self._pictures[sample.file]

    def _feature(self, sample):
        return patch_feature(self._picture(sample), *sample.center, sample.cell_size)

    def _metrics(self, picture, x, y, cell_size):
        if (picture.size not in ((567, 934), (568, 934), (900, 1600))
                or not all(math.isfinite(v) for v in (x, y, cell_size)) or not 12 <= cell_size <= 150):
            raise ValueError("Unsupported Violet sample geometry")
        radius = cell_size * .45
        if x-radius-1 < 0 or y-radius-1 < 0 or x+radius+1 >= picture.width or y+radius+1 >= picture.height:
            raise ValueError("Violet sample leaves the supplied screenshot")
        queries = [patch_feature(picture, x, y, cell_size, offset)
                   for offset in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1))]
        distance, index = min((min(feature_distance(q, feature) for q in queries), i)
                              for i, (_, feature) in enumerate(self.templates))
        negative, ni = min((min(feature_distance(q, feature) for q in queries), i)
                           for i, (_, feature) in enumerate(self.negatives))
        margin = negative - distance
        brightness = float(np.median(queries[0][1][..., 2]))
        return dict(strict_feature_match=distance <= .075 and margin >= .025 and brightness >= .24,
                    template_distance=round(distance, 6), alternative_distance=round(negative, 6),
                    best_margin=round(margin, 6), value_median=round(brightness, 6),
                    evidence=self.templates[index][0].proof(),
                    negative_evidence=self.negatives[ni][0].proof())

    def classify(self, picture, x, y, cell_size=52):
        base = dict(accepted=False, type="VioletAppearance", symbol="V", confidence=0.,
                    accepted_tier="rejected", native_validated=self.native_validated,
                    qualification="Unswappable planning appearance only; no HP, floor, removal or reveal inference")
        try:
            metrics = self._metrics(picture, x, y, cell_size)
        except ValueError as error:
            return {**base, "reason": str(error)}
        if picture.size == (900, 1600) and not self.native_validated:
            return {**base, **metrics, "reason": "Native cross-scale positive validation is pending"}
        accepted = metrics["strict_feature_match"]
        return {**base, **metrics, "accepted": accepted, "accepted_tier": "strict" if accepted else "rejected",
                "confidence": .96 if accepted else 0.,
                "confidence_qualification": "Strict appearance tier marker, not an accuracy probability",
                "reason": "Strict Violet appearance comparison" if accepted else "Distance, margin or bright-appearance gate failed"}


def smoke_test():
    """Retained real-cell calibration; no generated scenes and no live APIs."""
    bank = KnownViolets()
    positive, heldout_negative = [], []
    for name, y0, cells in (
        (L7, 277, [(r, c) for r in range(7) for c in range(9)]),
        (L8, 277, [(r, c) for r in range(10) for c in range(2, 6)]),
        (L9, 251, [(r, c) for r in range(11) for c in range(9)
                   if (r not in (0, 10) or 2 <= c <= 6) and (r not in (1, 9) or 1 <= c <= 7)
                   and not (4 <= r <= 6 and 3 <= c <= 5)]),
    ):
        for r, c in cells:
            sample = grid_sample(name, r, c, y0, "VioletAppearance")
            result = bank.classify(bank._picture(sample), *sample.center, sample.cell_size)
            if not result["accepted"]:
                raise AssertionError((sample.proof(), result))
            positive.append({"query": sample.proof(), **result})
    for name, y0, cells in (
        (L7, 277, [(r, c) for r in range(7, 10) for c in range(9)]),
        (L8, 277, [(r, c) for r in range(10) for c in range(9)
                   if c < 2 or (c >= 6 and (r, c) not in ((6, 7), (8, 6), (8, 8)))]),
        (L9, 251, [(r, c) for r in range(4, 7) for c in range(3, 6)]),
    ):
        for r, c in cells:
            sample = grid_sample(name, r, c, y0, "ordinary_or_crate")
            result = bank.classify(bank._picture(sample), *sample.center, sample.cell_size)
            if result.get("strict_feature_match"):
                raise AssertionError((sample.proof(), result))
            heldout_negative.append({"query": sample.proof(), **result})
    bank_negative = []
    for sample in NEGATIVE_SAMPLES:
        result = bank.classify(bank._picture(sample), *sample.center, sample.cell_size)
        if result.get("strict_feature_match"):
            raise AssertionError((sample.proof(), result))
        bank_negative.append({"query": sample.proof(), **result})
    return dict(scope="Offline retained screenshots only; advisory appearance calibration, not device/gameplay validation",
                native_validated=bank.native_validated, template_cells=len(VIOLET_SAMPLES),
                positive_cells=len(positive), heldout_positive_cells=len(positive)-len(VIOLET_SAMPLES),
                heldout_negative_cells=len(heldout_negative), bank_negative_cells=len(bank_negative),
                power_negative_types=sorted({v.label[6:] for v in NEGATIVE_SAMPLES if v.label.startswith("Power:")}),
                false_positive_cells=0, positive=positive, heldout_negative=heldout_negative, bank_negative=bank_negative,
                qualifications=[("Pinned native cross-scale positives pass; future-frame freshness/accuracy is not established."
                                 if bank.native_validated else
                                 "GPG positives span levels7–9; native positive validation remains required before enable."),
                                "All six known power types, all ten GPG variants and nine retained native power appearances are negatives.",
                                "No fallback; distance<=.075, negative margin>=.025 and median value>=.24.",
                                "Queries include calibration templates; counts do not establish population accuracy or pixel freshness."])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--smoke", action="store_true", required=True)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    result = smoke_test()
    result["module_sha256"] = hashlib.sha256(Path(__file__).read_bytes()).hexdigest()
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        if args.output.exists():
            parser.error("Never overwrite a calibration receipt")
        args.output.write_text(json.dumps(result, indent=2)+"\n", encoding="utf-8")
    print(json.dumps({k: v for k, v in result.items() if k not in ("positive", "heldout_negative", "bank_negative")}))


if __name__ == "__main__":
    main()
