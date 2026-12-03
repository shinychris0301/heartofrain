"""Advisory move-counter reading for the reviewed 900x1600 BlueStacks layout.

Reads only supplied screenshots. No device/window APIs, input or ledger writes.
Native calibration is limited; a reading does not prove current game state.
"""
from __future__ import annotations

import argparse
import hashlib
import itertools
import json
from pathlib import Path

import numpy as np
from PIL import Image

from read_hud import MoveReader, glyph
from gold_native_digits import GoldNativeDigits, counter_faces
from native_moves_label import MovesLabelInspector
from purple_native_digits import PurpleNativeDigits


ROOT = Path(__file__).resolve().parents[3]
NATIVE = ROOT / "Verification/Evidence/MatchVillains237/ADBBlueStacks"
ANCHOR_SOURCE = NATIVE / (
    "Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/"
    "20261109T073413_463063800_BS_L001_A01_Tutorial_GreenDown_after.png"
)
ANCHOR_SHA256 = "d5278afdcc97245327c3f1e766559f41f9eea6e6fb01efd136b454b5ffdb13d7"
PURPLE_ALTERNATE_ANCHOR_SOURCES = (
    ("Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
     "20261109T130723_109706200_BS_L011_Q01_NativeEmerald_1_before_6.png",
     "68c168a8817faa44ebb7327b83d44a14f5c62d318a034f3106c5c5995de98262"),
)
ALTERNATE_ANCHOR_SOURCES = (
    ("Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
     "20261109T124703_126727000_BS_L010_A01_TutorialRedRight_after.png",
     "064f5fa59dc031c981833e9ea53f21ce8db353df792ceb1b903af6c5446dd173"),
    ("Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
     "20261109T125337_192763400_BS_L010_A08_RocketV_Col6_after.png",
     "457bde615c03a08fe6654096379dac4172c199a5b34495d3a9f47709064e4d93"),
)
ANCHOR_BOX = (78, 121, 205, 157)
COUNTER_BOX = (75, 175, 198, 256)
VALIDATED_NATIVE_VALUES = (37, 36, 35, 34, 33, 32, 31, 30, 29, 28, 27, 26, 25, 24, 23, 22, 21, 20, 19, 18, 17, 16, 15, 14, 13, 12, 11, 10)
PINNED_LITERAL_COUNTERS = (
    (25, "20261109T074120_422972700_BS_L001_A05_YellowV4_after.png",
     "8da24628cb4657dac5ce1699aafefc83fac746dd76cc4cb898265b5fe25a733a"),
    (23, "20261109T074354_601999600_BS_L001_A07_LowerYellowH3_after.png",
     "43bfd7e4af6c9ce97ee65bd94f6beee9749fb7a87578c35c5f586a4fb7c8676a"),
    (20, "20261109T074854_993909600_BS_L001_A10_Settled20_C7.png",
     "42873cff7ef36386f18ede54c42aef3669d0c761db9a554a304af5bd27d42b1b"),
    (18, "20261109T075143_522276400_BS_L001_A12_LeftGreenSquare_BlueV3_after.png",
     "cd9853bec23d6753a563f486660e17d0a49cf1ab35baec9c23fbbac01475c070"),
    (17, "20261109T075255_252624200_BS_L001_A13_RocketH_Up_Control_after.png",
     "3d70dfe5240adb81a95a687a8bab61d73aaac8c0b15657d4735eb219d8ad14ac"),
    (15, "20261109T084717_903041400_BS_L002_B04_3_after_5.png",
     "7e06942769c7e5d28e3e645c1056e822befc453c60c25067beb73fef66e5cbfe"),
    (14, "20261109T091203_235688400_BS_L003_B05_1_after_5.png",
     "70f1194f705373ba7dcc448d556d15be24ed3dc83dff70ec19b67250d3c21b86"),
    (13, "20261109T091439_799171600_BS_L003_A17_LeftRocketV_after.png",
     "263aa32f5ce44aa3a3792c6d1fad98eb41e12d88443ed0d4dc462c85c67fb392"),
    (35, "20261109T100556_099798200_BS_L006_A01_GreenH4_after.png",
     "e5e77336c2c5f0b8b4c9323246678371924a9d2c923f27b71deec884736d890a"),
    (34, "20261109T101253_431601100_BS_L006_A02_RocketV_after.png",
     "e4a838163a68e717f57602f5bbb0dfc90141d95d54ce64afa023b99989596037"),
    (33, "20261109T101612_280817400_BS_L006_A03_RedH4_after.png",
     "98b589df564138fb0e4de9b91a36008c6ac79e1173bd54c3dc566135faffa62e"),
    (32, "20261109T101719_359167200_BS_L006_A04_RocketV_after.png",
     "03de1d41eb26f63d512c284dcc2c45d6b22e790be0c05654e2786d22fcacb563"),
    (31, "20261109T102004_513324400_BS_L006_A05_BlueH3_after.png",
     "fb3354fa9c578fd5b4f6415ae0573f685297bad0cadb0b26450e5dbc0c4554ec"),
    (12, "20261109T104013_900668100_BS_L006_Q09_1_after.png",
     "cfa9ecfeee3b9a6934bd5ec378df719c1c4b969acde76f536d912f16a4d14be2"),
    (11, "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
     "20261109T122014_785385100_BS_L008_Q04_CratesUnexcluded_5_after.png",
     "324c6d2e47b585cd190c5b6dc303c4f3e9b46ab91ab0ab38a2815a01c772c100"),
    (10, "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
     "20261109T124142_450970500_BS_L009_Q02_4_after_retry_4.png",
     "5c7142cf64bcb40ab981560d26d877cf0bf160e3432ded2fe8386c187e46eb47"),
    (27, "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
     "20261109T124703_126727000_BS_L010_A01_TutorialRedRight_after.png",
     "064f5fa59dc031c981833e9ea53f21ce8db353df792ceb1b903af6c5446dd173"),
    (26, "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
     "20261109T124855_761570400_BS_L010_A02_RightRedV3_after.png",
     "c5a69599680ed481b0eb991693a615f4eb7709056f0e1ed648696200032b8851"),
    (25, "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
     "20261109T124937_710776700_BS_L010_A03_TopTNT_after.png",
     "c8e215ff395c80b853970054ccc1d2485d53381a39140dae0582c2db2ca73133"),
    (20, "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
     "20261109T125337_192763400_BS_L010_A08_RocketV_Col6_after.png",
     "457bde615c03a08fe6654096379dac4172c199a5b34495d3a9f47709064e4d93"),
    (28, "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
     "20261109T131735_431108700_BS_L012_Q01_CratesOnlyLowerActorExclusions_2_after_retry_4.png",
     "baf94f16c8c14f6fa914ba521bfdaff56fca461d08cc21b6f1f986e5c073838e"),
)


def counter_mask(picture):
    rgb = np.asarray(picture.crop(COUNTER_BOX))
    return (rgb[..., 0] < 150) & (rgb[..., 1] < 110) & (rgb[..., 2] < 170)


class NativeMoveReader:
    def __init__(self):
        # Reuse the existing reviewed numeric descriptors and thresholds. No
        # native glyph is added to that bank, and the legacy reader is unchanged.
        self.numeric = MoveReader()
        self.gold_numeric = GoldNativeDigits()
        self.moves_label = MovesLabelInspector()
        self.purple_native = PurpleNativeDigits()
        if hashlib.sha256(ANCHOR_SOURCE.read_bytes()).hexdigest() != ANCHOR_SHA256:
            raise ValueError("Pinned native Moves-label source changed")
        picture = Image.open(ANCHOR_SOURCE).convert("RGB")
        if picture.size != (900, 1600):
            raise ValueError("Native Moves-label source geometry changed")
        self.anchor = np.asarray(picture.crop(ANCHOR_BOX), dtype=np.float32) / 255
        self.anchors = [(str(ANCHOR_SOURCE), self.anchor)]
        for filename, expected in ALTERNATE_ANCHOR_SOURCES + PURPLE_ALTERNATE_ANCHOR_SOURCES:
            source = NATIVE / filename
            if hashlib.sha256(source.read_bytes()).hexdigest() != expected:
                raise ValueError("Pinned alternate native Moves-label source changed")
            picture = Image.open(source).convert("RGB")
            if picture.size != (900, 1600):
                raise ValueError("Alternate native Moves-label geometry changed")
            self.anchors.append((filename, np.asarray(picture.crop(ANCHOR_BOX), dtype=np.float32) / 255))
        self.literal_counters = []
        for value, filename, expected in PINNED_LITERAL_COUNTERS:
            source = NATIVE / filename if "/" in filename else ANCHOR_SOURCE.parent / filename
            if hashlib.sha256(source.read_bytes()).hexdigest() != expected:
                raise ValueError("Pinned literal native counter source changed")
            picture = Image.open(source).convert("RGB")
            if picture.size != (900, 1600):
                raise ValueError("Pinned literal native counter geometry changed")
            label = np.asarray(picture.crop(ANCHOR_BOX), dtype=np.float32) / 255
            if min(float(np.abs(label - anchor).mean()) for _, anchor in self.anchors) > .045:
                raise ValueError("Pinned literal counter lacks the reviewed bright label")
            self.literal_counters.append((value, counter_mask(picture), filename))

    def read(self, path):
        path = Path(path).resolve()
        picture = Image.open(path).convert("RGB")
        result = dict(
            file=str(path), sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
            qualification="Advisory screenshot estimate; not native state, pixel freshness or level completion",
            native_validation_values=list(VALIDATED_NATIVE_VALUES),
            status="unreadable", moves=None,
        )
        if picture.size != (900, 1600):
            return {**result, "reason": "Unsupported native geometry"}
        anchor = np.asarray(picture.crop(ANCHOR_BOX), dtype=np.float32) / 255
        anchor_source, distance = min(
            ((source, float(np.abs(anchor - template).mean())) for source, template in self.anchors),
            key=lambda item: item[1])
        result["moves_label_distance"] = round(distance, 5)
        result["moves_label_source"] = anchor_source
        gold = anchor_source in {source for source, _ in ALTERNATE_ANCHOR_SOURCES}
        result["moves_label_comparison"] = "rgb_plate"
        if distance > .045:
            foreground = self.moves_label.inspect(picture)
            result["moves_label_foreground"] = foreground
            if not foreground["accepted"]:
                return {**result, "reason": "Bright native Moves label does not match pinned layout"}
            gold = foreground["family"] == "gold"
            result["moves_label_source"] = foreground["file"]
            result["moves_label_comparison"] = "bright_foreground"

        numeric = self.gold_numeric if gold else self.numeric
        result["numeric_descriptor"] = "native_gold_enclosed_faces" if gold else "legacy_dark_strokes"
        gold_components = None
        if gold:
            mask, gold_components = counter_faces(picture)
            result["native_gold_glyph_count"] = len(gold_components)
            if len(gold_components) not in (1, 2):
                return {**result, "reason": "Native Gold counter requires one or two enclosed glyph faces"}
        else:
            mask = counter_mask(picture)

        def numeric_abstention(reason):
            if not gold:
                native = self.purple_native.read(picture)
                if native["status"] == "read":
                    legacy = {key:result[key] for key in
                              ("candidate", "score", "margin", "digit_distances", "split") if key in result}
                    return {**result, **native, "legacy_numeric_abstention": {**legacy, "reason": reason}}
                result["native_purple_abstention"] = native
            return {**result, "reason": reason}

        ys, xs = np.where(mask)
        if not len(xs):
            return numeric_abstention("No counter strokes")
        width = int(xs.max() - xs.min() + 1)
        candidates = {}

        # Consider a whole glyph as well as split glyphs. Narrow two-digit
        # cases can then compete with a one-digit interpretation and abstain.
        if width <= 70 and (not gold or len(gold_components) == 1):
            feature = glyph(mask)
            if feature is not None:
                for score, digit in numeric.ranked(feature):
                    candidates[int(digit)] = dict(score=score, digit_distances=[score], split=None)
        for split in (range(48, 78) if not gold or len(gold_components) == 2 else ()):
            left, right = glyph(mask[:, :split]), glyph(mask[:, split:])
            if left is None or right is None:
                continue
            for a, b in itertools.product(numeric.ranked(left)[:2], numeric.ranked(right)[:2]):
                if a[1] == "0":
                    continue
                value = int(a[1] + b[1])
                score = (a[0] + b[0]) / 2
                if value not in candidates or score < candidates[value]["score"]:
                    candidates[value] = dict(score=score, digit_distances=[a[0], b[0]], split=split)
        # These clear numeric contexts were manually reviewed after the
        # generic descriptors abstained. Accept only an identical whole binary
        # counter mask; no native 3/5 glyph is added to the general digit bank.
        literal_matches = [(value, filename) for value, template, filename in self.literal_counters
                           if not gold and np.array_equal(mask, template)]
        if len(literal_matches) == 1:
            value, filename = literal_matches[0]
            candidates[value] = dict(score=0.0, digit_distances=[0.0, 0.0], split="exact_literal_mask")
            result["literal_counter_source"] = filename
        if len(candidates) < 2:
            return numeric_abstention("Counter cannot be segmented confidently")
        ranked = sorted(candidates.items(), key=lambda item: item[1]["score"])
        value, best = ranked[0]
        margin = ranked[1][1]["score"] - best["score"]
        result.update(candidate=value, score=round(best["score"], 5), margin=round(margin, 5),
                      digit_distances=[round(v, 5) for v in best["digit_distances"]], split=best["split"])
        # Same strict limits as the legacy reader; never relax them for a miss.
        if max(best["digit_distances"]) > .075 or margin < .025:
            return numeric_abstention("Digit distance or alternative-value margin is ambiguous")
        return {**result, "status": "read", "moves": value,
                "reason": "Pinned native label and unchanged numeric thresholds passed"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("image", type=Path, nargs="+")
    args = parser.parse_args()
    reader = NativeMoveReader()
    print(json.dumps({"readings": [reader.read(path) for path in args.image]}))


if __name__ == "__main__":
    main()
