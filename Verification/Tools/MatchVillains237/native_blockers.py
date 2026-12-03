"""Hash-pinned public screenshot appearances for later native planning blockers.

Offline only. U is unswappable planning appearance, not an actor, owner, health,
state-machine, target count or damage model. Each family needs a retained native
cross-scale positive before native recognition can be enabled.
"""
from __future__ import annotations

from dataclasses import dataclass
import hashlib
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image

from native_violet import EVIDENCE, NEGATIVE_SAMPLES, VIOLET_SAMPLES, Sample
from play_visual_moves import patch_feature


MANIFEST = EVIDENCE / "ADBBlueStacks/NativeVisionCalibration/LegacyBlockerWitnesses.json"
MANIFEST_SHA256 = "ae1a542cc8884aa73c9a865dece8c2643dde9d550adf6024d49e90a067bbc98a"
FAMILIES = frozenset(("GhostBox", "ClosedShutter", "Bulb", "Coin", "EmeraldGreen", "EmeraldGray", "EmeraldGrinder"))


@dataclass(frozen=True)
class BlockerSample:
    family: str
    sample: Sample


# Native positives validate the strict comparison; they do not silently become
# templates. Explicit native variants are declared separately below.
NATIVE_VALIDATION_SAMPLES: tuple[BlockerSample, ...] = (
    BlockerSample("Coin", Sample(
        "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
        "20261109T125122_823162500_BS_L010_A05_OrbTNT_after.png",
        "66edd6a0c5e2757c2809c1dfc4d9cdcefa27094da9fe33634cb9af64bf823f12",
        (270, 910), 90, "Native L10 revealed Coin appearance, upper left")),
    BlockerSample("Coin", Sample(
        "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
        "20261109T125122_823162500_BS_L010_A05_OrbTNT_after.png",
        "66edd6a0c5e2757c2809c1dfc4d9cdcefa27094da9fe33634cb9af64bf823f12",
        (450, 1090), 90, "Native L10 revealed Coin appearance, center")),
    BlockerSample("Coin", Sample(
        "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
        "20261109T125122_823162500_BS_L010_A05_OrbTNT_after.png",
        "66edd6a0c5e2757c2809c1dfc4d9cdcefa27094da9fe33634cb9af64bf823f12",
        (630, 1270), 90, "Native L10 revealed Coin appearance, lower right")),
    BlockerSample("EmeraldGreen", Sample(
        "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
        "20261109T130140_573051800_BS_L011_DismissEmeraldIntro_after.png",
        "4ccb58b05ffdb8e38aa187b06290bc8fb99c5f3da72c38ad0c3d5624e204831b",
        (270, 640), 90, "Native L11 green Emerald shaft cross-scale witness")),
    BlockerSample("EmeraldGrinder", Sample(
        "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
        "20261109T130140_573051800_BS_L011_DismissEmeraldIntro_after.png",
        "4ccb58b05ffdb8e38aa187b06290bc8fb99c5f3da72c38ad0c3d5624e204831b",
        (630, 1270), 90, "Native L11 bottom grinder validation witness")),
)

_L011_OPENING = "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T130140_573051800_BS_L011_DismissEmeraldIntro_after.png"
_L011_OPENING_SHA256 = "4ccb58b05ffdb8e38aa187b06290bc8fb99c5f3da72c38ad0c3d5624e204831b"
NATIVE_TEMPLATE_SAMPLES = (
    BlockerSample("EmeraldGreen", Sample(_L011_OPENING, _L011_OPENING_SHA256,
        (270, 460), 90, "Native L11 green Emerald tip appearance")),
    BlockerSample("EmeraldGreen", Sample(_L011_OPENING, _L011_OPENING_SHA256,
        (450, 1000), 90, "Native L11 green Emerald lower shaft appearance")),
    BlockerSample("EmeraldGreen", Sample(_L011_OPENING, _L011_OPENING_SHA256,
        (630, 1180), 90, "Native L11 green Emerald bottom gradient appearance")),
    BlockerSample("EmeraldGrinder", Sample(_L011_OPENING, _L011_OPENING_SHA256,
        (450, 1270), 90, "Native L11 bottom grinder appearance")),
)


# Source-pinned horizontal views and intact/cracked gray appearances.
# Family names describe patch appearance only; no actor state or HP is read.
NATIVE_TEMPLATE_SAMPLES += (
    BlockerSample('EmeraldGrinder', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T131602_272189600_BS_L012_FreeHammer_HitCrate0c4_after.png', 'd463549b498dc3c8d03a5de0cceab980363d8369e0e6fd6ef3c253f2c49e987d', (180, 1000), 90, 'Native L12/13 reviewed left horizontal EmeraldGrinder template')),
    BlockerSample('EmeraldGreen', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T131602_272189600_BS_L012_FreeHammer_HitCrate0c4_after.png', 'd463549b498dc3c8d03a5de0cceab980363d8369e0e6fd6ef3c253f2c49e987d', (270, 1000), 90, 'Native L12/13 reviewed left horizontal EmeraldGreen template')),
    BlockerSample('EmeraldGreen', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T131602_272189600_BS_L012_FreeHammer_HitCrate0c4_after.png', 'd463549b498dc3c8d03a5de0cceab980363d8369e0e6fd6ef3c253f2c49e987d', (450, 1000), 90, 'Native L12/13 reviewed left horizontal EmeraldGreen template')),
    BlockerSample('EmeraldGreen', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T131602_272189600_BS_L012_FreeHammer_HitCrate0c4_after.png', 'd463549b498dc3c8d03a5de0cceab980363d8369e0e6fd6ef3c253f2c49e987d', (720, 1000), 90, 'Native L12/13 reviewed left horizontal EmeraldGreen template')),
    BlockerSample('EmeraldGray', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T132638_468249100_BS_L013_A01_BlueRedH3_after.png', '215fb9e7b1dbf52188518e5ba17feb942e88b58748e4d282c5a5baf7932aed00', (90, 1048), 90, 'Native L12/13 reviewed cracked horizontal EmeraldGray template')),
    BlockerSample('EmeraldGray', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T132638_468249100_BS_L013_A01_BlueRedH3_after.png', '215fb9e7b1dbf52188518e5ba17feb942e88b58748e4d282c5a5baf7932aed00', (360, 1048), 90, 'Native L12/13 reviewed cracked horizontal EmeraldGray template')),
    BlockerSample('EmeraldGray', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T132638_468249100_BS_L013_A01_BlueRedH3_after.png', '215fb9e7b1dbf52188518e5ba17feb942e88b58748e4d282c5a5baf7932aed00', (630, 1048), 90, 'Native L12/13 reviewed cracked horizontal EmeraldGray template')),
    BlockerSample('EmeraldGreen', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T133031_577318000_BS_L013_A04_RocketTNT_after.png', '4b6a2cc399a004600f4808c72a85d15e564d593d9df39e47366d8764884b22eb', (90, 1318), 90, 'Native L12/13 reviewed right horizontal EmeraldGreen template')),
    BlockerSample('EmeraldGreen', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T133031_577318000_BS_L013_A04_RocketTNT_after.png', '4b6a2cc399a004600f4808c72a85d15e564d593d9df39e47366d8764884b22eb', (360, 1318), 90, 'Native L12/13 reviewed right horizontal EmeraldGreen template')),
    BlockerSample('EmeraldGreen', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T133031_577318000_BS_L013_A04_RocketTNT_after.png', '4b6a2cc399a004600f4808c72a85d15e564d593d9df39e47366d8764884b22eb', (630, 1318), 90, 'Native L12/13 reviewed right horizontal EmeraldGreen template')),
)
NATIVE_VALIDATION_SAMPLES += (
    BlockerSample('EmeraldGray', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T132504_692307700_BS_L013_Advance_prelevel_after.png', '9e813355e135832e9106e513f7f31ad9231dd4091ec15cd4fa5b9a72f3f22375', (90, 1048), 90, 'Native L12/13 reviewed gray horizontal EmeraldGray witness')),
    BlockerSample('EmeraldGray', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T132638_468249100_BS_L013_A01_BlueRedH3_after.png', '215fb9e7b1dbf52188518e5ba17feb942e88b58748e4d282c5a5baf7932aed00', (360, 1048), 90, 'Native L12/13 reviewed cracked horizontal EmeraldGray witness')),
    BlockerSample('EmeraldGrinder', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T131602_272189600_BS_L012_FreeHammer_HitCrate0c4_after.png', 'd463549b498dc3c8d03a5de0cceab980363d8369e0e6fd6ef3c253f2c49e987d', (180, 1000), 90, 'Native L12/13 reviewed left horizontal EmeraldGrinder witness')),
    BlockerSample('EmeraldGreen', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T131602_272189600_BS_L012_FreeHammer_HitCrate0c4_after.png', 'd463549b498dc3c8d03a5de0cceab980363d8369e0e6fd6ef3c253f2c49e987d', (450, 1000), 90, 'Native L12/13 reviewed left horizontal EmeraldGreen witness')),
    BlockerSample('EmeraldGreen', Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T133031_577318000_BS_L013_A04_RocketTNT_after.png', '4b6a2cc399a004600f4808c72a85d15e564d593d9df39e47366d8764884b22eb', (360, 1318), 90, 'Native L12/13 reviewed right horizontal EmeraldGreen witness')),
)


# Native L14 opposite vertical gray tips at unchanged strict gates.
NATIVE_TEMPLATE_SAMPLES += (
    BlockerSample("EmeraldGray", Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T134350_432949100_BS_L014_Advance_prelevel_after.png', '317ddd2d30200509a8e0fe6f37977168c79391a3fe3c392fc2bb06e241cf62ea', (90, 1318), 90, 'Native L14 reviewed vertical gray tip appearance')),
    BlockerSample("EmeraldGray", Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T134350_432949100_BS_L014_Advance_prelevel_after.png', '317ddd2d30200509a8e0fe6f37977168c79391a3fe3c392fc2bb06e241cf62ea', (450, 418), 90, 'Native L14 reviewed vertical gray tip appearance')),
)
NATIVE_VALIDATION_SAMPLES += (
    BlockerSample("EmeraldGray", Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T134350_432949100_BS_L014_Advance_prelevel_after.png', '317ddd2d30200509a8e0fe6f37977168c79391a3fe3c392fc2bb06e241cf62ea', (450, 418), 90, "Native L14 vertical gray tip validation witness")),
)


# Native L14 cracked vertical gray appearances, not a state/HP model.
NATIVE_TEMPLATE_SAMPLES += (
    BlockerSample("EmeraldGray", Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T134454_265795800_BS_L014_A01_RightYellowV3_after.png', 'ecbadf7de3e6dd1c0e99f70af4e52187e93b83d3eecf291ad4dcaa453a0dfcc7', (450, 508), 90, "Native L14 reviewed cracked vertical gray shaft")),
    BlockerSample("EmeraldGray", Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T134454_265795800_BS_L014_A01_RightYellowV3_after.png', 'ecbadf7de3e6dd1c0e99f70af4e52187e93b83d3eecf291ad4dcaa453a0dfcc7', (450, 688), 90, "Native L14 reviewed cracked vertical gray shaft")),
    BlockerSample("EmeraldGray", Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T134454_265795800_BS_L014_A01_RightYellowV3_after.png', 'ecbadf7de3e6dd1c0e99f70af4e52187e93b83d3eecf291ad4dcaa453a0dfcc7', (450, 868), 90, "Native L14 reviewed cracked vertical gray shaft")),
    BlockerSample("EmeraldGray", Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T134454_265795800_BS_L014_A01_RightYellowV3_after.png', 'ecbadf7de3e6dd1c0e99f70af4e52187e93b83d3eecf291ad4dcaa453a0dfcc7', (450, 1048), 90, "Native L14 reviewed cracked vertical gray shaft")),
)
NATIVE_VALIDATION_SAMPLES += (
    BlockerSample("EmeraldGray", Sample('ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T134454_265795800_BS_L014_A01_RightYellowV3_after.png', 'ecbadf7de3e6dd1c0e99f70af4e52187e93b83d3eecf291ad4dcaa453a0dfcc7', (450, 688), 90, "Native L14 cracked vertical gray witness")),
)


# Two explicitly reviewed reversed Green poses from the native L14 scene.
_L014_REVERSED_GREEN = "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T134949_330734900_BS_L014_A05_RocketFlyer_after.png"
_L014_REVERSED_GREEN_SHA256 = "01e2405f302b873358f975be44ea8cefca845bc567a95c1cd2a4234d34ca6eb7"
NATIVE_TEMPLATE_SAMPLES += (
    BlockerSample("EmeraldGreen", Sample(_L014_REVERSED_GREEN, _L014_REVERSED_GREEN_SHA256,
        (90, 508), 90, "Native L14 reversed Green stem appearance")),
    BlockerSample("EmeraldGreen", Sample(_L014_REVERSED_GREEN, _L014_REVERSED_GREEN_SHA256,
        (90, 778), 90, "Native L14 reversed Green tip appearance")),
)
NATIVE_VALIDATION_SAMPLES += (
    BlockerSample("EmeraldGreen", Sample(_L014_REVERSED_GREEN, _L014_REVERSED_GREEN_SHA256,
        (90, 598), 90, "Native L14 reversed Green same-scene validation witness")),
)


# Native Ghost Box witnesses validate the existing legacy appearance bank.
_L016_GHOST_OPENING = "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T142038_064349300_BS_L016_RootDismiss_GhostIntro_after.png"
_L016_GHOST_OPENING_SHA256 = "2e9f96e0147af3d4b3649d33474e89701468a558031fc5efa46b8628541e52e5"
NATIVE_VALIDATION_SAMPLES += (
    BlockerSample("GhostBox", Sample(_L016_GHOST_OPENING, _L016_GHOST_OPENING_SHA256,
        (90, 508), 90, "Native L16 upper-left Ghost Box appearance witness")),
    BlockerSample("GhostBox", Sample(_L016_GHOST_OPENING, _L016_GHOST_OPENING_SHA256,
        (810, 868), 90, "Native L16 right-side Ghost Box appearance witness")),
    BlockerSample("GhostBox", Sample(_L016_GHOST_OPENING, _L016_GHOST_OPENING_SHA256,
        (450, 1228), 90, "Native L16 bottom Ghost Box appearance witness")),
)


# Native L21 shutters and all four visible Bulb colors already pass the legacy
# bank. These witnesses admit appearance families only; no new templates, color
# matching rule, vacant-well recognition, actor state or target count is added.
_L021_SHUTTER = "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T160627_129628500_BS_L021_RootColoredBulbGuide_after.png"
_L021_SHUTTER_SHA256 = "397a0928e350fa8d70817c8ac7629eda3491e4c9b88d3e78c4c480d63878862f"
_L021_BULB = "ADBBlueStacks/Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T160730_811440300_BS_L021_RootA01_BlueV3_Shutters_after.png"
_L021_BULB_SHA256 = "89693d4d396282d7031017129f41cbdf0b9c6b596d920ac1ee6eca59b60bfc56"
NATIVE_VALIDATION_SAMPLES += (
    BlockerSample("ClosedShutter", Sample(_L021_SHUTTER, _L021_SHUTTER_SHA256,
        (270, 638), 90, "Native L21 upper-left shutter upper patch witness")),
    BlockerSample("ClosedShutter", Sample(_L021_SHUTTER, _L021_SHUTTER_SHA256,
        (360, 728), 90, "Native L21 upper-left shutter lower patch witness")),
    BlockerSample("ClosedShutter", Sample(_L021_SHUTTER, _L021_SHUTTER_SHA256,
        (540, 998), 90, "Native L21 lower-right shutter upper patch witness")),
    BlockerSample("Bulb", Sample(_L021_BULB, _L021_BULB_SHA256,
        (270, 638), 90, "Native L21 green Bulb appearance witness")),
    BlockerSample("Bulb", Sample(_L021_BULB, _L021_BULB_SHA256,
        (360, 638), 90, "Native L21 blue Bulb appearance witness")),
    BlockerSample("Bulb", Sample(_L021_BULB, _L021_BULB_SHA256,
        (270, 728), 90, "Native L21 red Bulb appearance witness")),
    BlockerSample("Bulb", Sample(_L021_BULB, _L021_BULB_SHA256,
        (360, 728), 90, "Native L21 yellow Bulb appearance witness")),
)


def _distances(queries, templates):
    """Same stacked inputs/math/reduction; limit feature temporaries to one query."""
    qrgb, qcircular = (np.stack([q[i] for q in queries]) for i in (0, 1))
    trgb, tcircular = (np.stack([t[i] for t in templates]) for i in (0, 1))
    weighted = []
    for qr, qc in zip(qrgb, qcircular):
        rgb = np.abs(qr[None]-trgb).mean(axis=(1, 2, 3))
        circular = np.abs(qc[None]-tcircular).mean(axis=(1, 2, 3))
        weighted.append(.70*rgb+.15*circular)
    return np.stack(weighted).min(axis=0)


class KnownBlockers:
    allow_fallback = False

    def __init__(self, manifest=MANIFEST, expected_sha256=MANIFEST_SHA256):
        manifest = Path(manifest)
        if not expected_sha256 or hashlib.sha256(manifest.read_bytes()).hexdigest() != expected_sha256:
            raise ValueError("Legacy blocker manifest is not reviewed and hash-pinned")
        raw = json.loads(manifest.read_text(encoding="utf-8"))
        self._pictures = {}
        self.templates = []
        self.negatives = []
        for row in raw["samples"]:
            if row["family"] not in FAMILIES:
                raise ValueError("Unreviewed blocker family")
            sample = Sample(row["file"], row["sha256"], tuple(row["center"]), row["cell_size"], row["label"])
            self.templates.append((BlockerSample(row["family"], sample), self._feature(sample)))
        if not self.templates:
            raise ValueError("No reviewed legacy blocker templates")
        self.native_template_evidence = []
        for variant in NATIVE_TEMPLATE_SAMPLES:
            if variant.family not in FAMILIES:
                raise ValueError("Unreviewed native blocker template family")
            picture = self._picture(variant.sample)
            if picture.size != (900, 1600):
                raise ValueError("Native blocker template geometry changed")
            self.templates.append((variant, self._feature(variant.sample)))
            self.native_template_evidence.append({**variant.sample.proof(), "family": variant.family})
        # Ordinary gems, crates, all known powers and Violets are alternatives.
        # A blocker must be distinguishable from those already-known appearances.
        for sample in NEGATIVE_SAMPLES+VIOLET_SAMPLES:
            self.negatives.append((sample, self._feature(sample)))
        self.native_validation_evidence = []
        for witness in NATIVE_VALIDATION_SAMPLES:
            if witness.family not in FAMILIES:
                raise ValueError("Unreviewed native blocker family")
            picture = self._picture(witness.sample)
            if picture.size != (900, 1600):
                raise ValueError("Native blocker witness geometry changed")
            metrics = self._metrics(picture, *witness.sample.center, witness.sample.cell_size)
            if not metrics["strict_feature_match"] or metrics["family"] != witness.family:
                raise ValueError("Native blocker does not pass its strict cross-scale comparison")
            self.native_validation_evidence.append({**witness.sample.proof(), **metrics, "family": witness.family})
        self.native_validated_families = frozenset(v["family"] for v in self.native_validation_evidence)
        self.native_validated = bool(self.native_validated_families)
        self.manifest_evidence = dict(file=str(manifest), sha256=expected_sha256)

    def _picture(self, sample):
        key = (sample.file, sample.sha256)
        if key not in self._pictures:
            path = (EVIDENCE/sample.file).resolve()
            if not path.is_relative_to(EVIDENCE.resolve()):
                raise ValueError("Blocker source leaves the evidence directory")
            if hashlib.sha256(path.read_bytes()).hexdigest() != sample.sha256:
                raise ValueError("Pinned blocker source changed")
            picture = Image.open(path).convert("RGB")
            if picture.size not in ((567, 934), (568, 934), (900, 1600)):
                raise ValueError("Unsupported blocker source geometry")
            self._pictures[key] = picture
        return self._pictures[key]

    def _feature(self, sample):
        return patch_feature(self._picture(sample), *sample.center, sample.cell_size)

    def _metrics(self, picture, x, y, cell_size):
        if (picture.size not in ((567, 934), (568, 934), (900, 1600))
                or not all(math.isfinite(v) for v in (x, y, cell_size)) or not 12 <= cell_size <= 150):
            raise ValueError("Unsupported blocker query geometry")
        radius = cell_size*.45
        if x-radius-1 < 0 or y-radius-1 < 0 or x+radius+1 >= picture.width or y+radius+1 >= picture.height:
            raise ValueError("Blocker query leaves the screenshot")
        queries = [patch_feature(picture, x, y, cell_size, offset)
                   for offset in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1))]
        positive = _distances(queries, [feature for _, feature in self.templates])
        negative = _distances(queries, [feature for _, feature in self.negatives])
        index, ni = int(positive.argmin()), int(negative.argmin())
        distance, alternative = float(positive[index]), float(negative[ni])
        brightness = float(np.median(queries[0][1][..., 2]))
        source = self.templates[index][0]
        return dict(family=source.family,
                    strict_feature_match=distance <= .075 and alternative-distance >= .025 and brightness >= .24,
                    template_distance=round(distance, 6), alternative_distance=round(alternative, 6),
                    best_margin=round(alternative-distance, 6), value_median=round(brightness, 6),
                    evidence=source.sample.proof(), negative_evidence=self.negatives[ni][0].proof())

    def classify(self, picture, x, y, cell_size=90):
        base = dict(accepted=False, symbol="U", accepted_tier="rejected", confidence=0.,
                    qualification="Unswappable appearance only; no actor, owner, health, phase, damage or removal inference")
        try:
            metrics = self._metrics(picture, x, y, cell_size)
        except ValueError as error:
            return {**base, "reason": str(error)}
        admitted = picture.size != (900, 1600) or metrics["family"] in self.native_validated_families
        accepted = metrics["strict_feature_match"] and admitted
        return {**base, **metrics, "accepted": accepted,
                "native_validated": metrics["family"] in self.native_validated_families,
                "accepted_tier": "strict" if accepted else "rejected", "confidence": .96 if accepted else 0.,
                "reason": "Strict retained appearance comparison" if admitted else "Native validation pending for this family"}


# Strict L28 source-pinned variants; preserve original classifier metrics.
PREFIX = "ADBBlueStacks/Boot_0f415119-3164-452e-8305-369785ae5694/Screens/"
VARIANTS = (BlockerSample("EmeraldGrinder", Sample(
    PREFIX+"20261109T182138_713480800_BS_L028_PilotPlay_NoOwnedStarters_after.png",
    "f3f4561231ec627593a11d5f98ce456be1da341ba2b4181e92ee6dd30cb6c20f",
    (720, 1180), 90, "Native L28 right-facing horizontal grinder outer-frame appearance")),)
WITNESSES = (
    BlockerSample("EmeraldGrinder", Sample(
        PREFIX+"20261109T182421_371764900_BS_L028_PilotA01_DoubleFlyer_after.png",
        "54f0ef14564d6368751c41c1948cd3c1026808e3c06f927fc178779d8a560c9c",
        (720, 1180), 90, "Native L28 same-attempt separate-frame lower grinder witness")),
    BlockerSample("EmeraldGrinder", Sample(
        PREFIX+"20261109T183306_450309600_BS_L028_PilotA02_RocketFlyer_after.png",
        "c02229889bcb9c79cf01a3b8098a8302b844341acadb347285b3632cd96152fc",
        (630, 1090), 90, "Native L28 same-attempt adjacent-row grinder witness")),
)


class L028VariantBlockers(KnownBlockers):
    def __init__(self):
        super().__init__()
        self.strict_native_variants=[]
        for variant in VARIANTS:
            picture=self._picture(variant.sample)
            if picture.size!=(900,1600):raise ValueError("Native grinder variant geometry changed")
            self.strict_native_variants.append((variant,self._feature(variant.sample)))
        self.strict_native_variant_evidence=[dict(family=v.family,**v.sample.proof()) for v,_ in self.strict_native_variants]
        for witness in WITNESSES:
            result=self._metrics(self._picture(witness.sample),*witness.sample.center,witness.sample.cell_size)
            if not result['strict_feature_match'] or result['family']!=witness.family:
                raise ValueError("Pinned native grinder witness failed unchanged strict gates")
            self.native_validation_evidence.append(dict(query=witness.sample.proof(),**result))

    def _metrics(self,picture,x,y,cell_size):
        original=super()._metrics(picture,x,y,cell_size)
        variants=getattr(self,'strict_native_variants',())
        if picture.size!=(900,1600) or original['strict_feature_match'] or not variants:
            return original
        queries=[patch_feature(picture,x,y,cell_size,offset)
                 for offset in ((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        positive=_distances(queries,[feature for _,feature in variants])
        negative=_distances(queries,[feature for _,feature in self.negatives])
        index,ni=int(positive.argmin()),int(negative.argmin())
        distance,alternative=float(positive[index]),float(negative[ni])
        brightness=float(np.median(queries[0][1][...,2]))
        if not(distance<=.075 and alternative-distance>=.025 and brightness>=.24):
            return original
        source=variants[index][0]
        return dict(family=source.family,strict_feature_match=True,
                    template_distance=round(distance,6),alternative_distance=round(alternative,6),
                    best_margin=round(alternative-distance,6),value_median=round(brightness,6),
                    evidence=source.sample.proof(),negative_evidence=self.negatives[ni][0].proof(),
                    strict_native_variant=True)


# Default bank uses only the unchanged-gate, validated strict extension.
KnownBlockers = L028VariantBlockers


# Strict source-bound occupied Laser-body patches; prior blocker bytes remain intact.
"""Unadopted strict occupied-Laser-body appearance proposal.

U means conservative avoidance of visibly occupied body patches. Actual
swapability, HP, beam behavior, targets and damage are not established here.
Only pinned retained screenshots are read; no device APIs or live writes.
"""
from io import BytesIO
import hashlib
import numpy as np
from PIL import Image
PreviousBlockers = KnownBlockers
from native_violet import Sample,EVIDENCE
from play_visual_moves import patch_feature

LASER_FAMILY='LaserBody'
LASER_PREFIX='ADBBlueStacks/Boot_0be74dd5-3570-407a-b938-f3c46382b1ff/Screens/'
LASER_GRAY_SOURCE=LASER_PREFIX+'20261109T212547_724730700_BS_L030_PilotA03_OrbGreen_before.png'
LASER_GRAY_SHA='350cfa1a3d139ada843826c5f570d7aa2022558b7cc2ab5ebdb9888c844f98dc'
LASER_PINK_SOURCE=LASER_PREFIX+'20261109T212623_515550800_BS_L030_PilotA04_TNTLowerFlyers_after.png'
LASER_PINK_SHA='731f25566b980b5ea46df9a92ef4f720e723ee3d1a6d9c9ff0f69d0435f5dafc'
LASER_L035_PREFIX='ADBBlueStacks/Boot_ba5273e4-ddde-4a44-bc6f-5242248a89c2/Screens/'
LASER_DARK_SOURCE=LASER_L035_PREFIX+'20261110T002502_284980800_BS_L035_PilotQ01_Left80Planning_9_after.png'
LASER_DARK_SHA='e13dd0fe00478722976016bd21684613e22e500e27aba0775a9aa7e72a9ead2a'
LASER_VARIANTS=(
    Sample(LASER_GRAY_SOURCE,LASER_GRAY_SHA,(585,640),90,'Native L30 gray Laser occupied upper body patch'),
    Sample(LASER_GRAY_SOURCE,LASER_GRAY_SHA,(585,730),90,'Native L30 gray Laser occupied lower body patch'),
    Sample(LASER_PINK_SOURCE,LASER_PINK_SHA,(585,640),90,'Native L30 pink Laser occupied upper body patch'),
    Sample(LASER_PINK_SOURCE,LASER_PINK_SHA,(585,730),90,'Native L30 pink Laser occupied lower body patch'),
    Sample(LASER_DARK_SOURCE,LASER_DARK_SHA,(810,730),90,'Native L35 outlined dark lower Laser body patch; no HP/state inference'),
)
LASER_WITNESSES=(
    Sample(LASER_PREFIX+'20261109T212554_331696400_BS_L030_PilotA03_OrbGreen_after.png',
        '0d3653b3ac1611265b03afc72459772fa9276428140aee32289a5ef6566be768',
        (585,1000),90,'Native L30 separate-frame other gray Laser upper body witness'),
    Sample(LASER_PREFIX+'20261109T212554_331696400_BS_L030_PilotA03_OrbGreen_after.png',
        '0d3653b3ac1611265b03afc72459772fa9276428140aee32289a5ef6566be768',
        (585,1090),90,'Native L30 separate-frame other gray Laser lower body witness'),
    Sample(LASER_PREFIX+'20261109T212652_567414900_BS_L030_PilotA05_OrbFlyer_before.png',
        'ff56b4f277d83e88873873cc502a842facd0fc6228d1d740751064d262c4724f',
        (585,640),90,'Native L30 separate-frame same pink Laser upper body witness'),
    Sample(LASER_PREFIX+'20261109T212652_567414900_BS_L030_PilotA05_OrbFlyer_before.png',
        'ff56b4f277d83e88873873cc502a842facd0fc6228d1d740751064d262c4724f',
        (585,730),90,'Native L30 separate-frame same pink Laser lower body witness'),
    Sample(LASER_L035_PREFIX+'20261110T002214_255002200_BS_L035_PilotOpening.png',
        '6a399fd96b8026f49d7b14c3799e12a7e23b236e09e908a11e4fb7a4eae731a1',
        (810,640),90,'Native L35 independent-level upper gray Laser upper body witness'),
    Sample(LASER_L035_PREFIX+'20261110T002214_255002200_BS_L035_PilotOpening.png',
        '6a399fd96b8026f49d7b14c3799e12a7e23b236e09e908a11e4fb7a4eae731a1',
        (810,730),90,'Native L35 independent-level upper gray Laser lower body witness'),
    Sample(LASER_L035_PREFIX+'20261110T002214_255002200_BS_L035_PilotOpening.png',
        '6a399fd96b8026f49d7b14c3799e12a7e23b236e09e908a11e4fb7a4eae731a1',
        (810,1000),90,'Native L35 independent-level lower gray Laser upper body witness'),
    Sample(LASER_L035_PREFIX+'20261110T002214_255002200_BS_L035_PilotOpening.png',
        '6a399fd96b8026f49d7b14c3799e12a7e23b236e09e908a11e4fb7a4eae731a1',
        (810,1090),90,'Native L35 independent-level lower gray Laser lower body witness'),
    Sample(LASER_L035_PREFIX+'20261110T002450_520284100_BS_L035_PilotQ01_Left80Planning_8_after.png',
        '2237eb9095863dc4388e1873342c82015481eae4d9ad56787c5290efb668080f',
        (810,730),90,'Native L35 separate-board same-attempt outlined dark lower body witness'),
)

def laser_picture_for(sample):
    path=(EVIDENCE/sample.file).resolve()
    if not path.is_relative_to(EVIDENCE.resolve()):raise ValueError('Laser source leaves evidence')
    data=path.read_bytes()
    if hashlib.sha256(data).hexdigest()!=sample.sha256:raise ValueError('Pinned Laser source changed')
    with Image.open(BytesIO(data))as opened:
        if opened.format!='PNG'or opened.size!=(900,1600):raise ValueError('Pinned Laser geometry changed')
        return opened.convert('RGB')

class LaserBodyBlockers(PreviousBlockers):
    def __init__(self,allow_fallback=False):
        if allow_fallback:raise ValueError('Laser body recognition never permits relaxed fallback')
        super().__init__()
        self.strict_laser_body_variants=[]
        self.strict_laser_body_evidence=[]
        for sample in LASER_VARIANTS:
            picture=laser_picture_for(sample);feature=patch_feature(picture,*sample.center,90);picture.close()
            self.strict_laser_body_variants.append((sample,feature))
            self.strict_laser_body_evidence.append(dict(family=LASER_FAMILY,**sample.proof()))
        # Older blocker families are explicit alternatives, alongside their
        # existing ordinary/crate/power/Violet negatives. No old template grows.
        self.strict_laser_body_alternatives=list(self.negatives)
        self.strict_laser_body_alternatives.extend((row.sample,feature)for row,feature in self.templates)
        self.strict_laser_body_alternatives.extend((row.sample,feature)for row,feature in self.strict_native_variants)
        evidence=[]
        for sample in LASER_WITNESSES:
            picture=laser_picture_for(sample)
            metrics=self._laser_metrics(picture,*sample.center,90);picture.close()
            if not metrics['strict_feature_match']:raise ValueError('Pinned Laser body witness fails unchanged strict gates')
            evidence.append(dict(query=sample.proof(),**metrics))
        self.native_validated_families=self.native_validated_families|{LASER_FAMILY}
        self.native_validation_evidence.extend(evidence)

    def _laser_metrics(self,picture,x,y,cell_size,*,strict_only=False):
        queries=[patch_feature(picture,x,y,cell_size,offset)for offset in((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        positive=_distances(queries,[feature for _,feature in self.strict_laser_body_variants])
        index=int(positive.argmin())
        distance=float(positive[index])
        # Rejected strict classifications return the unchanged parent result.
        # Keep full diagnostics for constructor/witness calls by default.
        if strict_only and not distance<=.075:return None
        negative=_distances(queries,[feature for _,feature in self.strict_laser_body_alternatives])
        ni=int(negative.argmin())
        alternative=float(negative[ni])
        brightness=float(np.median(queries[0][1][...,2]))
        return dict(family=LASER_FAMILY,strict_feature_match=distance<=.075 and alternative-distance>=.025 and brightness>=.24,
            template_distance=round(distance,6),alternative_distance=round(alternative,6),
            best_margin=round(alternative-distance,6),value_median=round(brightness,6),
            evidence=self.strict_laser_body_variants[index][0].proof(),
            negative_evidence=self.strict_laser_body_alternatives[ni][0].proof())

    def classify(self,picture,x,y,cell_size=90):
        original=super().classify(picture,x,y,cell_size)
        if(original['accepted']or original.get('strict_feature_match')or picture.size!=(900,1600)
            or cell_size!=90 or'template_distance'not in original or not getattr(self,'strict_laser_body_variants',())
            or LASER_FAMILY not in self.native_validated_families):return original
        metrics=self._laser_metrics(picture,x,y,cell_size,strict_only=True)
        if metrics is None or not metrics['strict_feature_match']:return original
        return dict(accepted=True,symbol='U',accepted_tier='strict',confidence=.96,**metrics,native_validated=True,
            qualification='Conservative avoidance of visibly occupied body patches only; actual swapability, HP, beam behavior, targets and damage are unverified',
            reason='Strict pinned native occupied-body comparison; no beam/cell-mask inference',strict_laser_body_variant=True)


# U is conservative body avoidance only; no observed physical swapability rule.
KnownBlockers = LaserBodyBlockers


# Strict L39 horizontal gray-tip appearance; preceding source remains exact.
"""Unadopted, source-pinned native L39 horizontal gray-tip appearance.

One descriptor extends the existing EmeraldGray family at unchanged gates.
Only rejected native90px queries whose parent best family is EmeraldGray may
try it. No HP, actor, target, damage, floor or removal rules are inferred.
"""
from io import BytesIO
import hashlib
import numpy as np
from PIL import Image

RodTipPreviousBlockers = KnownBlockers
from native_violet import Sample, EVIDENCE
from play_visual_moves import patch_feature

ROD_TIP_FAMILY = 'EmeraldGray'
ROD_TIP_PREFIX = 'ADBBlueStacks/Boot_6609f18e-aa76-4926-8fb7-47438d448dfc/Screens/'
ROD_TIP_SOURCE = ROD_TIP_PREFIX+'20261110T020226_006706000_BS_L039_PilotQ01Review.png'
ROD_TIP_SHA = '273427f17fe69f36bb1e3b90fa9bb376b82bea95d7403c634d754251fa79e047'
ROD_TIP_WITNESS = ROD_TIP_PREFIX+'20261110T020352_796174700_BS_L039_PilotA01_EntryTNT_after.png'
ROD_TIP_WITNESS_SHA = 'd30fc4bb5dd92d8638a03d4878fcbedffb4e3eab768300757aeff98fe203ce6e'
ROD_TIP_VARIANTS = (
    Sample(ROD_TIP_SOURCE, ROD_TIP_SHA, (270,820), 90,
           'Native L39 horizontal gray rod tapered right tip'),
)
ROD_TIP_WITNESSES = tuple(
    Sample(ROD_TIP_WITNESS, ROD_TIP_WITNESS_SHA, center, 90,
           'Native L39 separate-board horizontal gray tip witness')
    for center in ((270,820),(630,820),(360,910),(540,910))
)


def rod_tip_picture_for(sample):
    path = (EVIDENCE/sample.file).resolve()
    if not path.is_relative_to(EVIDENCE.resolve()):
        raise ValueError('Gray-tip source leaves evidence')
    data = path.read_bytes()
    if hashlib.sha256(data).hexdigest() != sample.sha256:
        raise ValueError('Pinned gray-tip source changed')
    with Image.open(BytesIO(data)) as opened:
        if opened.format != 'PNG' or opened.size != (900,1600):
            raise ValueError('Pinned gray-tip geometry changed')
        return opened.convert('RGB')


class L039GrayTipBlockers(RodTipPreviousBlockers):
    def __init__(self, allow_fallback=False):
        if allow_fallback:
            raise ValueError('Gray-tip recognition never permits relaxed fallback')
        super().__init__()
        self.strict_rod_tip_variants = []
        self.strict_rod_tip_evidence = []
        for sample in ROD_TIP_VARIANTS:
            picture = rod_tip_picture_for(sample)
            feature = patch_feature(picture,*sample.center,90)
            picture.close()
            self.strict_rod_tip_variants.append((sample,feature))
            self.strict_rod_tip_evidence.append(dict(family=ROD_TIP_FAMILY,**sample.proof()))
        # Existing non-gray blocker families remain explicit alternatives. Gray
        # is the same admitted appearance family, not a competing new mechanic.
        self.strict_rod_tip_alternatives = list(self.negatives)
        self.strict_rod_tip_alternatives.extend(
            (row.sample,feature) for row,feature in self.templates
            if row.family != ROD_TIP_FAMILY)
        self.strict_rod_tip_alternatives.extend(
            (row.sample,feature) for row,feature in self.strict_native_variants
            if row.family != ROD_TIP_FAMILY)
        self.strict_rod_tip_alternatives.extend(self.strict_laser_body_variants)
        for sample in ROD_TIP_WITNESSES:
            picture = rod_tip_picture_for(sample)
            original = RodTipPreviousBlockers.classify(self,picture,*sample.center,90)
            result = self._rod_tip_metrics(picture,*sample.center,90)
            picture.close()
            if (original.get('family') != ROD_TIP_FAMILY
                    or original.get('strict_feature_match') or original['accepted']
                    or not result['strict_feature_match']):
                raise ValueError('Pinned gray-tip witness fails unchanged strict extension')
            self.native_validation_evidence.append(dict(query=sample.proof(),**result))

    def _rod_tip_metrics(self,picture,x,y,cell_size,*,strict_only=False):
        queries = [patch_feature(picture,x,y,cell_size,offset)
                   for offset in ((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        positive = _distances(queries,[feature for _,feature in self.strict_rod_tip_variants])
        index = int(positive.argmin())
        distance = float(positive[index])
        # Preserve the existing positive-distance gate before the larger
        # alternative bank. Full raw diagnostics remain available to witnesses.
        if strict_only and not distance <= .075:
            return None
        negative = _distances(queries,[feature for _,feature in self.strict_rod_tip_alternatives])
        ni = int(negative.argmin())
        alternative = float(negative[ni])
        brightness = float(np.median(queries[0][1][...,2]))
        return dict(family=ROD_TIP_FAMILY,
            strict_feature_match=distance<=.075 and alternative-distance>=.025 and brightness>=.24,
            template_distance=round(distance,6),alternative_distance=round(alternative,6),
            best_margin=round(alternative-distance,6),value_median=round(brightness,6),
            evidence=self.strict_rod_tip_variants[index][0].proof(),
            negative_evidence=self.strict_rod_tip_alternatives[ni][0].proof())

    def classify(self,picture,x,y,cell_size=90):
        original = super().classify(picture,x,y,cell_size)
        if (original['accepted'] or original.get('strict_feature_match')
                or original.get('family') != ROD_TIP_FAMILY
                or picture.size != (900,1600) or cell_size != 90
                or 'template_distance' not in original
                or ROD_TIP_FAMILY not in self.native_validated_families
                or not getattr(self,'strict_rod_tip_variants',())):
            return original
        metrics = self._rod_tip_metrics(picture,x,y,cell_size,strict_only=True)
        if metrics is None or not metrics['strict_feature_match']:
            return original
        return {**original,**metrics, 'accepted':True, 'accepted_tier':'strict',
            'confidence':.96, 'native_validated':True,
            'reason':'Strict pinned native gray-tip appearance comparison',
            'strict_rod_tip_variant':True}


KnownBlockers = L039GrayTipBlockers


# Separate unchanged-gate native L39 appearance extension.
"""Unadopted, source-pinned native L39 exposed-green horizontal shaft patch appearance.

One descriptor extends the existing EmeraldGray family at unchanged gates.
Only rejected native90px queries whose parent best family is EmeraldGray may
try it. No HP, actor, target, damage, floor or removal rules are inferred.
"""
from io import BytesIO
import hashlib
import numpy as np
from PIL import Image

ExposedHorizontalPreviousBlockers = KnownBlockers
from native_violet import Sample, EVIDENCE
from play_visual_moves import patch_feature

EXPOSED_HORIZONTAL_FAMILY = 'EmeraldGray'
EXPOSED_HORIZONTAL_PREFIX = 'ADBBlueStacks/Boot_6609f18e-aa76-4926-8fb7-47438d448dfc/Screens/'
EXPOSED_HORIZONTAL_SOURCE = 'ADBBlueStacks/Boot_6609f18e-aa76-4926-8fb7-47438d448dfc/Screens/20261110T020856_678214600_BS_L039_PilotQ02Review.png'
EXPOSED_HORIZONTAL_SHA = '2f755ce0fafdf0ebcd45314edb07fbcf57171571f86b5d7b17f7bdb3366990f9'
EXPOSED_HORIZONTAL_WITNESS = 'ADBBlueStacks/Boot_6609f18e-aa76-4926-8fb7-47438d448dfc/Screens/20261110T021028_079560000_BS_L039_PilotA03_RocketVertical_after.png'
EXPOSED_HORIZONTAL_WITNESS_SHA = 'ebab9398334e5f1a42b1f40541127cb1eadff469906972d044ee0561711df086'
EXPOSED_HORIZONTAL_VARIANTS = (
    Sample(EXPOSED_HORIZONTAL_SOURCE, EXPOSED_HORIZONTAL_SHA, (180, 910), 90,
           'Native L39 exposed-green horizontal shaft patch'),
)
EXPOSED_HORIZONTAL_WITNESSES = tuple(
    Sample(EXPOSED_HORIZONTAL_WITNESS, EXPOSED_HORIZONTAL_WITNESS_SHA, center, 90,
           'Native L39 separate-board exposed-green horizontal shaft patch witness')
    for center in ((180, 910), (270, 910), (630, 910), (720, 910))
)


def exposed_horizontal_picture_for(sample):
    path = (EVIDENCE/sample.file).resolve()
    if not path.is_relative_to(EVIDENCE.resolve()):
        raise ValueError('Exposed-green horizontal shaft patch source leaves evidence')
    data = path.read_bytes()
    if hashlib.sha256(data).hexdigest() != sample.sha256:
        raise ValueError('Pinned exposed-green horizontal shaft patch source changed')
    with Image.open(BytesIO(data)) as opened:
        if opened.format != 'PNG' or opened.size != (900,1600):
            raise ValueError('Pinned exposed-green horizontal shaft patch geometry changed')
        return opened.convert('RGB')


class L039ExposedHorizontalBlockers(ExposedHorizontalPreviousBlockers):
    def __init__(self, allow_fallback=False):
        if allow_fallback:
            raise ValueError('Exposed-green horizontal shaft patch recognition never permits relaxed fallback')
        super().__init__()
        self.strict_exposed_horizontal_variants = []
        self.strict_exposed_horizontal_evidence = []
        for sample in EXPOSED_HORIZONTAL_VARIANTS:
            picture = exposed_horizontal_picture_for(sample)
            feature = patch_feature(picture,*sample.center,90)
            picture.close()
            self.strict_exposed_horizontal_variants.append((sample,feature))
            self.strict_exposed_horizontal_evidence.append(dict(family=EXPOSED_HORIZONTAL_FAMILY,**sample.proof()))
        # Existing non-gray blocker families remain explicit alternatives. Gray
        # is the same admitted appearance family, not a competing new mechanic.
        self.strict_exposed_horizontal_alternatives = list(self.negatives)
        self.strict_exposed_horizontal_alternatives.extend(
            (row.sample,feature) for row,feature in self.templates
            if row.family != EXPOSED_HORIZONTAL_FAMILY)
        self.strict_exposed_horizontal_alternatives.extend(
            (row.sample,feature) for row,feature in self.strict_native_variants
            if row.family != EXPOSED_HORIZONTAL_FAMILY)
        self.strict_exposed_horizontal_alternatives.extend(self.strict_laser_body_variants)
        for sample in EXPOSED_HORIZONTAL_WITNESSES:
            picture = exposed_horizontal_picture_for(sample)
            original = ExposedHorizontalPreviousBlockers.classify(self,picture,*sample.center,90)
            result = self._exposed_horizontal_metrics(picture,*sample.center,90)
            picture.close()
            if (original.get('family') != EXPOSED_HORIZONTAL_FAMILY
                    or original.get('strict_feature_match') or original['accepted']
                    or not result['strict_feature_match']):
                raise ValueError('Pinned exposed-green horizontal shaft patch witness fails unchanged strict extension')
            self.native_validation_evidence.append(dict(query=sample.proof(),**result))

    def _exposed_horizontal_metrics(self,picture,x,y,cell_size,*,strict_only=False):
        queries = [patch_feature(picture,x,y,cell_size,offset)
                   for offset in ((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        positive = _distances(queries,[feature for _,feature in self.strict_exposed_horizontal_variants])
        index = int(positive.argmin())
        distance = float(positive[index])
        # Preserve the existing positive-distance gate before the larger
        # alternative bank. Full raw diagnostics remain available to witnesses.
        if strict_only and not distance <= .075:
            return None
        negative = _distances(queries,[feature for _,feature in self.strict_exposed_horizontal_alternatives])
        ni = int(negative.argmin())
        alternative = float(negative[ni])
        brightness = float(np.median(queries[0][1][...,2]))
        return dict(family=EXPOSED_HORIZONTAL_FAMILY,
            strict_feature_match=distance<=.075 and alternative-distance>=.025 and brightness>=.24,
            template_distance=round(distance,6),alternative_distance=round(alternative,6),
            best_margin=round(alternative-distance,6),value_median=round(brightness,6),
            evidence=self.strict_exposed_horizontal_variants[index][0].proof(),
            negative_evidence=self.strict_exposed_horizontal_alternatives[ni][0].proof())

    def classify(self,picture,x,y,cell_size=90):
        original = super().classify(picture,x,y,cell_size)
        if (original['accepted'] or original.get('strict_feature_match')
                or original.get('family') != EXPOSED_HORIZONTAL_FAMILY
                or picture.size != (900,1600) or cell_size != 90
                or 'template_distance' not in original
                or EXPOSED_HORIZONTAL_FAMILY not in self.native_validated_families
                or not getattr(self,'strict_exposed_horizontal_variants',())):
            return original
        metrics = self._exposed_horizontal_metrics(picture,x,y,cell_size,strict_only=True)
        if metrics is None or not metrics['strict_feature_match']:
            return original
        return {**original,**metrics, 'accepted':True, 'accepted_tier':'strict',
            'confidence':.96, 'native_validated':True,
            'reason':'Strict pinned native exposed-green horizontal shaft patch appearance comparison',
            'strict_exposed_horizontal_variant':True}


KnownBlockers = L039ExposedHorizontalBlockers


# Separate unchanged-gate native L39 appearance extension.
"""Unadopted, source-pinned native L39 exposed-green vertical upper tip patch appearance.

One descriptor extends the existing EmeraldGray family at unchanged gates.
Only rejected native90px queries whose parent best family is EmeraldGray may
try it. No HP, actor, target, damage, floor or removal rules are inferred.
"""
from io import BytesIO
import hashlib
import numpy as np
from PIL import Image

ExposedVerticalPreviousBlockers = KnownBlockers
from native_violet import Sample, EVIDENCE
from play_visual_moves import patch_feature

EXPOSED_VERTICAL_FAMILY = 'EmeraldGray'
EXPOSED_VERTICAL_PREFIX = 'ADBBlueStacks/Boot_6609f18e-aa76-4926-8fb7-47438d448dfc/Screens/'
EXPOSED_VERTICAL_SOURCE = 'ADBBlueStacks/Boot_6609f18e-aa76-4926-8fb7-47438d448dfc/Screens/20261110T020856_678214600_BS_L039_PilotQ02Review.png'
EXPOSED_VERTICAL_SHA = '2f755ce0fafdf0ebcd45314edb07fbcf57171571f86b5d7b17f7bdb3366990f9'
EXPOSED_VERTICAL_WITNESS = 'ADBBlueStacks/Boot_6609f18e-aa76-4926-8fb7-47438d448dfc/Screens/20261110T021028_079560000_BS_L039_PilotA03_RocketVertical_after.png'
EXPOSED_VERTICAL_WITNESS_SHA = 'ebab9398334e5f1a42b1f40541127cb1eadff469906972d044ee0561711df086'
EXPOSED_VERTICAL_VARIANTS = (
    Sample(EXPOSED_VERTICAL_SOURCE, EXPOSED_VERTICAL_SHA, (90, 1000), 90,
           'Native L39 exposed-green vertical upper tip patch'),
)
EXPOSED_VERTICAL_WITNESSES = tuple(
    Sample(EXPOSED_VERTICAL_WITNESS, EXPOSED_VERTICAL_WITNESS_SHA, center, 90,
           'Native L39 separate-board exposed-green vertical upper tip patch witness')
    for center in ((90, 1000), (450, 1000))
)


def exposed_vertical_picture_for(sample):
    path = (EVIDENCE/sample.file).resolve()
    if not path.is_relative_to(EVIDENCE.resolve()):
        raise ValueError('Exposed-green vertical upper tip patch source leaves evidence')
    data = path.read_bytes()
    if hashlib.sha256(data).hexdigest() != sample.sha256:
        raise ValueError('Pinned exposed-green vertical upper tip patch source changed')
    with Image.open(BytesIO(data)) as opened:
        if opened.format != 'PNG' or opened.size != (900,1600):
            raise ValueError('Pinned exposed-green vertical upper tip patch geometry changed')
        return opened.convert('RGB')


class L039ExposedVerticalTipBlockers(ExposedVerticalPreviousBlockers):
    def __init__(self, allow_fallback=False):
        if allow_fallback:
            raise ValueError('Exposed-green vertical upper tip patch recognition never permits relaxed fallback')
        super().__init__()
        self.strict_exposed_vertical_variants = []
        self.strict_exposed_vertical_evidence = []
        for sample in EXPOSED_VERTICAL_VARIANTS:
            picture = exposed_vertical_picture_for(sample)
            feature = patch_feature(picture,*sample.center,90)
            picture.close()
            self.strict_exposed_vertical_variants.append((sample,feature))
            self.strict_exposed_vertical_evidence.append(dict(family=EXPOSED_VERTICAL_FAMILY,**sample.proof()))
        # Existing non-gray blocker families remain explicit alternatives. Gray
        # is the same admitted appearance family, not a competing new mechanic.
        self.strict_exposed_vertical_alternatives = list(self.negatives)
        self.strict_exposed_vertical_alternatives.extend(
            (row.sample,feature) for row,feature in self.templates
            if row.family != EXPOSED_VERTICAL_FAMILY)
        self.strict_exposed_vertical_alternatives.extend(
            (row.sample,feature) for row,feature in self.strict_native_variants
            if row.family != EXPOSED_VERTICAL_FAMILY)
        self.strict_exposed_vertical_alternatives.extend(self.strict_laser_body_variants)
        for sample in EXPOSED_VERTICAL_WITNESSES:
            picture = exposed_vertical_picture_for(sample)
            original = ExposedVerticalPreviousBlockers.classify(self,picture,*sample.center,90)
            result = self._exposed_vertical_metrics(picture,*sample.center,90)
            picture.close()
            if (original.get('family') != EXPOSED_VERTICAL_FAMILY
                    or original.get('strict_feature_match') or original['accepted']
                    or not result['strict_feature_match']):
                raise ValueError('Pinned exposed-green vertical upper tip patch witness fails unchanged strict extension')
            self.native_validation_evidence.append(dict(query=sample.proof(),**result))

    def _exposed_vertical_metrics(self,picture,x,y,cell_size,*,strict_only=False):
        queries = [patch_feature(picture,x,y,cell_size,offset)
                   for offset in ((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        positive = _distances(queries,[feature for _,feature in self.strict_exposed_vertical_variants])
        index = int(positive.argmin())
        distance = float(positive[index])
        # Preserve the existing positive-distance gate before the larger
        # alternative bank. Full raw diagnostics remain available to witnesses.
        if strict_only and not distance <= .075:
            return None
        negative = _distances(queries,[feature for _,feature in self.strict_exposed_vertical_alternatives])
        ni = int(negative.argmin())
        alternative = float(negative[ni])
        brightness = float(np.median(queries[0][1][...,2]))
        return dict(family=EXPOSED_VERTICAL_FAMILY,
            strict_feature_match=distance<=.075 and alternative-distance>=.025 and brightness>=.24,
            template_distance=round(distance,6),alternative_distance=round(alternative,6),
            best_margin=round(alternative-distance,6),value_median=round(brightness,6),
            evidence=self.strict_exposed_vertical_variants[index][0].proof(),
            negative_evidence=self.strict_exposed_vertical_alternatives[ni][0].proof())

    def classify(self,picture,x,y,cell_size=90):
        original = super().classify(picture,x,y,cell_size)
        if (original['accepted'] or original.get('strict_feature_match')
                or original.get('family') != EXPOSED_VERTICAL_FAMILY
                or picture.size != (900,1600) or cell_size != 90
                or 'template_distance' not in original
                or EXPOSED_VERTICAL_FAMILY not in self.native_validated_families
                or not getattr(self,'strict_exposed_vertical_variants',())):
            return original
        metrics = self._exposed_vertical_metrics(picture,x,y,cell_size,strict_only=True)
        if metrics is None or not metrics['strict_feature_match']:
            return original
        return {**original,**metrics, 'accepted':True, 'accepted_tier':'strict',
            'confidence':.96, 'native_validated':True,
            'reason':'Strict pinned native exposed-green vertical upper tip patch appearance comparison',
            'strict_exposed_vertical_variant':True}


KnownBlockers = L039ExposedVerticalTipBlockers


# Strict native41 GothicEgg occupied-body appearance; exact preceding bytes preserved.
"""PRIVATE retained-image descriptor: U is avoidance only, not HP/hatching/damage."""
from io import BytesIO
EggPreviousBlockers = KnownBlockers
EGG_FAMILY = 'GothicEgg'
EGG_PARENT_FAMILIES = frozenset(('Coin','EmeraldGray','EmeraldGreen','Bulb'))
EGG_VARIANTS = (
    Sample('ADBBlueStacks/Boot_8c0c70ee-51b7-49f8-9d24-42ad74929477/Screens/20261110T090050_140165700_BS_L041_A01_GothicEggIntro_after.png','39bf0e289aa2c3dc36241b921d4b7b1462169cd77ad0c2fa0acf422112343c1b',(90, 508),90,'Native41 reviewed intactGothicEgg occupied-body appearance template'),
    Sample('ADBBlueStacks/Boot_8c0c70ee-51b7-49f8-9d24-42ad74929477/Screens/20261110T090050_140165700_BS_L041_A01_GothicEggIntro_after.png','39bf0e289aa2c3dc36241b921d4b7b1462169cd77ad0c2fa0acf422112343c1b',(360, 868),90,'Native41 reviewed intactGothicEgg occupied-body appearance template'),
    Sample('ADBBlueStacks/Boot_8c0c70ee-51b7-49f8-9d24-42ad74929477/Screens/20261110T090050_140165700_BS_L041_A01_GothicEggIntro_after.png','39bf0e289aa2c3dc36241b921d4b7b1462169cd77ad0c2fa0acf422112343c1b',(630, 1228),90,'Native41 reviewed intactGothicEgg occupied-body appearance template'),
)
EGG_WITNESSES = (
    Sample('ADBBlueStacks/Boot_8c0c70ee-51b7-49f8-9d24-42ad74929477/Screens/20261110T090234_082631400_BS_L041_A01_A01_RightBlueMatch_after.png','5fc0fdd699252996f4f8da9f2abb7166c661212a865bd250e1413929aa2e3704',(180, 508),90,'Native41 separate afterA01Egg occupied-body appearance witness'),
    Sample('ADBBlueStacks/Boot_8c0c70ee-51b7-49f8-9d24-42ad74929477/Screens/20261110T090234_082631400_BS_L041_A01_A01_RightBlueMatch_after.png','5fc0fdd699252996f4f8da9f2abb7166c661212a865bd250e1413929aa2e3704',(270, 958),90,'Native41 separate afterA01Egg occupied-body appearance witness'),
    Sample('ADBBlueStacks/Boot_8c0c70ee-51b7-49f8-9d24-42ad74929477/Screens/20261110T090234_082631400_BS_L041_A01_A01_RightBlueMatch_after.png','5fc0fdd699252996f4f8da9f2abb7166c661212a865bd250e1413929aa2e3704',(450, 1228),90,'Native41 separate afterA01Egg occupied-body appearance witness'),
    Sample('ADBBlueStacks/Boot_8c0c70ee-51b7-49f8-9d24-42ad74929477/Screens/20261110T090326_507756900_BS_L041_A01_A02_TNTRocket_after.png','657fa36026cff3bc74daed5fd64367f84578e1ea4aba93d771b09d0bede6e92f',(180, 868),90,'Native41 separate afterA02Egg occupied-body appearance witness'),
    Sample('ADBBlueStacks/Boot_8c0c70ee-51b7-49f8-9d24-42ad74929477/Screens/20261110T090326_507756900_BS_L041_A01_A02_TNTRocket_after.png','657fa36026cff3bc74daed5fd64367f84578e1ea4aba93d771b09d0bede6e92f',(450, 1048),90,'Native41 separate afterA02Egg occupied-body appearance witness'),
    Sample('ADBBlueStacks/Boot_8c0c70ee-51b7-49f8-9d24-42ad74929477/Screens/20261110T090326_507756900_BS_L041_A01_A02_TNTRocket_after.png','657fa36026cff3bc74daed5fd64367f84578e1ea4aba93d771b09d0bede6e92f',(90, 1228),90,'Native41 separate afterA02Egg occupied-body appearance witness'),
)

def egg_picture_for(sample):
    path=(EVIDENCE/sample.file).resolve()
    if not path.is_relative_to(EVIDENCE.resolve()):raise ValueError('Egg source leaves retained evidence')
    raw=path.read_bytes()
    if hashlib.sha256(raw).hexdigest()!=sample.sha256:raise ValueError('PinnedEgg source changed')
    with Image.open(BytesIO(raw))as opened:
        if opened.format!='PNG'or opened.size!=(900,1600):raise ValueError('PinnedEgg native geometry changed')
        return opened.convert('RGB')

class L041GothicEggBlockers(EggPreviousBlockers):
    def __init__(self,allow_fallback=False):
        if allow_fallback:raise ValueError('Egg descriptor never permits relaxed fallback')
        super().__init__()
        self.strict_egg_variants=[]
        for sample in EGG_VARIANTS:
            picture=egg_picture_for(sample);feature=patch_feature(picture,*sample.center,90);picture.close()
            self.strict_egg_variants.append((sample,feature))
        self.strict_egg_evidence=[dict(family=EGG_FAMILY,**sample.proof())for sample,_ in self.strict_egg_variants]
        self.strict_egg_alternatives=list(self.negatives)
        self.strict_egg_alternatives.extend((row.sample,feature)for row,feature in self.templates)
        self.strict_egg_alternatives.extend((row.sample,feature)for row,feature in self.strict_native_variants)
        for name in ('strict_laser_body_variants','strict_rod_tip_variants','strict_exposed_horizontal_variants','strict_exposed_vertical_variants'):
            self.strict_egg_alternatives.extend(getattr(self,name))
        witnesses=[]
        for sample in EGG_WITNESSES:
            picture=egg_picture_for(sample)
            original=EggPreviousBlockers.classify(self,picture,*sample.center,90)
            metrics=self._egg_metrics(picture,*sample.center,90);picture.close()
            if original['accepted']or original.get('strict_feature_match')or original.get('family')not in EGG_PARENT_FAMILIES:
                raise ValueError('Egg parent witness no longer rejected/non-strict at reviewed family')
            if not metrics['strict_feature_match']:raise ValueError('PinnedEgg separateframe witness fails unchanged strict gates')
            witnesses.append(dict(query=sample.proof(),**metrics))
        self.native_validated_families=self.native_validated_families|{EGG_FAMILY}
        self.native_validation_evidence.extend(witnesses)

    def _egg_metrics(self,picture,x,y,cell_size,*,strict_only=False):
        queries=[patch_feature(picture,x,y,cell_size,offset)for offset in((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        positive=_distances(queries,[feature for _,feature in self.strict_egg_variants]);index=int(positive.argmin());distance=float(positive[index])
        if strict_only and not distance<=.075:return None
        negative=_distances(queries,[feature for _,feature in self.strict_egg_alternatives]);ni=int(negative.argmin());alternative=float(negative[ni])
        brightness=float(np.median(queries[0][1][...,2]))
        return dict(family=EGG_FAMILY,strict_feature_match=distance<=.075 and alternative-distance>=.025 and brightness>=.24,
                    template_distance=round(distance,6),alternative_distance=round(alternative,6),best_margin=round(alternative-distance,6),
                    value_median=round(brightness,6),evidence=self.strict_egg_variants[index][0].proof(),negative_evidence=self.strict_egg_alternatives[ni][0].proof())

    def classify(self,picture,x,y,cell_size=90):
        original=super().classify(picture,x,y,cell_size)
        if(original['accepted']or original.get('strict_feature_match')or picture.size!=(900,1600)or cell_size!=90
           or'template_distance'not in original or original.get('family')not in EGG_PARENT_FAMILIES
           or EGG_FAMILY not in self.native_validated_families or not getattr(self,'strict_egg_variants',())):return original
        metrics=self._egg_metrics(picture,x,y,cell_size,strict_only=True)
        if metrics is None or not metrics['strict_feature_match']:return original
        return dict(accepted=True,symbol='U',accepted_tier='strict',confidence=.96,**metrics,native_validated=True,
                    strict_egg_body_variant=True,reason='Strict pinned nativeGothicEgg occupied-body appearance comparison',
                    qualification='Conservative visibly occupied-body avoidance only. No swapability, HP, hatching, state, damage, birth, targeting, count or removal model; physical mask/endpoint/action/source/counter/guard rules unchanged.')

KnownBlockers = L041GothicEggBlockers
