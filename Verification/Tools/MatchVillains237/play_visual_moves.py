"""Bounded, recorded screenshot-guided board actions in the confirmed window.

Ordinary swaps by default; known screenshot-template powers require opt-in.
AI-assisted play; not a human difficulty sample. No game internals, menus,
boosters, purchases, modal clicks or level transitions are supported.
"""
from __future__ import annotations

import argparse
import datetime as dt
import hashlib
import json
import os
from pathlib import Path
import re
import time

import numpy as np
from PIL import Image

import analyze_board as analyzer
import windows_observe as observe


DECISIONS = observe.OUT / "VisualDecisions.jsonl"
POWER_SYMBOLS = {"RocketV":"PV","RocketH":"PH","Flyer":"PF","TNT":"PT","Orb":"PO","LuckySnitch":"PL"}
POWER_SOURCES = (
    ("RocketV","20261108T152031_447056500_L001_A08_SecondHorizontalFourMatch_after.png",370,616),
    ("RocketH","20261108T153944_763058100_L002_A03_TapRemainingFlyer_after.png",317,694),
    ("Flyer","20261108T151725_487608800_L001_M05_GreenSquareFormation_after.png",421,511),
    ("TNT","20261108T152356_270348200_L001_A10_BlueTMatch_after.png",317,668),
    ("Orb","20261108T152154_907148000_L001_A09_FiveYellowVertical_after.png",421,668),
    ("LuckySnitch","20261108T163250_974123200_L005_A07_Settled.png",421,459),
    ("Flyer","20261108T164736_930872100_L006_B01_1_before_stability0.png",421,642),
    ("RocketV","20261108T164736_930872100_L006_B01_1_before_stability0.png",265,694),
    ("LuckySnitch","20261108T170754_854735700_L008_B01_AfterReview.png",265,694),
    ("RocketH","20261108T163250_974123200_L005_A07_Settled.png",317,563),
)


def patch_feature(picture,x,y,cell_size=52,offset=(0,0)):
    cache=getattr(picture,"_mv237_feature_cache",None)
    if cache is not None:
        key=(x,y,cell_size,tuple(offset))
        if key in cache:
            return cache[key]
    radius=cell_size*.45
    x,y=x+offset[0],y+offset[1]
    patch=picture.crop((round(x-radius),round(y-radius),round(x+radius+1),round(y+radius+1)))
    patch=patch.resize((24,24),Image.Resampling.BILINEAR)
    rgb=np.asarray(patch.convert("RGB"),dtype=np.float32)/255
    hsv=np.asarray(patch.convert("HSV"),dtype=np.float32)/255
    angle=hsv[...,0]*2*np.pi
    circular=np.stack((hsv[...,1]*np.cos(angle),hsv[...,1]*np.sin(angle),hsv[...,2]),axis=-1)
    result=rgb,circular
    if cache is not None:
        cache[key]=result
    return result


def feature_distance(a,b):
    return .70*float(np.mean(np.abs(a[0]-b[0])))+.30*float(np.mean(np.abs(a[1]-b[1])))/2


class KnownPowers:
    """Screenshot-only numeric descriptors; no cropped art is written or reused."""
    def __init__(self,allow_fallback=False):
        self.allow_fallback=allow_fallback
        self.templates=[]
        self.negatives=[]
        for kind,name,x,y in POWER_SOURCES:
            path=observe.OUT/"Screens"/name
            require(path.is_file(),f"Required retained power evidence missing: {name}")
            picture=Image.open(path).convert("RGB")
            evidence=dict(type=kind,file=str(path),sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                          center=[x,y],cell_size=52)
            if name=="20261108T164736_930872100_L006_B01_1_before_stability0.png":
                evidence["variant"]=("reviewed_normal_purple_snitch_on_covered_syrup" if kind=="Flyer"
                                     else "reviewed_vertical_rocket_on_covered_syrup")
            elif name=="20261108T170754_854735700_L008_B01_AfterReview.png":
                evidence["variant"]="root_reviewed_lucky_snitch_on_gray_floor"
            elif name=="20261108T163250_974123200_L005_A07_Settled.png" and kind=="RocketH":
                evidence["variant"]="reviewed_horizontal_rocket_on_covered_syrup"
            self.templates.append(dict(kind=kind,feature=patch_feature(picture,x,y),evidence=evidence))
        # Verified ordinary/crate negatives come from an unoccluded retained
        # Level 1 screenshot, never extracted game data or application assets.
        negative_path=observe.OUT/"Screens"/POWER_SOURCES[2][1]
        picture=Image.open(negative_path).convert("RGB")
        for label,x,y in (("B",106,303),("B",106,407),("R",159,303),("R",528,511),
                          ("G",265,303),("G",212,355),("Y",370,303),("Y",106,355),
                          ("C",106,563),("C",159,616)):
            self.negatives.append(dict(kind=label,feature=patch_feature(picture,x,y)))
        self.negative_evidence=dict(file=str(negative_path),sha256=hashlib.sha256(negative_path.read_bytes()).hexdigest())
        strapped_path=observe.OUT/"Screens"/"20261108T160135_534452400_L003_PreLevelPlay_NoBoosters_after.png"
        require(strapped_path.is_file(),"Required retained strapped-crate negative evidence missing")
        strapped=Image.open(strapped_path).convert("RGB")
        for r,c in ((5,0),(5,8),(6,1),(7,2),(8,3),(8,5)):
            self.negatives.append(dict(kind="A",feature=patch_feature(strapped,106+52.5*c,303+52.1*r)))
        self.negative_evidence["additional_sources"]=[dict(file=str(strapped_path),
            sha256=hashlib.sha256(strapped_path.read_bytes()).hexdigest(),
            appearance="A: visually strapped crate; durability unknown")]

    def classify(self,picture,x,y,cell_size=52):
        queries=[patch_feature(picture,x,y,cell_size,(ox,oy)) for ox,oy in ((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        batched = getattr(self, "fixed_distances", None)
        if batched is not None and (len(self.templates),len(self.negatives)) == (batched.positive_count,batched.negative_count):
            distances,negative = batched.read(queries)
        else:
            distances = [min(feature_distance(q,t["feature"]) for q in queries) for t in self.templates]
            negative = min(feature_distance(q,n["feature"]) for q in queries for n in self.negatives)
        best_by_kind={}
        for index,template in enumerate(self.templates):
            score=(float(distances[index]),index)
            if template["kind"] not in best_by_kind or score<best_by_kind[template["kind"]]:
                best_by_kind[template["kind"]]=score
        # Positive variants of the same known type do not compete with each
        # other; margin is still measured against other types and negatives.
        ranked=sorted(best_by_kind.values())
        distance,index=ranked[0]
        alternative=min(ranked[1][0],negative)
        margin=alternative-distance
        strict=distance<=.075 and margin>=.025
        fallback=self.allow_fallback and not strict and distance<=.115 and margin>=.06
        accepted=strict or fallback
        template=self.templates[index]
        return dict(accepted=accepted,type=template["kind"],symbol=POWER_SYMBOLS[template["kind"]],
                    confidence=(round(min(.99,.85+.14*(1-distance/.075)),3) if strict else .85 if fallback else 0.0),
                    accepted_tier="strict" if strict else "fallback_high_margin" if fallback else "rejected",
                    confidence_qualification="Heuristic tier marker, not a calibrated accuracy probability",
                    template_distance=round(distance,5),alternative_distance=round(alternative,5),
                    ordinary_negative_distance=round(negative,5),best_margin=round(margin,5),
                    evidence=template["evidence"],negative_evidence=self.negative_evidence)


class KnownEmptySyrup:
    """Flat floor appearance from one explicitly reviewed L6 screenshot only."""
    def __init__(self):
        path=observe.OUT/"Screens"/"20261108T163454_408639100_L006_PreLevelPlay_NoBoosters_after.png"
        require(path.is_file(),"Required reviewed empty-Syrup reference is missing")
        picture=Image.open(path).convert("RGB")
        centers=[(106+52.5*c,277+52.1*r) for r,c in ((8,0),(8,4),(8,8),(9,0),(9,4),(9,8))]
        self.features=[patch_feature(picture,x,y) for x,y in centers]
        self.evidence=dict(file=str(path),sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                           centers=[[round(x,2),round(y,2)] for x,y in centers],cell_size=52,
                           qualification="Reviewed empty floor appearance only; not floor propagation or goal logic")

    def classify(self,picture,x,y,radius,cell_size):
        patch=picture.crop((round(x)-radius,round(y)-radius,round(x)+radius+1,round(y)+radius+1))
        rgb=np.asarray(patch.convert("RGB"),dtype=np.float32)/255
        hsv=np.asarray(patch.convert("HSV"),dtype=np.float32)/255
        hue=hsv[...,0]*360
        floor=(hue>=305)&(hue<=322)&(hsv[...,1]>=.68)&(hsv[...,1]<=.86)&(hsv[...,2]>=.28)&(hsv[...,2]<=.46)
        fraction=float(floor.mean())
        texture=float(np.max(np.std(rgb,axis=(0,1))))
        feature=patch_feature(picture,x,y,cell_size)
        distance=min(feature_distance(feature,reference) for reference in self.features)
        accepted=fraction>=.90 and texture<=.045 and distance<=.035
        return dict(accepted=accepted,confidence=.96 if accepted else 0.0,
                    floor_fraction=round(fraction,4),texture_std=round(texture,4),
                    template_distance=round(distance,5),evidence=self.evidence)


class StopPlay(RuntimeError):
    pass


class HUDGateFailure(StopPlay):
    def __init__(self,result):
        super().__init__("Reviewed gameplay HUD pattern gate failed; no input")
        self.hud_result=result


def require(condition, reason):
    if not condition:
        raise StopPlay(reason)


class MoveCounterFailure(StopPlay):
    def __init__(self,reason,result):
        super().__init__(reason+"; no next input")
        self.move_result=result


class MoveCounterGuard:
    """Additional screenshot restriction, never proof of capture freshness or completion."""
    def __init__(self,expected,reader=None):
        if reader is None:
            from read_hud import MoveReader
            reader=MoveReader()
        self.expected=expected;self.reader=reader
    def check(self,path,after_action=False):
        result=self.reader.read(path)
        result={**result,"expected_ceiling":self.expected,"after_action":after_action,
                "restriction_only":"Advisory counter restriction; not compositor freshness, native state or completion proof"}
        if result.get("status")!="read" or type(result.get("moves")) is not int:
            raise MoveCounterFailure("Move counter reader abstained",result)
        moves=result["moves"]
        if (after_action and (self.expected<=0 or moves!=self.expected-1)) or (not after_action and (self.expected<=0 or moves!=self.expected)):
            raise MoveCounterFailure("Move counter did not meet expected/decremented ceiling",result)
        return result
    def commit(self,moves):
        require(self.expected>0 and moves==self.expected-1,"Counter guard requires exactly one decrement for one board action")
        self.expected=moves


class ReviewedHUD:
    CROPS={"Moves":(99,80,170,97),"Goals":(266,79,340,96)}
    TRUSTED_FAMILIES=(
        ("standard_purple","20261108T160135_534452400_L003_PreLevelPlay_NoBoosters_after.png",
         "ff52bba24ebbb97ff550e2d017c29d5cfc30c9f8f5cb84cffa980d4092c74d81"),
        ("big_heist_navy","20261108T174135_382560000_L010_A06_TNTChain_FinishGreenPhase_after.png",
         "46e846ad78754114788bf55f475f569a730ddeb23e6d9398cff28aad32274c14"),
        ("standard_purple_L11_pixels","20261108T183458_346897300_L011_A04_RightGreenSquare_EmeraldContacts_after.png",
         "730776bf2076d2b73af56b3d8d256dd08ba65a4c7debc943f0bac17944ec1306"),
        ("big_heist_navy_L20_pixels","20261108T204524_658929600_L020_B01_AfterReview.png",
         "3ad47e4dfe9579d301ff22cf9af5a1f29acbdb63ae25532fe1e56c5dc051bf36"),
    )

    def __init__(self,path,size):
        require(tuple(size)==(567,934),"Reviewed HUD gate is calibrated only for567x934 client images")
        require(path.is_file(),"Reviewed HUD reference PNG missing")
        with Image.open(path) as image:
            require(image.format=="PNG" and image.size==tuple(size),"HUD reference must match expected PNG client dimensions")
            self.picture=image.convert("RGB")
        checks=[]
        for family,name,expected_hash in self.TRUSTED_FAMILIES:
            baseline=observe.OUT/"Screens"/name
            require(baseline.is_file(),f"Trusted {family} HUD baseline missing")
            actual_hash=hashlib.sha256(baseline.read_bytes()).hexdigest()
            require(actual_hash==expected_hash,f"Trusted {family} HUD baseline hash changed")
            baseline_picture=Image.open(baseline).convert("RGB")
            checks.append(dict(family=family,baseline_file=str(baseline),baseline_sha256=actual_hash,
                               validation=self.compare(self.picture,baseline_picture)))
        matches=[check for check in checks if check["validation"]["passed"]]
        require(matches,"HUD reference does not match both pinned crops of a trusted gameplay family")
        chosen=min(matches,key=lambda check:sum(crop["mae"] for crop in check["validation"]["crops"].values()))
        self.evidence=dict(file=str(path.resolve()),sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                           family=chosen["family"],baseline_file=chosen["baseline_file"],
                           baseline_sha256=chosen["baseline_sha256"],
                           crops={name:list(rect) for name,rect in self.CROPS.items()},
                           limits=dict(max_mae=.05,min_brightness_ratio=.85),
                           reference_validation=chosen["validation"],reference_family_checks=checks,
                           qualification="Pattern/brightness gate only, not OCR or level-outcome verification")

    @classmethod
    def compare(cls,picture,reference):
        results={}
        for name,rect in cls.CROPS.items():
            current=np.asarray(picture.crop(rect).convert("RGB"),dtype=np.float32)/255
            expected=np.asarray(reference.crop(rect).convert("RGB"),dtype=np.float32)/255
            mae=float(np.abs(current-expected).mean())
            base_brightness=float(expected.max(axis=2).mean())
            require(base_brightness>.01,"HUD baseline brightness is invalid")
            ratio=float(current.max(axis=2).mean()/base_brightness)
            results[name]=dict(mae=round(mae,6),brightness_ratio=round(ratio,6),
                               passed=mae<=.05 and ratio>=.85)
        return dict(passed=all(result["passed"] for result in results.values()),crops=results)

    def evaluate(self,picture):
        require(picture.size==(567,934),"HUD sample dimensions changed")
        return dict(**self.compare(picture,self.picture),reference=self.evidence)


class ReviewedEscapeHUD(ReviewedHUD):
    # Reviewed native minigame only: static arrow icon excludes move digits,
    # and the board footer stays outside the moving cannons and tile bodies.
    # This is deliberately separate from campaign Moves/Goals calibration.
    CROPS={"EscapeMoveArrows":(283,600,310,625),"EscapeBoardFooter":(83,855,545,862)}
    TRUSTED_FAMILIES=(("villain_escape_4x9",
        "20261108T195526_498792500_L014_VillainEscape_DismissCannonRule_after.png",
        "056e49163808ce0c41798afd589ab22725e42410d1f61608bb3466008f228a95"),)


def visible_syrup_corners(hsv,x,y,geometry):
    """Conservative visible magenta corners, not hidden/physical floor state."""
    offset=min(geometry["dx"],geometry["dy"])*.422
    count=0
    for ox,oy in ((-offset,-offset),(offset,-offset),(-offset,offset),(offset,offset)):
        px,py=round(x+ox),round(y+oy)
        patch=hsv[max(0,py-1):py+2,max(0,px-1):px+2]
        if patch.shape[:2]!=(3,3):
            continue
        hue,saturation,value=np.median(patch,axis=(0,1))
        if 211<=hue<=239 and saturation>=120 and 55<=value<=225:
            count+=1
    return count


def prioritize_visible_syrup(hsv,geometry,moves):
    """Reorder existing moves only; covered involvement is potential, not a rule oracle."""
    cache={}
    for move in moves:
        cells={tuple(cell) for cell in move.get("matched_cells",[])}
        cells.update(tuple(move[key]) for key in ("from_cell","to_cell") if key in move)
        covered=[]
        for r,c in sorted(cells):
            if (r,c) not in cache:
                cache[(r,c)]=visible_syrup_corners(hsv,geometry["x0"]+c*geometry["dx"],
                                                  geometry["y0"]+r*geometry["dy"],geometry)
            if cache[(r,c)]>=2:
                covered.append(dict(cell=[r,c],visible_magenta_corners=cache[(r,c)]))
        bonus=1500 if covered else 0
        move["heuristic_score"]+=bonus
        move["visible_syrup_priority"]=dict(bonus=bonus,cells=covered,
            qualification="Potential covered source/endpoint/match involvement only; no hidden floor, propagation, target, damage or terminal prediction")
    moves.sort(key=lambda move:(-move["heuristic_score"],-move["confidence"],move["from_cell"]))
    return moves


def prioritize_objective_contacts(board,geometry,moves):
    """Rank existing actions by visible potential contacts, without simulating damage."""
    rows,cols=len(board),len(board[0])
    targets={(r,c) for r,row in enumerate(board) for c,value in enumerate(row)
             if value in ("U","X","C","A")}
    def adjacent(cells):
        return {(r+dr,c+dc) for r,c in cells for dr,dc in ((-1,0),(1,0),(0,-1),(0,1))
                if (r+dr,c+dc) in targets}
    for move in moves:
        previous=move["heuristic_score"]
        origins={tuple(move[key]) for key in ("from_cell","to_cell") if key in move}
        contacts=set();footprint=set();method="unmodeled_existing_action"
        action=move.get("action")
        if action=="ordinary_swap":
            contacts=adjacent({tuple(cell) for cell in move.get("matched_cells",[])})
            # Replace the previous C/A and U bonuses rather than counting them twice.
            setup=previous-8*len(move.get("adjacent_crate_cells",[]))-8*len(move.get("reviewed_obstacle_potential_contacts",[]))
            score=setup+24*len(contacts)
            method="ordinary_match_cardinal_contacts_plus_existing_shape_setup"
        elif action in ("known_power_tap","known_power_gem_swap"):
            kind=move["power_types"][0]
            if kind in ("RocketH","RocketV","TNT","Flyer","LuckySnitch"):
                for r,c in origins:
                    if kind=="RocketH":
                        footprint.update((r,x) for x in range(cols))
                    elif kind=="RocketV":
                        footprint.update((y,c) for y in range(rows))
                    elif kind=="TNT":
                        footprint.update((y,x) for y in range(max(0,r-2),min(rows,r+3))
                                         for x in range(max(0,c-2),min(cols,c+3)))
                    else:
                        footprint.update((r+dr,c+dc) for dr,dc in ((0,0),(-1,0),(1,0),(0,-1),(0,1))
                                         if 0<=r+dr<rows and 0<=c+dc<cols)
                contacts=footprint&targets
                # A distant Rocket/TNT must not outrank a useful H5 or square setup.
                base=20 if kind in ("Flyer","LuckySnitch") else 6
                score=base+32*len(contacts)
                method=("snitch_local_cross_remote_result_unmodeled" if kind in ("Flyer","LuckySnitch")
                        else "rocket_drawn_lane" if kind.startswith("Rocket") else "tnt_radius2_potential_area")
            elif kind=="Orb" and move.get("from_gem_color") in analyzer.GEMS:
                color=move["from_gem_color"]
                color_cells={(r,c) for r,row in enumerate(board) for c,value in enumerate(row) if value==color}
                contacts=adjacent(color_cells)
                score=24+min(20,len(color_cells))+24*len(contacts)
                method="orb_selected_ordinary_color_adjacency_heuristic_only"
            else:
                score=24
                method="orb_without_selected_color_unmodeled_heuristic_only"
        else:
            # Keep the existing reviewed power-pair preference; pair effects are not modeled here.
            score=previous
            method="existing_combo_priority_preserved_effect_unmodeled"
        move["heuristic_score"]=score
        move["objective_contact_priority"]=dict(previous_score=previous,score=score,method=method,
            potential_contacts=[dict(cell=[r,c],appearance=board[r][c]) for r,c in sorted(contacts)],
            considered_origins=[list(cell) for cell in sorted(origins)],
            qualification="Planning only: union of both swap endpoints when present; activation origin unisolated. U/X/C/A remain blocked objective appearances, not health/removal predictions. No remote Snitch targets, cascades or RNG predicted.")
    moves.sort(key=lambda move:(-move["heuristic_score"],-move["confidence"],move["from_cell"]))
    return moves


def record(target, phase, **data):
    DECISIONS.parent.mkdir(parents=True, exist_ok=True)
    entry = dict(utc=observe.utc(), phase=phase, hwnd=target.hwnd, expected_pid=target.pid,
                 expected_title=target.title, assistance="AI-assisted screenshot-guided play; not human difficulty sample",
                 **data)
    raw = (json.dumps(entry, ensure_ascii=False)+"\n").encode("utf-8")
    fd = os.open(str(DECISIONS), os.O_WRONLY | os.O_CREAT | os.O_APPEND, 0o666)
    try:
        os.write(fd, raw)
    finally:
        os.close(fd)


def recording_receipt(target, expected_size, session=None):
    path = observe.state_path(target)
    require(path.is_file(), "No active recording receipt for exact HWND/PID")
    state = json.loads(path.read_text(encoding="utf-8-sig"))
    require(state.get("status") == "recording", "Recording is not actively recording")
    require((state.get("hwnd"),state.get("expected_pid"),state.get("expected_title")) ==
            (target.hwnd,target.pid,target.title), "Recording target identity mismatch")
    require(state.get("recording_backend") == "PrintWindow BGRA piped to FFmpeg rawvideo",
            "Recorder is not the current PrintWindow frame source")
    require(state.get("client_size") == list(expected_size), "Recorded client size changed")
    require(state.get("frames_reported") is True, "Recorder has not reported encoded frames")
    sid = state.get("session", "")
    require(re.fullmatch(r"\d{8}T\d{6}_\d{9}",sid), "Invalid recording session identifier")
    require(session is None or sid == session, "Recording session changed during move batch")
    require(not (observe.OUT / ("StopVideo_"+sid)).exists(), "Recording stop is pending")
    progress = observe.OUT / (sid+"_progress.txt")
    require(progress.is_file() and time.time()-progress.stat().st_mtime <= 8,
            "Recording progress is absent/stale; input blocked")
    frames = re.findall(r"(?m)^frame=(\d+)$",progress.read_text(encoding="utf-8",errors="replace"))
    require(frames and int(frames[-1]) > 0, "No recorded frame progress")
    require(state.get("file") == sid+".mkv" and (observe.OUT / state["file"]).is_file(),
            "Recording output is not the expected session file")
    return sid


class GuardedTarget(observe.Target):
    """Preserve Target's foreground/occlusion checks and add batch invariants."""
    input_method="sendinput"
    def __init__(self,api,hwnd,pid,title,size,session=None):
        super().__init__(api,hwnd,pid,title)
        self.expected_size = tuple(size)
        self.session = session
        self.origin = None

    def verify(self,foreground=True):
        size = super().verify(foreground=True)
        require(size == self.expected_size,"Confirmed window client dimensions changed")
        origin = self.api.client_to_screen(self.hwnd,0,0)
        if self.origin is None:
            self.origin = origin
        require(origin == self.origin,"Confirmed window position changed")
        self.session = recording_receipt(self,self.expected_size,self.session)
        return size


def is_empty_patch(picture, x,y,radius):
    """Explicitly allowed holes must still look flat/desaturated, not like powers."""
    patch = picture.crop((round(x)-radius,round(y)-radius,round(x)+radius+1,round(y)+radius+1))
    rgb = np.asarray(patch.convert("RGB"),dtype=np.float32)/255
    hsv = np.asarray(patch.convert("HSV"),dtype=np.float32)/255
    return (float(np.mean(hsv[...,1]>.43)) < .10 and
            float(np.max(np.std(rgb,axis=(0,1)))) < .055 and
            float(np.median(hsv[...,1])) < .30)


def board_actions(board,confidence,geometry,power_cells):
    rows,cols=len(board),len(board[0])
    avoided={tuple(cell) for cell in geometry.get("avoided_cells",[])}
    excluded={tuple(cell) for cell in geometry.get("excluded_cells",[])}
    power_cells={cell:power for cell,power in power_cells.items()
                 if cell not in avoided|excluded and 0<=cell[0]<rows and 0<=cell[1]<cols
                 and board[cell[0]][cell[1]]==POWER_SYMBOLS.get(power["type"])}
    policy=geometry.get("power_activation_policy","held_tap")
    require(policy in ("held_tap","gem_to_power"),"Unreviewed power activation policy")
    moves=analyzer.candidates(board,confidence,geometry)
    for move in moves:
        move["action"]="ordinary_swap"
    if not power_cells:
        return moves
    color_counts={color:sum(value==color and (r,c) not in avoided|excluded
                           for r,row in enumerate(board) for c,value in enumerate(row)) for color in analyzer.GEMS}
    def pixel(r,c):
        return [round(geometry["x0"]+c*geometry["dx"]),round(geometry["y0"]+r*geometry["dy"])]
    for (r,c),power in power_cells.items():
        near=sum(board[y][x] in analyzer.CRATE_APPEARANCES for y in range(max(0,r-2),min(rows,r+3))
                 for x in range(max(0,c-2),min(cols,c+3)))
        if policy=="held_tap":
            moves.append(dict(action="known_power_tap",from_cell=[r,c],from_pixel=pixel(r,c),
                              power_types=[power["type"]],confidence=power["confidence"],
                              confidence_label="high",heuristic_score=300+near,
                              rationale="Known screenshot power; local visible crate proximity, not simulated effects"))
        else:
            neighbors=[(nr,nc) for nr,nc in ((r-1,c),(r,c-1),(r,c+1),(r+1,c))
                       if 0<=nr<rows and 0<=nc<cols and (nr,nc) not in avoided|excluded
                       and board[nr][nc] in analyzer.GEMS and confidence[nr][nc]>=geometry.get("min_confidence",.85)]
            if neighbors:
                # Orb color choice uses only visible ordinary counts among
                # valid adjacent gems, without target/cascade/RNG simulation.
                ordered=sorted(neighbors,key=lambda cell:(-color_counts[board[cell[0]][cell[1]]]
                                                     if power["type"]=="Orb" else 0,
                                                     -confidence[cell[0]][cell[1]],cell))
                choices=ordered[:1]
                if power["type"]=="Orb":
                    wanted=set(geometry.get("additional_orb_colors",())) & set(analyzer.GEMS)
                    if geometry.get("include_volt_orb_swaps"):
                        wanted.add("V")
                    wanted.discard(board[ordered[0][0]][ordered[0][1]])
                    for point in ordered[1:]:
                        color=board[point[0]][point[1]]
                        if color in wanted:
                            choices.append(point)
                            wanted.remove(color)
                for nr,nc in choices:
                    moves.append(dict(action="known_power_gem_swap",activation_policy=policy,
                                      from_cell=[nr,nc],to_cell=[r,c],from_pixel=pixel(nr,nc),to_pixel=pixel(r,c),
                                      from_gem_color=board[nr][nc],power_types=[power["type"]],
                                      confidence=min(confidence[nr][nc],power["confidence"]),confidence_label="high",
                                      heuristic_score=300+near,visible_color_counts=color_counts if power["type"]=="Orb" else None,
                                      activation_source_proof=dict(gem_symbol=board[nr][nc],gem_confidence=confidence[nr][nc],
                                          power_type=power["type"],power_confidence=power["confidence"],
                                          power_tier=power.get("accepted_tier"),power_distance=power.get("template_distance"),
                                          power_margin=power.get("best_margin"),template_evidence=power.get("evidence")),
                                      rationale="Adjacent known ordinary gem into exact-known power; deterministic visible-color count only for Orb, no target/RNG optimization"))
        for nr,nc in ((r,c+1),(r+1,c)):
            if (nr,nc) not in power_cells:
                continue
            partner=power_cells[(nr,nc)]
            moves.append(dict(action="known_power_combo",from_cell=[r,c],to_cell=[nr,nc],
                              from_pixel=pixel(r,c),to_pixel=pixel(nr,nc),
                              power_types=[power["type"],partner["type"]],
                              confidence=min(power["confidence"],partner["confidence"]),
                              confidence_label="high",heuristic_score=1000+near,
                              rationale="Adjacent exact-known powers; opt-in combo priority, outcome requires recording review"))
    return sorted(moves,key=lambda m:(-m["heuristic_score"],-m["confidence"],m["from_cell"]))


def visible_cell(picture,hsv,x,y,geometry,powers,objective,empty_syrup):
    cell=analyzer.classify(hsv,x,y,geometry["radius"])
    if cell["symbol"]=="?" and empty_syrup and objective in ("syrup_spread","mixed_crate_syrup"):
        floor=empty_syrup.classify(picture,x,y,geometry["radius"],min(geometry["dx"],geometry["dy"]))
        if floor["accepted"]:
            cell=dict(symbol="E",confidence=floor["confidence"],reason="known_empty_syrup_floor",empty_syrup=floor)
    if powers and cell["symbol"]!="E":
        power=powers.classify(picture,x,y,min(geometry["dx"],geometry["dy"]))
        if power["accepted"]:
            cell=dict(symbol=power["symbol"],confidence=power["confidence"],reason="known_screenshot_power",power=power)
        elif power["template_distance"]<.12 and cell["symbol"]!="?":
            cell=dict(symbol="?",confidence=0.0,reason="ambiguous_power_vs_ordinary")
    return cell


class ReviewedUnknownCells:
    """Bind blocked appearance to explicit coordinates in one reviewed PNG."""
    def __init__(self,path,geometry,size,min_confidence,powers,objective,empty_syrup,hud=None):
        require(path.is_file(),"Reviewed unknown-cell reference PNG missing")
        with Image.open(path) as image:
            require(image.format=="PNG" and image.size==tuple(size),"Unknown reference must match expected PNG client dimensions")
            picture=image.convert("RGB")
        if hud:
            result=hud.evaluate(picture)
            if not result["passed"]:
                raise HUDGateFailure(result)
        hsv=np.asarray(picture.convert("HSV"),dtype=np.float32)
        excluded={tuple(cell) for cell in geometry.get("excluded_cells",[])}
        avoided={tuple(cell) for cell in geometry.get("avoided_cells",[])}
        self.features={}
        for r in range(geometry["rows"]):
            for c in range(geometry["cols"]):
                if (r,c) in excluded|avoided:
                    continue
                x,y=geometry["x0"]+c*geometry["dx"],geometry["y0"]+r*geometry["dy"]
                cell=visible_cell(picture,hsv,x,y,geometry,powers,objective,empty_syrup)
                require(not cell.get("dim",False),"Dim/tutorial/modal reference cannot authorize blocked unknowns")
                if (cell["symbol"]=="?" or cell["confidence"]<min_confidence) and not is_empty_patch(picture,x,y,geometry["radius"]):
                    patch=picture.crop((round(x)-geometry["radius"],round(y)-geometry["radius"],round(x)+geometry["radius"]+1,round(y)+geometry["radius"]+1))
                    require(float(np.median(np.asarray(patch.convert("HSV"))[...,2]))/255>=.24,
                            "Dark unknown reference requires root inspection")
                    self.features[(r,c)]=patch_feature(picture,x,y,min(geometry["dx"],geometry["dy"]))
        require(bool(self.features),"Reviewed reference has no unknown cells to bind")
        self.evidence=dict(file=str(path.resolve()),sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                           blocked_coordinates=[list(cell) for cell in sorted(self.features)],
                           appearance_distance_limit=.055,qualification="Unclassified reviewed objects, unswappable U; no obstacle/power classification")

    def bind(self,picture,r,c,x,y,geometry):
        require((r,c) in self.features,f"New unknown coordinate [{r},{c}] outside reviewed reference; root must inspect")
        queries=[patch_feature(picture,x,y,min(geometry["dx"],geometry["dy"]),(ox,oy))
                 for ox,oy in ((0,0),(-1,0),(1,0),(0,-1),(0,1))]
        distance=min(feature_distance(query,self.features[(r,c)]) for query in queries)
        require(distance<=.055,f"Reviewed unknown appearance changed at [{r},{c}]; root must inspect")
        return dict(symbol="U",confidence=.95,reason="reviewed_unknown_blocked_not_classified",appearance_distance=round(distance,5))


def _inspect_board(path,geometry,ignored,min_confidence,powers=None,objective="crate",empty_syrup=None,blocked=None):
    picture = Image.open(path).convert("RGB")
    hsv = np.asarray(picture.convert("HSV"),dtype=np.float32)
    board,confidence,cells = [],[],[]
    power_cells={}
    excluded={tuple(cell) for cell in geometry.get("excluded_cells",[])}
    avoided={tuple(cell) for cell in geometry.get("avoided_cells",[])}
    require(not avoided or geometry.get("avoidance_reference"),"Planning avoidance requires reviewed reference evidence")
    for r in range(geometry["rows"]):
        row,conf = [],[]
        for c in range(geometry["cols"]):
            if (r,c) in excluded:
                row.append("#");conf.append(1.0)
                cells.append(dict(row=r,col=c,symbol="#",confidence=1.0,reason="explicit_reference_mask_exclusion"))
                continue
            if (r,c) in avoided:
                row.append("X");conf.append(1.0)
                cells.append(dict(row=r,col=c,symbol="X",confidence=1.0,reason="reviewed_temporary_planning_avoidance"))
                continue
            x,y = geometry["x0"]+c*geometry["dx"],geometry["y0"]+r*geometry["dy"]
            cell=visible_cell(picture,hsv,x,y,geometry,powers,objective,empty_syrup)
            require(not cell.get("dim",False), f"Dim board/tutorial/modal at [{r},{c}]")
            if blocked and (cell["symbol"]=="?" or cell["confidence"]<min_confidence) and not is_empty_patch(picture,x,y,geometry["radius"]):
                cell=blocked.bind(picture,r,c,x,y,geometry)
            if "power" in cell:
                power_cells[(r,c)]=cell["power"]
            cell.update(row=r,col=c)
            if cell["symbol"] == "?":
                empty=is_empty_patch(picture,x,y,geometry["radius"])
                require(empty,
                        f"Unknown/occluded/power cell [{r},{c}]; root must inspect")
                cell["reason"]="explicit_verified_empty" if (r,c) in ignored else "automatic_flat_desaturated_empty"
            else:
                require(not cell.get("dim",False), f"Dim board/tutorial/modal at [{r},{c}]")
                require(cell["confidence"] >= min_confidence,
                        f"Ambiguous cell [{r},{c}], confidence {cell['confidence']}")
            row.append(cell["symbol"]);conf.append(cell["confidence"]);cells.append(cell)
        board.append(row);confidence.append(conf)
    require(objective in ("crate","syrup_spread","mixed_crate_syrup","reviewed_obstacles","reviewed_avoidance","villain_escape"),"Unreviewed objective mode")
    require(objective!="reviewed_obstacles" or blocked is not None,"Reviewed-obstacle guidance requires an explicit unknown reference")
    require(objective!="reviewed_avoidance" or avoided,"Reviewed-avoidance guidance requires explicit planning avoidance")
    if objective=="crate":
        require(any(any(cell in analyzer.CRATE_APPEARANCES for cell in row) for row in board),
                "No known visible crates remain; win/new objective requires root inspection")
    moves = [m for m in board_actions(board,confidence,geometry,power_cells)
             if m["confidence"] >= min_confidence]
    if objective=="villain_escape":
        # Only line-containing swaps have a reviewed minigame precedent.
        # Campaign square-only recipes are not assumed to apply here.
        moves=[move for move in moves if move.get("action")=="ordinary_swap" and
               any(re.fullmatch(r"[HV][3-9][0-9]*",shape) for shape in move.get("shapes",[]))]
    if objective=="reviewed_obstacles":
        for move in moves:
            if move.get("action")!="ordinary_swap":
                continue
            adjacent={(r+dy,c+dx) for r,c in move["matched_cells"] for dy,dx in ((-1,0),(1,0),(0,-1),(0,1))
                      if 0<=r+dy<geometry["rows"] and 0<=c+dx<geometry["cols"] and board[r+dy][c+dx]=="U"}
            move["reviewed_obstacle_potential_contacts"]=[list(cell) for cell in sorted(adjacent)]
            move["heuristic_score"]+=8*len(adjacent)
            move["contact_qualification"]="Potential adjacent contacts only; U remains unclassified, damage/removal not promised"
        moves.sort(key=lambda move:(-move["heuristic_score"],-move["confidence"],move["from_cell"]))
    if geometry.get("prefer_objective_contacts"):
        moves=prioritize_objective_contacts(board,geometry,moves)
    if geometry.get("prefer_visible_syrup"):
        moves=prioritize_visible_syrup(hsv,geometry,moves)
    require(moves,"No high-confidence permitted board action; no modal action attempted")
    return dict(path=str(path),sha256=hashlib.sha256(Path(path).read_bytes()).hexdigest(),
                matrix=[" ".join(r) for r in board],confidence_matrix=confidence,
                unknown_cells=[[c["row"],c["col"]] for c in cells if c["symbol"]=="?"],
                power_classifications=[dict(row=r,col=c,**p) for (r,c),p in power_cells.items()],
                empty_classifications=[dict(row=c["row"],col=c["col"],reason=c["reason"])
                                       for c in cells if c["symbol"] in ("?","E")],
                empty_syrup_classifications=[dict(row=c["row"],col=c["col"],**c["empty_syrup"])
                                             for c in cells if c["symbol"]=="E"],
                excluded_cells=[list(cell) for cell in sorted(excluded)],
                planning_avoidance=geometry.get("avoidance_reference"),
                avoided_cells=[list(cell) for cell in sorted(avoided)],
                reviewed_unknown_reference=blocked.evidence if blocked else None,
                blocked_unknown_classifications=[dict(row=cell["row"],col=cell["col"],appearance_distance=cell["appearance_distance"])
                                                 for cell in cells if cell["symbol"]=="U"],
                objective_mode=objective,
                visible_syrup_priority=geometry.get("visible_syrup_priority_reference"),
                objective_optimization=("Visible crate proximity only; damage/removal not predicted" if objective=="crate"
                                        else "Minigame shape/power guidance only; snake health, cannon stock, real-time outcome and reward require manual review" if objective=="villain_escape"
                                        else "Reviewed U-adjacency potential contacts; no classification/removal or terminal inference" if objective=="reviewed_obstacles"
                                        else "Shape/power ranking only; X cells blocked, no goal/obstacle/health prediction" if objective=="reviewed_avoidance"
                                        else "No syrup-goal optimization; shape/power and any visible crate proximity only, terminal progress root-inspected"),
                candidates=moves,picture=picture)


def inspect(path,geometry,ignored,min_confidence,powers=None,objective="crate",empty_syrup=None,blocked=None,hud=None):
    require(not (powers and getattr(powers,"allow_fallback",False)) or hud is not None,
            "Wider power tier requires a validated reviewed HUD reference")
    hud_result=None
    if hud:
        picture=Image.open(path).convert("RGB")
        hud_result=hud.evaluate(picture)
        if not hud_result["passed"]:
            raise HUDGateFailure(hud_result)
    try:
        sample=_inspect_board(path,geometry,ignored,min_confidence,powers,objective,empty_syrup,blocked)
    except StopPlay as error:
        error.hud_result=hud_result
        raise
    sample["hud_gate"]=hud_result
    return sample


def stable_pair(first,second,geometry):
    if first["matrix"] != second["matrix"]:
        return False
    radius = geometry["radius"]
    bounds = (round(geometry["x0"])-radius,round(geometry["y0"])-radius,
              round(geometry["x0"]+(geometry["cols"]-1)*geometry["dx"])+radius+1,
              round(geometry["y0"]+(geometry["rows"]-1)*geometry["dy"])+radius+1)
    a,b = (np.asarray(v["picture"].crop(bounds),dtype=np.float32)/255 for v in (first,second))
    delta = np.abs(a-b)
    if geometry.get("excluded_cells"):
        active=np.ones(delta.shape[:2],dtype=bool)
        for r,c in geometry["excluded_cells"]:
            x=round(geometry["x0"]+c*geometry["dx"])-bounds[0]
            y=round(geometry["y0"]+r*geometry["dy"])-bounds[1]
            active[max(0,y-radius):min(active.shape[0],y+radius+1),
                   max(0,x-radius):min(active.shape[1],x+radius+1)]=False
        require(bool(active.any()),"Explicit mask excludes all sampled board pixels")
        delta=delta[active]
    return float(delta.mean()) <= .025 and float(np.mean(delta.max(axis=-1)>.15)) <= .08


def get_stable(target,args,geometry,ignored,action_id,label,initial_wait=0,after_action=False):
    deadline=time.monotonic()+8
    if initial_wait:
        time.sleep(initial_wait)
    previous = None
    last_reason="Board did not stabilize"
    attempt=0
    while time.monotonic()<deadline:
        target.verify()
        path = observe.capture(target,f"{label}_stability{attempt}",action_id)
        record(target,"visual_capture",action_id=action_id,label=label,file=path,
               sha256=hashlib.sha256(Path(path).read_bytes()).hexdigest())
        try:
            counter=getattr(args,"move_counter_guard",None)
            counter_result=counter.check(path,after_action) if counter else None
            if counter_result:record(target,"move_counter_checked",action_id=action_id,result=counter_result)
            sample = inspect(path,geometry,ignored,args.min_confidence,getattr(args,"power_bank",None),
                             getattr(args,"objective","crate"),getattr(args,"empty_syrup_bank",None),
                             getattr(args,"blocked_unknown_bank",None),getattr(args,"hud_gate",None))
            if counter_result:sample["move_counter_guard"]=counter_result
        except StopPlay as error:
            last_reason=str(error)
            record(target,"unsettled_or_unknown",action_id=action_id,reason=last_reason,
                   hud_gate=getattr(error,"hud_result",None),
                   move_counter_guard=getattr(error,"move_result",None),
                   note="No input while waiting for screenshot stability")
            if isinstance(error,HUDGateFailure) or isinstance(error,MoveCounterFailure) and not after_action:
                raise
            previous=None
            time.sleep(max(0,min(.5,deadline-time.monotonic())))
            attempt+=1
            continue
        if previous and stable_pair(previous,sample,geometry):
            if counter and after_action:counter.commit(sample["move_counter_guard"]["moves"])
            return sample
        previous = sample
        time.sleep(max(0,min(.5,deadline-time.monotonic())))
        attempt+=1
    raise StopPlay("8-second settling budget exhausted: "+last_reason+"; no next input")


def dispatch(target,move,action_id,label,drag_duration_ms=250):
    require(isinstance(drag_duration_ms,int) and 100<=drag_duration_ms<=800,
            "Configured drag duration must be an integer100..800ms")
    tap=move.get("action")=="known_power_tap"
    end=move["from_pixel"] if tap else move["to_pixel"]
    duration=220 if tap else drag_duration_ms
    method=getattr(target,"input_method","sendinput")
    steps=max(2,duration//20) if method=="post-child" else 12
    values = move["from_pixel"]+end+[duration]
    require(method in ("sendinput","post-child"),"Unreviewed input transport")
    observe.ensure_input_method_allowed(method)
    observe.log(target,dict(phase="before",action_id=action_id,action="drag",values=values,
                            label=label,input_method=method,assistance="screenshot-guided board action",
                            visual_action=move.get("action"),power_types=move.get("power_types",[]),
                            activation_policy=move.get("activation_policy"),
                            configured_drag_duration_ms=drag_duration_ms,
                            configured_drag_steps=steps,
                            activation_source_proof=move.get("activation_source_proof"),
                            **(target.backend_evidence() if method=="post-child" else {}),
                            **({"input_semantics":"ordinary_gem_into_known_power"}
                               if move.get("action")=="known_power_gem_swap" else {}),
                            **({"input_semantics":"held_power_press"} if tap else {})))
    held = False
    try:
        target.verify()
        if method=="post-child":
            target.point(*move["from_pixel"]);target.point(*end)
            target.post(observe.WM_MOUSEMOVE,*move["from_pixel"])
            target.post(observe.WM_LBUTTONDOWN,*move["from_pixel"],held=True)
        else:
            # Foreground default retains ownership/occlusion checks. No activation.
            target.screen_point(*move["from_pixel"])
            target.screen_point(*end)
            target.send_drag_start(*move["from_pixel"])
        held = True
        observe.log(target,dict(phase="button_down_dispatched",action_id=action_id,input_method=method,
                                point=move["from_pixel"],
                                **({"mapped_child_point":target.last_child_point} if method=="post-child" else {})))
        for step in range(1,steps+1):
            time.sleep(duration/1000/steps)
            point = [round(a+(b-a)*step/steps) for a,b in zip(move["from_pixel"],end)]
            if method=="post-child":target.post(observe.WM_MOUSEMOVE,*point,held=True)
            else:target.send_drag_move(*point)
        if method=="post-child":target.post(observe.WM_LBUTTONUP,*end)
        else:target.send_drag_end(*end)
        held = False
        observe.log(target,dict(phase="dispatch_result",action_id=action_id,input_method=method,
                                result="Child messages queued; gameplay result requires observation" if method=="post-child" else
                                       "Mouse events accepted; gameplay result requires observation"))
    except Exception as error:
        if isinstance(error,observe.MouseDispatchError):
            held = held or error.button_may_be_down
        observe.log(target,dict(phase="error",action_id=action_id,error=str(error),input_method=method))
        raise
    finally:
        if held:
            try:
                if method=="post-child":target.release_child();accepted=True
                else:accepted=target.api.send_mouse([(0,0,observe.MOUSE_LEFTUP)])
                observe.log(target,dict(phase="button_release_cleanup",action_id=action_id,input_method=method,
                                        accepted=accepted,no_move_or_button_down=True))
            except Exception as error:
                observe.log(target,dict(phase="button_release_cleanup_failed",action_id=action_id,input_method=method,error=str(error)))


def public_sample(sample):
    return {k:v for k,v in sample.items() if k != "picture"}


def validate_endpoints(move,sample):
    board=[row.split() for row in sample["matrix"]]
    for key in ("from_cell","to_cell"):
        if key not in move:
            continue
        r,c=move[key]
        require(0<=r<len(board) and 0<=c<len(board[r]),"Input endpoint outside planned board")
        symbol=board[r][c]
        require(symbol not in ("U","E","#","?","X"),"Blocked/empty/masked/avoided cell cannot be an input endpoint")
        if move.get("action")=="ordinary_swap":
            require(symbol in analyzer.GEMS,"Ordinary swap requires known ordinary gems")
        elif move.get("action")=="known_power_gem_swap" and key=="from_cell":
            require(symbol in analyzer.GEMS and symbol==move.get("from_gem_color"),
                    "Gem-to-power activation must begin at the verified ordinary gem")
        else:
            require(symbol in POWER_SYMBOLS.values(),"Known-power action requires exact screenshot classification")
    if move.get("action")=="known_power_gem_swap":
        require("from_cell" in move and "to_cell" in move,"Gem-to-power activation requires both endpoints")
        fr,fc=move["from_cell"];tr,tc=move["to_cell"]
        require(abs(fr-tr)+abs(fc-tc)==1,"Gem-to-power activation requires cardinal adjacency")
        require(board[tr][tc]==POWER_SYMBOLS.get(move.get("power_types",[None])[0]),
                "Gem-to-power destination identity changed")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--hwnd",required=True,type=lambda v:int(v,0))
    parser.add_argument("--pid",required=True,type=int)
    parser.add_argument("--title",required=True)
    parser.add_argument("--input-method",choices=("sendinput","post-child"),default="sendinput")
    parser.add_argument("--child-hwnd",type=lambda value:int(value,0),help="Optional exact CROSVM_1 render descendant")
    parser.add_argument("--capture-backend",choices=("printwindow","wgc"),default="printwindow")
    parser.add_argument("--process-start",help="Pinned UTC game process start required by WGC")
    parser.add_argument("--expected-moves",type=int,
                        help="Optional reviewed initial counter; require exact before/pre-dispatch and strict decrement after each action")
    parser.add_argument("--width",type=int,default=567)
    parser.add_argument("--height",type=int,default=934)
    parser.add_argument("--recording-session")
    parser.add_argument("--max-moves",type=int,default=3)
    parser.add_argument("--min-confidence",type=float,default=.85)
    parser.add_argument("--settle-seconds",type=float,default=1.5)
    parser.add_argument("--drag-duration-ms",type=int,default=250,
                        help="Moving board-drag duration100..800ms; stationary held-power press remains220ms")
    parser.add_argument("--label",default="visual_ordinary")
    parser.add_argument("--ignore-empty",action="append",default=[],metavar="ROW,COL")
    parser.add_argument("--exclude-cell",action="append",default=[],metavar="ROW,COL",
                        help="Explicitly confirmed outside-mask cell; never classified or used for input")
    parser.add_argument("--mask-reference",type=Path,
                        help="Required retained PNG confirming any explicit mask exclusions")
    parser.add_argument("--avoid-cell",action="append",default=[],metavar="ROW,COL")
    parser.add_argument("--avoid-rect",action="append",default=[],metavar="R0,C0,R1,C1",
                        help="Inclusive reviewed temporary planning rectangle; never outside-board mask")
    parser.add_argument("--avoid-reference",type=Path,help="Required reviewed PNG for planning avoidance X")
    parser.add_argument("--allow-known-powers",action="store_true",
                        help="Opt in to conservative retained-screenshot power taps and adjacent power swaps")
    parser.add_argument("--power-activation",choices=("held_tap","gem_to_power"),default="held_tap",
                        help="Optional standalone activation using a known ordinary gem into the power; combos retain priority")
    parser.add_argument("--allow-wide-power-tier",action="store_true",
                        help="Opt in to wider high-margin matches; requires known powers plus validated HUD reference")
    parser.add_argument("--hud-reference",type=Path,
                        help="Explicit reviewed bright gameplay PNG, validated against pinned trusted Moves/Goals families")
    parser.add_argument("--prefer-visible-syrup",action="store_true",
                        help="Optional ranking only: prefer existing actions involving visibly magenta floor corners; requires reviewed campaign HUD")
    parser.add_argument("--prefer-objective-contacts",action="store_true",
                        help="Optional ranking only: visible U/X/C/A contacts and shape setups; requires reviewed campaign HUD")
    parser.add_argument("--unknown-cells-blocked",action="store_true",
                        help="Bind reviewed reference unknowns as unswappable U, never as powers; global10-action cap applies")
    parser.add_argument("--unknown-reference",type=Path,help="Required root/pilot-reviewed PNG for coordinate/appearance binding")
    parser.add_argument("--objective",choices=("crate","syrup_spread","mixed_crate_syrup","reviewed_obstacles","reviewed_avoidance","villain_escape"),default="crate",
                        help="Explicit reviewed objective; syrup mode uses shape/power guidance without goal optimization")
    for k,v in (("x0",106),("y0",303),("dx",52.5),("dy",52.1)):
        parser.add_argument("--"+k,type=float,default=v)
    parser.add_argument("--rows",type=int,default=9)
    parser.add_argument("--cols",type=int,default=9)
    parser.add_argument("--radius",type=int,default=21)
    args = parser.parse_args()
    try:observe.ensure_input_method_allowed(args.input_method)
    except RuntimeError as error:parser.error(str(error))
    if args.input_method=="post-child" and (args.capture_backend!="wgc" or not args.process_start):
        parser.error("Background helper requires explicit WGC capture and pinned --process-start; no PrintWindow fallback")
    if args.input_method=="post-child" and args.expected_moves is None:
        parser.error("Background helper requires reviewed --expected-moves; pixel rollback must block before input")
    if args.expected_moves is not None and (not 1<=args.expected_moves<=99 or not args.hud_reference or args.objective=="villain_escape"):
        parser.error("--expected-moves requires1..99, reviewed campaign HUD and a supported campaign counter")
    if not 1 <= args.max_moves <= 10 or not .85 <= args.min_confidence <= .98 or not 1.5 <= args.settle_seconds <= 10:
        parser.error("max-moves=1..10, confidence=.85...98, settle-seconds=1.5..10 required")
    if not 100<=args.drag_duration_ms<=800:
        parser.error("--drag-duration-ms requires an integer100..800")
    if args.unknown_cells_blocked and not args.unknown_reference:
        parser.error("Reviewed blocked mode requires --unknown-reference PNG")
    if args.unknown_reference and not args.unknown_cells_blocked:
        parser.error("--unknown-reference requires --unknown-cells-blocked")
    if args.objective=="reviewed_obstacles" and not args.unknown_cells_blocked:
        parser.error("--objective reviewed_obstacles requires reviewed blocked mode")
    if args.objective=="villain_escape":
        if not args.hud_reference:
            parser.error("Villain Escape requires its explicit reviewed pinned HUD reference")
        if (args.width,args.height,args.rows,args.cols)!=(567,934,4,9) or any(
                abs(getattr(args,key)-value)>.01 for key,value in (("x0",106),("y0",665),("dx",52.5),("dy",52.1))):
            parser.error("Villain Escape geometry is calibrated only for567x934,9columns x4rows at106,665 with52.5,52.1 spacing")
    if args.allow_wide_power_tier and (not args.allow_known_powers or not args.hud_reference):
        parser.error("--allow-wide-power-tier requires --allow-known-powers and reviewed --hud-reference PNG")
    if args.power_activation!="held_tap" and not args.allow_known_powers:
        parser.error("--power-activation gem_to_power requires --allow-known-powers")
    if args.prefer_visible_syrup and (not args.hud_reference or args.objective in ("crate","villain_escape")):
        parser.error("Visible Syrup ranking requires a reviewed campaign HUD and a reviewed Syrup/mixed/obstacle objective")
    if args.prefer_objective_contacts and (not args.hud_reference or args.objective=="villain_escape"):
        parser.error("Objective-contact ranking requires a reviewed campaign HUD; Escape is excluded")
    if not 1 <= args.rows <= 30 or not 1 <= args.cols <= 30 or args.radius < 4 or args.dx <= 0 or args.dy <= 0:
        parser.error("Invalid grid geometry")
    geometry = {k:getattr(args,k) for k in ("x0","y0","dx","dy","rows","cols","radius")}
    geometry["power_activation_policy"]=args.power_activation
    geometry["min_confidence"]=args.min_confidence
    geometry["prefer_visible_syrup"]=args.prefer_visible_syrup
    geometry["prefer_objective_contacts"]=args.prefer_objective_contacts
    if args.prefer_visible_syrup:
        floor_reference=observe.OUT/"Screens"/"20261108T205137_096761900_L020_A25_CoveredRocketH_RocketV_after.png"
        expected="b6695c08501bf6109a248ab300dc0bc1a7dc50da9850477febcbc70664440d46"
        if not floor_reference.is_file() or hashlib.sha256(floor_reference.read_bytes()).hexdigest()!=expected:
            parser.error("Pinned reviewed visible-Syrup evidence missing or changed")
        geometry["visible_syrup_priority_reference"]=dict(file=str(floor_reference),sha256=expected,
            qualification="Appearance/ranking calibration only; two of four corner medians must be confidently magenta; not coverage OCR")
    if not (args.x0-args.radius >= 0 and args.y0-args.radius >= 0 and
            args.x0+(args.cols-1)*args.dx+args.radius < args.width and
            args.y0+(args.rows-1)*args.dy+args.radius < args.height):
        parser.error("Grid patches must fit expected client dimensions")
    ignored = set()
    for value in args.ignore_empty:
        try:
            r,c = map(int,value.split(","))
            if not (0 <= r < args.rows and 0 <= c < args.cols):
                raise ValueError()
            ignored.add((r,c))
        except ValueError:
            parser.error("--ignore-empty requires in-range zero-based ROW,COL")
    excluded=set()
    for value in args.exclude_cell:
        try:
            r,c=map(int,value.split(","))
            if not (0 <= r < args.rows and 0 <= c < args.cols):
                raise ValueError()
            excluded.add((r,c))
        except ValueError:
            parser.error("--exclude-cell requires in-range zero-based ROW,COL")
    if excluded and not args.mask_reference:
        parser.error("--exclude-cell requires --mask-reference retained PNG; masks are never inferred")
    if len(excluded)>=args.rows*args.cols:
        parser.error("Explicit mask must retain playable cells")
    mask_reference=None
    if args.mask_reference:
        if not args.mask_reference.is_file():
            parser.error("Mask reference PNG does not exist")
        with Image.open(args.mask_reference) as reference:
            if reference.format!="PNG" or reference.size!=(args.width,args.height):
                parser.error("Mask reference must be a PNG with the expected client dimensions")
        mask_reference=dict(path=str(args.mask_reference.resolve()),
                            sha256=hashlib.sha256(args.mask_reference.read_bytes()).hexdigest(),
                            excluded_cells=[list(cell) for cell in sorted(excluded)],
                            qualification="Explicit root-reviewed mask; not inferred from image dimensions")
    geometry["excluded_cells"]=[list(cell) for cell in sorted(excluded)]
    try:
        avoided,avoidance_reference=analyzer.planning_avoidance(args.avoid_cell,args.avoid_rect,args.avoid_reference,
                                                              geometry,(args.width,args.height))
    except ValueError as error:
        parser.error(str(error))
    if avoided & excluded:
        parser.error("Temporary planning avoidance must not overlap explicit outside-board mask")
    if len(avoided|excluded)>=args.rows*args.cols:
        parser.error("Mask and planning avoidance must retain cells for guidance")
    if args.objective=="reviewed_avoidance" and not avoided:
        parser.error("--objective reviewed_avoidance requires --avoid-cell or --avoid-rect and reference")
    geometry["avoided_cells"]=[list(cell) for cell in sorted(avoided)]
    geometry["avoidance_reference"]=avoidance_reference
    args.power_bank=KnownPowers(allow_fallback=args.allow_wide_power_tier) if args.allow_known_powers else None
    args.empty_syrup_bank=KnownEmptySyrup() if args.objective in ("syrup_spread","mixed_crate_syrup") else None
    try:
        hud_type=ReviewedEscapeHUD if args.objective=="villain_escape" else ReviewedHUD
        args.hud_gate=hud_type(args.hud_reference,(args.width,args.height)) if args.hud_reference else None
        args.move_counter_guard=MoveCounterGuard(args.expected_moves) if args.expected_moves is not None else None
        args.blocked_unknown_bank=ReviewedUnknownCells(args.unknown_reference,geometry,(args.width,args.height),
                                  args.min_confidence,args.power_bank,args.objective,args.empty_syrup_bank,args.hud_gate) if args.unknown_cells_blocked else None
    except StopPlay as error:
        parser.error(str(error))
    target=(observe.PostChildTarget(observe.WindowsAPI(),args.hwnd,args.pid,args.title,
                                   (args.width,args.height),args.child_hwnd,args.recording_session)
            if args.input_method=="post-child" else
            GuardedTarget(observe.WindowsAPI(),args.hwnd,args.pid,args.title,
                          (args.width,args.height),args.recording_session))
    observe.configure_capture(target,args.capture_backend,args.process_start)
    moves_dispatched = 0
    try:
        target.verify()
        record(target,"batch_start",geometry=geometry,max_moves=args.max_moves,
               input_method=args.input_method,
               capture_backend=args.capture_backend,expected_process_start=args.process_start,
               expected_moves=args.expected_moves,
               background_backend=target.backend_evidence() if args.input_method=="post-child" else None,
               drag_duration_ms=args.drag_duration_ms,
               recording_session=target.session,ignore_empty=sorted(ignored),
               allow_known_powers=args.allow_known_powers,
               power_activation_policy=args.power_activation,
               allow_wide_power_tier=args.allow_wide_power_tier,
               hud_reference=args.hud_gate.evidence if args.hud_gate else None,
               explicit_mask=mask_reference,
               planning_avoidance=avoidance_reference,
               objective=args.objective,
               prefer_objective_contacts=args.prefer_objective_contacts,
               reviewed_unknown_reference=args.blocked_unknown_bank.evidence if args.blocked_unknown_bank else None,
               empty_syrup_reference=args.empty_syrup_bank.evidence if args.empty_syrup_bank else None,
               power_template_sources=[t["evidence"] for t in args.power_bank.templates] if args.power_bank else [])
        for index in range(args.max_moves):
            aid = observe.unique()
            label = f"{args.label}_{index+1}"
            before = get_stable(target,args,geometry,ignored,aid,label+"_before")
            move = before["candidates"][0]
            record(target,"decision",action_id=aid,recording_session=target.session,
                   explicit_mask=mask_reference,
                   planning_avoidance=avoidance_reference,
                   objective=args.objective,
                   hud_reference=args.hud_gate.evidence if args.hud_gate else None,
                   reviewed_unknown_reference=args.blocked_unknown_bank.evidence if args.blocked_unknown_bank else None,
                   before=public_sample(before),selected=move,
                   scoring_note="Ordinary matches/visible crates, opt-in known power priority; no cascade/RNG prediction")
            target.verify()
            # Recheck the exact screenshot state immediately before dispatch.
            fresh_path = observe.capture(target,label+"_pre_dispatch",aid)
            fresh = inspect(fresh_path,geometry,ignored,args.min_confidence,args.power_bank,args.objective,args.empty_syrup_bank,args.blocked_unknown_bank,args.hud_gate)
            if args.move_counter_guard:fresh["move_counter_guard"]=args.move_counter_guard.check(fresh_path)
            require(stable_pair(before,fresh,geometry),"Board changed before input; selected move abandoned")
            validate_endpoints(move,fresh)
            record(target,"pre_dispatch_verified",action_id=aid,file=str(fresh_path),
                   sha256=fresh["sha256"],hud_gate=fresh["hud_gate"],
                   move_counter_guard=fresh.get("move_counter_guard"),
                   planning_avoidance=fresh["planning_avoidance"],
                   selected=move,note="Fresh screenshot, endpoint, stability and optional HUD gates passed")
            dispatch(target,move,aid,label,args.drag_duration_ms)
            moves_dispatched += 1
            after = get_stable(target,args,geometry,ignored,aid,label+"_after",args.settle_seconds,after_action=True)
            record(target,"observed_after",action_id=aid,after=public_sample(after),
                   before_sha256=fresh["sha256"],after_sha256=after["sha256"],
                   game_acceptance="Requires screenshot/video review; input delivery alone is not acceptance")
            require(after["matrix"] != before["matrix"],"No board matrix change; do not repeat input")
        reason = "bounded_move_limit_reached"
    except Exception as error:
        reason = str(error)
        record(target,"stopped",reason=reason,moves_dispatched=moves_dispatched,
               hud_gate=getattr(error,"hud_result",None))
    print(json.dumps(dict(status="stopped",reason=reason,moves_dispatched=moves_dispatched,
                          max_moves=args.max_moves,decision_log=str(DECISIONS),
                          assistance="AI-assisted screenshot-guided play; not human difficulty sample")))


if __name__ == "__main__":
    main()
