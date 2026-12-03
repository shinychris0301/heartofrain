"""Strict offline comparison of retained native Home/pre-level screenshots.

The caller must visually review the reference Home and declare its level.
No filename or general OCR establishes that level. This module reads files
only; it cannot authorize input, establish current pixels or prove navigation.
"""
from __future__ import annotations

import hashlib
import io
from pathlib import Path

import numpy as np
from PIL import Image


ROOT = Path(__file__).resolve().parents[3]
SCREENS = ROOT / ("Verification/Evidence/MatchVillains237/ADBBlueStacks/"
                  "Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens")
PINNED_HOME = SCREENS / "20261109T104023_949946500_BS_L006_Q09_1_after_retry_4.png"
PINNED_HOME_SHA = "ac31eab1fd45ec89fc8cae075d8d36e7cdfc4b12cd44db7751c4fd9d3b9085ed"
PINNED_PRELEVEL = SCREENS / "20261109T104256_928599200_BS_L007_PreLevel_after.png"
PINNED_PRELEVEL_SHA = "9e619ec2c74e6b4d6a40c5894038fb790372dcf766b2605c3892337ca7341561"
PINNED_PRELEVEL_ANCHOR_VARIANTS = (
    ("Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/"
     "20261109T142600_787270300_BS_L017_RootAdvance_prelevel_6.png",
     "1f9bc0e01b2e85e20854bcf3628f3c14ffa1a7eb54ca9aaa5c5de8d2404cfa7d"),
)
PINNED_PRELEVEL_DIGIT_SOURCES = (
    (2, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T081758_376693000_BS_L002_Start_after.png', '0d7e7082318f1a333fc0b2ae9825f3fdf5845c051f3a1f202b82bdf951fa8997'),
    (3, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T085212_561401600_BS_L003_Start_after.png', '0fae1886e1b8d5a16a22a9fdae7023dfc58d34853c550b470b090dbcff83782b'),
    (4, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T091652_892870600_BS_L004_Start_after.png', '6b61580872cd35251e9b6cad81e4a81820186da771f37ff8f66a8a138f2bb3e7'),
    (5, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T094837_623549000_BS_L005_PreLevel_after.png', '8444788c866df345db371c079e4c6e077c1f5dea4cba2545512c4b541dd82359'),
    (6, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T100243_608846300_BS_L006_PreLevel_after.png', '972272ed4f0ba9c85535e76ff82f6f966f17e2c4d8b9deeccac59508cf40ceb8'),
    (7, 'Boot_dd089020-8abf-40bf-b4d5-b71fde84af1d/Screens/20261109T104256_928599200_BS_L007_PreLevel_after.png', '9e619ec2c74e6b4d6a40c5894038fb790372dcf766b2605c3892337ca7341561'),
    (8, 'Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T115823_129869400_BS_L008_Play_ThreeFreeStarters_before.png', 'cb599c5730353d15ee5216b18937f91cb8b7b305f486186c0339f97f13c4d31b'),
    (9, 'Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T122943_944172100_BS_L009_Advance_OpenOnly_home_after.png', '703baa1a575c9229e20bd33a8c4d378f816f7c37eee3a2d8221af6588c2e2027'),
    (10, 'Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T124440_597601800_BS_L010_Open_Manual_after.png', '35ea89349a88c1bf67923c9ac1080bb0d9c7a0a9ce007219eea09b78bfc20c81'),
)
PINNED_HEIST_HOME = ROOT / ("Verification/Evidence/MatchVillains237/ADBBlueStacks/"
    "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T124346_652733100_BS_L009_Win_Home10.png")
PINNED_HEIST_HOME_SHA = "d187f65a39c9863af1fff3918216dd4b90ed0aa4c720bd156888d501195aff87"
PINNED_EVENT_HOME = ROOT / ("Verification/Evidence/MatchVillains237/ADBBlueStacks/"
    "Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc/Screens/20261109T125904_546175000_BS_L010_CloseBigCatchOffer_after.png")
PINNED_EVENT_HOME_SHA = "eedef5fc590eb298af2618d272972c08750c04c80b022352d6c6aa38301b95fa"
HOME_LABEL_BOX = (300, 1235, 600, 1335)
PRELEVEL_TITLE_BOX = (250, 350, 650, 450)
HOME_ANCHORS = {"selected_Home_label": (405, 1530, 495, 1570),
                "settings_lower_body_without_alert_badge": (746, 232, 780, 263),
                "reviewed_start_button_body": (315, 1240, 340, 1310)}
PRELEVEL_ANCHORS = {"green_Play_label_and_button": (360, 1010, 545, 1105),
                    "Rewards": (365, 475, 535, 518),
                    "Select_Boosters": (290, 680, 612, 724),
                    "close_modal": (690, 280, 762, 347)}
ANCHOR_MAX_DISTANCE = .005
GLYPH_MAX_DISTANCE = .075
GLYPH_MIN_MARGIN = .025


def _load(path):
    try:
        path = Path(path).resolve()
        raw = path.read_bytes()
        with Image.open(io.BytesIO(raw)) as opened:
            if opened.format != "PNG" or opened.size != (900, 1600):
                raise ValueError("Menu screenshot must be a native 900x1600 PNG")
            picture = opened.convert("RGB")
    except (OSError, SyntaxError, TypeError) as error:
        raise ValueError("Menu screenshot cannot be read") from error
    return picture, {"file": str(path), "sha256": hashlib.sha256(raw).hexdigest()}


def _white_face(picture, box):
    rgb = np.asarray(picture.crop(box))
    lo, hi = rgb.min(axis=2), rgb.max(axis=2)
    # Select the bright face, excluding darker antialiasing/outline fringes.
    return (lo >= 180) & (hi >= 215) & (hi-lo <= 80)


def _label(picture, box):
    mask = _white_face(picture, box)
    seen = np.zeros_like(mask)
    kept = np.zeros_like(mask)
    glyphs = []
    for yy, xx in zip(*np.where(mask)):
        if seen[yy, xx]:
            continue
        stack, points = [(int(yy), int(xx))], []
        seen[yy, xx] = True
        while stack:
            y, x = stack.pop()
            points.append((y, x))
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1),
                           (1, -1), (-1, 1), (-1, -1)):
                ny, nx = y+dy, x+dx
                if (0 <= ny < mask.shape[0] and 0 <= nx < mask.shape[1]
                        and mask[ny, nx] and not seen[ny, nx]):
                    seen[ny, nx] = True
                    stack.append((ny, nx))
        ys, xs = zip(*points)
        left, top, right, bottom = min(xs), min(ys), max(xs)+1, max(ys)+1
        width, height = right-left, bottom-top
        if not (20 <= height <= 90 and width >= 5 and len(points) >= 200):
            continue
        clean = np.zeros((height, width), dtype=np.uint8)
        for y, x in points:
            clean[y-top, x-left] = 255
            kept[y, x] = True
        feature = np.asarray(Image.fromarray(clean).resize((24, 40), Image.Resampling.BILINEAR),
                             dtype=np.float32)/255
        glyphs.append({"bbox": [left, top, right, bottom], "area": len(points), "feature": feature})
    glyphs.sort(key=lambda glyph: glyph["bbox"][0])
    return kept, glyphs


def _book(glyphs, text):
    if len(glyphs) != len(text):
        raise ValueError("Literal menu text has an unexpected glyph count")
    result = {}
    for glyph, character in zip(glyphs, text):
        result.setdefault(character, []).append(glyph["feature"])
    return result


def _compare(glyphs, text, references):
    if len(glyphs) != len(text):
        raise ValueError("Menu text has an unexpected glyph count")
    result = []
    for glyph, character in zip(glyphs, text):
        feature = glyph["feature"]
        distance = min(float(np.abs(feature-value).mean()) for value in references[character])
        alternatives = [float(np.abs(feature-value).mean())
                        for other, values in references.items() if other != character for value in values]
        if not alternatives:
            raise ValueError("Menu glyph comparison lacks competing character classes")
        margin = min(alternatives)-distance
        if distance > GLYPH_MAX_DISTANCE or margin < GLYPH_MIN_MARGIN:
            raise ValueError("Menu glyph distance/margin does not match the reviewed literal text")
        result.append({"character": character, "distance": round(distance, 6),
                       "margin": round(margin, 6), "bbox": glyph["bbox"]})
    return result


def _anchors(picture, reference, boxes):
    result = {}
    for name, box in boxes.items():
        actual = np.asarray(picture.crop(box), dtype=np.float32)/255
        expected = np.asarray(reference.crop(box), dtype=np.float32)/255
        distance = float(np.abs(actual-expected).mean())
        if distance > ANCHOR_MAX_DISTANCE:
            raise ValueError("Bright menu anchor differs: " + name)
        result[name] = round(distance, 6)
    return result


class MenuInspector:
    """Compare against a caller-reviewed Home; declared level is trusted input."""

    def __init__(self, reviewed_home_path, expected_level):
        if type(expected_level) is not int or not 1 <= expected_level <= 100:
            raise ValueError("Declare a reviewed campaign level from1 through100")
        self.expected_level = expected_level
        self._pinned_home, hp = _load(PINNED_HOME)
        self._pinned_prelevel, pp = _load(PINNED_PRELEVEL)
        self._pinned_heist_home, hh = _load(PINNED_HEIST_HOME)
        self._pinned_event_home, eh = _load(PINNED_EVENT_HOME)
        if hp["sha256"] != PINNED_HOME_SHA or pp["sha256"] != PINNED_PRELEVEL_SHA:
            raise ValueError("Pinned native menu anchor source changed")
        if hh["sha256"] != PINNED_HEIST_HOME_SHA:
            raise ValueError("Pinned native Heist Home source changed")
        if eh["sha256"] != PINNED_EVENT_HOME_SHA:
            raise ValueError("Pinned native post-offer Home source changed")
        self._prelevel_anchor_references = [(self._pinned_prelevel, pp)]
        native = ROOT / "Verification/Evidence/MatchVillains237/ADBBlueStacks"
        for filename, expected in PINNED_PRELEVEL_ANCHOR_VARIANTS:
            variant, proof = _load(native/filename)
            if proof["sha256"] != expected:
                raise ValueError("Pinned native pre-level anchor variant changed")
            self._prelevel_anchor_references.append((variant, proof))
        _, home_prefix = _label(self._pinned_home, HOME_LABEL_BOX)
        _, pre_prefix = _label(self._pinned_prelevel, PRELEVEL_TITLE_BOX)
        if len(home_prefix) != 6 or len(pre_prefix) != 6:
            raise ValueError("Pinned native menu glyph layout changed")
        self._pre_prefix_book = _book(pre_prefix[:5], "Level")
        self._home_prefix_book = _book(home_prefix[:5], "Level")
        self._prelevel_digit_book = {}
        self._prelevel_digit_sources = []
        for reviewed_level, filename, expected in PINNED_PRELEVEL_DIGIT_SOURCES:
            digit_picture, digit_proof = _load(native/filename)
            if digit_proof["sha256"] != expected:
                raise ValueError("Pinned pre-level digit source changed")
            _, digit_glyphs = _label(digit_picture, PRELEVEL_TITLE_BOX)
            if len(digit_glyphs) != 5+len(str(reviewed_level)):
                raise ValueError("Reviewed pre-level digit-source glyph count differs")
            _compare(digit_glyphs[:5], "Level", self._pre_prefix_book)
            for character, features in _book(digit_glyphs[5:], str(reviewed_level)).items():
                self._prelevel_digit_book.setdefault(character, []).extend(features)
            self._prelevel_digit_sources.append({**digit_proof, "reviewed_literal_level": reviewed_level})
        if set(self._prelevel_digit_book) != set("0123456789"):
            raise ValueError("Reviewed pre-level font bank must contain all ten digits")
        for source in (self._pinned_heist_home,self._pinned_event_home):
            _,variants = _label(source,HOME_LABEL_BOX)
            for character,features in _book(variants[:5],"Level").items():
                self._home_prefix_book.setdefault(character,[]).extend(features)
        picture, proof = _load(reviewed_home_path)
        self.reviewed_home_path = Path(proof["file"])
        self._reviewed_home_picture = picture
        try:
            self._home_family,self._home_reference = self._home_anchors(picture)
        except ValueError:
            self._home_family,self._home_reference = "caller_reviewed_Home",{}

        self._reference_mask, glyphs = _label(picture, HOME_LABEL_BOX)
        self._text = "Level" + str(expected_level)
        if len(glyphs) != len(self._text):
            raise ValueError("Reviewed Home label length differs from the declared level")
        self._reference_prefix = _compare(glyphs[:5],"Level",self._home_prefix_book)
        self._literal_book = _book(glyphs, self._text)
        self.reference = {**proof, "declared_level": expected_level,
                          "home_family":self._home_family,
                          "level_identity_basis": "Caller's visual review and declaration; no filename inference"}
        self._reference_mask_sha256 = hashlib.sha256(self._reference_mask.tobytes()).hexdigest()

    def _home_anchors(self,picture):
        for family,reference in (("regular",self._pinned_home),("BigHeist",self._pinned_heist_home),
                                 ("regular",self._pinned_event_home)):
            try:
                distances=_anchors(picture,reference,HOME_ANCHORS)
            except ValueError:
                continue
            return family,distances
        raise ValueError("Bright Home anchors match neither reviewed regular nor Heist family")

    def _evidence(self, proof, page):
        return {**proof, "page": page, "expected_level": self.expected_level,
                "reviewed_home": self.reference,
                "qualification": "Retained-image comparison only; not current UI state or accepted navigation"}

    def home(self, path):
        picture, proof = _load(path)
        anchors = _anchors(picture,self._reviewed_home_picture,HOME_ANCHORS)
        mask, glyphs = _label(picture, HOME_LABEL_BOX)
        if len(glyphs) != len(self._text) or not np.array_equal(mask, self._reference_mask):
            raise ValueError("Home literal level label mask differs from the reviewed reference")
        return {**self._evidence(proof, "home"), "anchor_distances": anchors,
                "literal_label_mask_sha256": self._reference_mask_sha256,
                "glyph_count": len(glyphs), "button_point": [450, 1290]}

    def prelevel(self, path):
        picture, proof = _load(path)
        last_error = None
        for reference, anchor_source in self._prelevel_anchor_references:
            try:
                anchors = _anchors(picture, reference, PRELEVEL_ANCHORS)
                break
            except ValueError as error:
                last_error = error
        else:
            raise ValueError("Bright pre-level anchors differ from reviewed poses") from last_error
        _, glyphs = _label(picture, PRELEVEL_TITLE_BOX)
        if len(glyphs) != len(self._text):
            raise ValueError("Pre-level title length differs from the reviewed Home")
        prefix = _compare(glyphs[:5], "Level", self._pre_prefix_book)
        suffix_basis = "reviewed_Home_cross_size"
        cross_size_abstention = None
        try:
            suffix = _compare(glyphs[5:], str(self.expected_level), self._literal_book)
        except ValueError as error:
            cross_size_abstention = str(error)
            suffix = _compare(glyphs[5:], str(self.expected_level), self._prelevel_digit_book)
            suffix_basis = "pinned_prelevel_font"
        return {**self._evidence(proof, "prelevel"), "anchor_distances": anchors,
                "page_anchor_source": anchor_source,
                "prefix_source": {"file": str(PINNED_PRELEVEL), "sha256": PINNED_PRELEVEL_SHA},
                "prefix_glyph_comparisons": prefix, "suffix_glyph_comparisons": suffix,
                "suffix_comparison": suffix_basis,
                "suffix_cross_size_abstention": cross_size_abstention,
                "suffix_digit_sources": self._prelevel_digit_sources if cross_size_abstention else [],
                "glyph_count": len(glyphs), "button_point": [450, 1060]}
