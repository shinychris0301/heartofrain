"""At most three recorded board moves on an explicitly bound BlueStacks target.

Ordinary swaps by default; native-validated known powers require explicit opt-in.
Screenshot heuristics only. No menus, inventory tools, profile transitions or
automatic error recovery. Healthy headroom rotation requires explicit opt-in.
The guarded observer remains the input authority.
Counter/scene checks are sampled restrictions, not atomic game-state reads.
"""
from __future__ import annotations

import argparse
import datetime as dt
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import sys
import time

import numpy as np
from PIL import Image

import analyze_board as analyzer
from bluestacks_target import BlueStacksTarget
from play_visual_moves import KnownEmptySyrup, KnownPowers, board_actions, feature_distance, is_empty_patch, patch_feature, prioritize_visible_syrup, stable_pair, visible_cell
from read_native_hud import NativeMoveReader
from rank_native_syrup import prioritize as prioritize_syrup_expansion
from native_violet import KnownViolets
from rank_native_obstacles import prioritize as prioritize_obstacle_contacts

ROOT = Path(__file__).resolve().parents[3]
BASE = ROOT / "Verification/Evidence/MatchVillains237"
NATIVE_POWER_TYPES = frozenset(("RocketV", "RocketH", "TNT", "Flyer", "LuckySnitch"))


class StopNative(RuntimeError):
    pass


def require(condition, message):
    if not condition:
        raise StopNative(message)


def planning_targets_remain(sample, objective):
    if objective == "syrup":
        return True
    if objective == "violet":
        return sample.get("has_violets", False) or sample["has_crates"]
    return sample["has_crates"]


def prioritize_crate_contacts(candidates):
    """Potential visible contacts first; no promised damage or hidden policy."""
    return sorted(candidates, key=lambda m: (-len(m["adjacent_crate_cells"]), -m["heuristic_score"],
                                             -m["confidence"], m["from_cell"], m["to_cell"]))


def candidate_identity(move):
    return json.dumps({key: move.get(key) for key in
                       ("action", "from_cell", "to_cell", "matched_cells", "power_types")}, sort_keys=True)


def rank_power_actions(moves, board):
    """Visible line/proximity heuristic; no simulated blast, flight or damage."""
    crates = {(r,c) for r,row in enumerate(board) for c,value in enumerate(row) if value in analyzer.CRATE_APPEARANCES}
    specials = {(r,c) for r,row in enumerate(board) for c,value in enumerate(row) if value.startswith("P")}
    for move in moves:
        if move["action"] == "known_power_combo":
            move["native_planning_score"] = 1000 + move["heuristic_score"]
            continue
        r,c = move["from_cell"];kind = move["power_types"][0]
        if kind == "RocketV":
            contacts = sum(x == c for y,x in crates)
            chains = sum(x == c and (y,x) != (r,c) for y,x in specials)
        elif kind == "RocketH":
            contacts = sum(y == r for y,x in crates)
            chains = sum(y == r and (y,x) != (r,c) for y,x in specials)
        elif kind == "TNT":
            contacts = sum(abs(y-r) <= 2 and abs(x-c) <= 2 for y,x in crates)
            chains = sum(abs(y-r) <= 2 and abs(x-c) <= 2 and (y,x) != (r,c) for y,x in specials)
        else:
            contacts,chains = int(bool(crates)),0
        move["native_planning_score"] = 12*contacts + 4*chains
        move["ranking_qualification"] = "Visible line/proximity and possible chain heuristic; targets, footprint and damage are not predicted"
    return sorted(moves,key=lambda m:(-m["native_planning_score"],-m["confidence"],m["from_cell"]))


def merge_actions(powers, ordinary):
    return ([m for m in powers if m["native_planning_score"] > 0] + ordinary
            + [m for m in powers if m["native_planning_score"] <= 0])


def authorize_candidate(move, sample, geometry, allow_powers):
    action = move.get("action", "ordinary_swap")
    if action == "ordinary_swap":
        require(move["swap_colors"][0] in analyzer.GEMS and move["swap_colors"][1] in analyzer.GEMS,
                "Candidate is not an ordinary-gem swap")
        return
    require(allow_powers and action in ("known_power_tap", "known_power_combo"),
            "Power activation requires explicit opt-in")
    endpoints = [move["from_cell"]] + ([move["to_cell"]] if action == "known_power_combo" else [])
    require(len(move.get("power_types", [])) == len(endpoints), "Power endpoint/type count differs")
    if len(endpoints) == 2:
        require(sum(abs(a-b) for a,b in zip(*endpoints)) == 1, "Combo powers must be adjacent")
    cells = {(cell["row"],cell["col"]): cell for cell in sample["cells"]}
    for index, endpoint in enumerate(endpoints):
        cell = cells.get(tuple(endpoint), {})
        power = cell.get("power", {})
        require(power.get("accepted") and power.get("accepted_tier") == "strict"
                and power.get("type") in NATIVE_POWER_TYPES
                and power["type"] == move["power_types"][index],
                "Power endpoint is not an exact strict native-validated type")
        expected_pixel = [round(geometry["x0"]+endpoint[1]*geometry["dx"]),
                          round(geometry["y0"]+endpoint[0]*geometry["dy"])]
        require(move["from_pixel" if index == 0 else "to_pixel"] == expected_pixel,
                "Power pixel/cell mapping differs from the reviewed grid")


class NativeInspector:
    """Known powers are unswappable; explicit unknowns bind one reviewed appearance."""
    def __init__(self, geometry, reference, unknown=(), excluded=(), powers=None, minimum=.90,
                 allow_powers=False, allow_empty=False, objective="crate", allow_violets=False, violets=None):
        self.geometry = dict(geometry)
        self.unknown, self.excluded = set(unknown), set(excluded)
        self.minimum = minimum
        self.allow_powers = allow_powers
        self.allow_empty = allow_empty
        require(objective in ("crate","syrup","violet"),"Unreviewed planning objective")
        require(objective != "violet" or allow_violets,"Violet objective requires explicit appearance opt-in")
        self.objective = objective
        self.violets = (violets if violets is not None else KnownViolets()) if allow_violets else None
        require(not self.violets or (self.violets.native_validated and not self.violets.allow_fallback),
                "Strict native-validated Violet bank required")
        self.empty_syrup = KnownEmptySyrup() if allow_empty and objective == "syrup" else None
        self.powers = powers if powers is not None else KnownPowers(allow_fallback=False)
        require(not getattr(self.powers, "allow_fallback", False), "Strict power bank required")
        reference = Path(reference).resolve()
        picture = Image.open(reference).convert("RGB")
        require(picture.size == (900, 1600), "Reference must be native900x1600")
        g = self.geometry
        require(1 <= g["rows"] <= 12 and 1 <= g["cols"] <= 12, "Invalid grid extent")
        require(6 <= g["radius"] < min(g["dx"], g["dy"]) / 2, "Invalid sample radius")
        all_cells = {(r, c) for r in range(g["rows"]) for c in range(g["cols"])}
        require(self.unknown <= all_cells and self.excluded < all_cells and not self.unknown & self.excluded,
                "Unknown/excluded cells must be distinct in-range cells; retain active cells")
        for r, c in all_cells:
            x, y = self.center(r, c)
            require(g["radius"] <= x < 900-g["radius"] and 320 <= y <= 1400,
                    "Grid must stay inside the reviewed gameplay region")
        self.blocked = {cell: patch_feature(picture, *self.center(*cell), min(g["dx"], g["dy"]))
                        for cell in self.unknown}
        self.evidence = {"file": str(reference), "sha256": hashlib.sha256(reference.read_bytes()).hexdigest(),
                         "unknown_cells": sorted(map(list, self.unknown)),
                         "excluded_cells": sorted(map(list, self.excluded)),
                         "qualification": "Explicit planning restrictions; not obstacle identity, health or authored mask inference"}
        if self.violets:
            self.evidence["violet_bank"] = dict(
                module_sha256=hashlib.sha256(Path(__file__).with_name("native_violet.py").read_bytes()).hexdigest(),
                native_validation=getattr(self.violets,"native_validation_evidence",[]),
                qualification="Native-validated unswappable appearance only; no durability or removal inference")

    def center(self, r, c):
        g = self.geometry
        return g["x0"] + c*g["dx"], g["y0"] + r*g["dy"]

    def __call__(self, path):
        path = Path(path)
        picture = Image.open(path).convert("RGB")
        require(picture.size == (900, 1600), "Native image geometry changed")
        hsv = np.asarray(picture.convert("HSV"), dtype=np.float32)
        board, confidence, details = [], [], []
        for r in range(self.geometry["rows"]):
            row, scores = [], []
            for c in range(self.geometry["cols"]):
                x, y = self.center(r, c)
                if (r, c) in self.excluded:
                    cell = {"symbol": "#", "confidence": 1., "reason": "explicit_exclusion"}
                elif (r, c) in self.unknown:
                    features = [patch_feature(picture, x, y, min(self.geometry["dx"], self.geometry["dy"]), offset)
                                for offset in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1))]
                    distance = min(feature_distance(q, self.blocked[(r, c)]) for q in features)
                    require(distance <= .055, f"Reviewed unknown changed at{r,c}; inspect again")
                    cell = {"symbol": "X", "confidence": 1., "reason": "reviewed_unswappable_unknown",
                            "appearance_distance": distance}
                else:
                    violet = (self.violets.classify(picture,x,y,min(self.geometry["dx"],self.geometry["dy"]))
                              if self.violets else None)
                    if violet and violet.get("accepted"):
                        require(violet.get("accepted_tier") == "strict" and violet.get("native_validated"),
                                "Only strict native-validated Violet appearance is permitted")
                        cell = {"symbol":"V","confidence":violet["confidence"],"violet":violet,
                                "reason":"strict_native_violet_appearance_unswappable"}
                    else:
                        cell = visible_cell(picture,hsv,x,y,self.geometry,self.powers,
                                            "syrup_spread" if self.empty_syrup else "crate",self.empty_syrup)
                    if self.allow_empty and cell["symbol"] == "?" and is_empty_patch(picture,x,y,self.geometry["radius"]):
                        cell = {"symbol":".","confidence":1.,"reason":"flat_desaturated_empty_appearance_unswappable"}
                    power = cell.get("power")
                    if power:
                        require(power.get("accepted") and power.get("accepted_tier") == "strict",
                                "Only strict known-power blocking is permitted")
                    # A strict accepted power is blocked, never activated. Its
                    # heuristic confidence need not meet the ordinary-swap cutoff.
                    require(cell["symbol"] != "?" and not cell.get("dim", False)
                            and (power or cell["confidence"] >= self.minimum),
                            f"Unknown, dim or low-confidence cell{r,c}; inspect before another input")
                row.append(cell["symbol"])
                scores.append(cell["confidence"])
                details.append({"row": r, "col": c, **cell})
            board.append(row)
            confidence.append(scores)
        candidates = prioritize_crate_contacts([m for m in analyzer.candidates(board, confidence, self.geometry)
                                               if m["confidence"] >= self.minimum])
        for move in candidates:
            move["action"] = "ordinary_swap"
        if self.allow_powers:
            power_cells = {(cell["row"],cell["col"]):cell["power"] for cell in details
                           if cell.get("power",{}).get("type") in NATIVE_POWER_TYPES}
            powers = [move for move in board_actions(board, confidence, self.geometry, power_cells)
                      if move["action"] in ("known_power_tap", "known_power_combo")]
            candidates = merge_actions(rank_power_actions(powers,board),candidates)
        if self.objective == "syrup":
            candidates = prioritize_syrup_expansion(hsv,board,self.geometry,candidates)
        elif self.objective == "violet":
            candidates = prioritize_obstacle_contacts(board,candidates)
        # No power activation exists without opt-in; even then only strict native-validated types enter.
        return {"path": str(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                "matrix": [" ".join(row) for row in board], "picture": picture,
                "candidates": candidates, "cells": details,
                "planning_objective":self.objective,
                "has_crates": any(v in analyzer.CRATE_APPEARANCES for row in board for v in row),
                "has_violets": any(v == "V" for row in board for v in row)}


class GuardedCLI:
    def __init__(self, target, adb, wait=2., duration=350):
        self.target, self.wait, self.duration = target, wait, duration
        self.out = BASE / "ADBBlueStacks" / ("Boot_" + target.boot_id)
        self.prefix = [sys.executable, str(Path(__file__).with_name("observe.py")), "--bluestacks",
                       "--serial", target.serial, "--adb", str(adb), "--host-pid", str(target.host_pid),
                       "--host-image", target.host_image, "--host-creation-filetime", str(target.host_creation_filetime),
                       "--boot-id", target.boot_id]

    def call(self, args):
        p = subprocess.run(self.prefix + list(map(str, args)), capture_output=True, text=True,
                           timeout=100, creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
        require(p.returncode == 0, "Guarded observer stopped: " + p.stderr[-3500:])
        try:
            return json.loads(p.stdout)
        except ValueError:
            raise StopNative("Observer output was not an unambiguous receipt") from None

    def capture(self, label):
        result = self.call(["capture", "--label", label])
        path = Path(result["file"]).resolve()
        require(path.is_relative_to((self.out / "Screens").resolve()) and path.is_file(),
                "Capture is outside the explicitly bound native session")
        return path

    def rotate_before_action(self, label):
        """Rotate only a healthy matching source before input; never recover errors."""
        self.target.require_released()
        path = self.out / ("VideoState_bluestacks_" + self.target.boot_id + ".json")
        try:
            state = json.loads(path.read_text(encoding="utf-8"))
            launch = state.get("segment_launch_monotonic")
            health = dt.datetime.fromisoformat(state["health_utc"])
            health_age = (dt.datetime.now(dt.timezone.utc)-health).total_seconds()
        except (OSError, ValueError, TypeError, KeyError):
            raise StopNative("No valid source for an authorized headroom rotation") from None
        require(state.get("bluestacks_target") == self.target.record()
                and state.get("status") == "recording" and state.get("native_ready") is True
                and state.get("pending") and not state.get("error") and -.1 <= health_age <= 3,
                "Headroom rotation requires a healthy matching active source")
        require(type(launch) in (int,float) and math.isfinite(launch), "Invalid recording clock")
        elapsed = time.monotonic()-launch
        require(math.isfinite(elapsed) and elapsed >= 0, "Recording clock changed")
        if 170-elapsed >= 80:
            return None
        stopped = self.call(["video-stop"])
        require(stopped.get("status") == "stopped" and stopped.get("pending") is None
                and not stopped.get("error"), "Source did not finalize normally; no automatic recovery")
        started = self.call(["video-start","--label",label+"_headroom_rotation"])
        require(started.get("native_ready") is True, "New recording is not ready")
        return {"previous_session":state["session"],"next_session":started["session"],
                "inputs_during_gap":0,"reason":"Healthy source rotated before the next board action"}

    def swipe(self, move, label, expected):
        kind = move.get("action", "ordinary_swap")
        require(kind in ("ordinary_swap", "known_power_tap", "known_power_combo"), "Unpermitted action kind")
        values = (["tap", *move["from_pixel"]] if kind == "known_power_tap" else
                  ["swipe", *move["from_pixel"], *move["to_pixel"], self.duration])
        return self.call([*values,
                          "--wait", self.wait, "--label", label,
                          "--note", f"Bounded {kind}, expected{expected}; sampled screenshot/counter restrictions, not atomic state."])


def serializable(sample):
    return {k: v for k, v in sample.items() if k != "picture"}


class BoundedNativePlayer:
    def __init__(self, adapter, reader, inspect, geometry, record, sleep=time.sleep, stable=None,
                 allow_powers=False,reuse_after=False,rotate=False):
        self.adapter, self.reader, self.inspect = adapter, reader, inspect
        self.geometry, self.record, self.sleep = geometry, record, sleep
        self.stable = stable or (lambda a, b: stable_pair(a, b, self.geometry))
        self.allow_powers = allow_powers
        self.reuse_after,self.rotate = reuse_after,rotate
        self.objective = "crate"

    def sample(self, expected, label):
        path = self.adapter.capture(label)
        reading = self.reader.read(path)
        self.record({"phase": "counter_checked", "label": label, "reading": reading, "expected": expected})
        require(reading.get("status") == "read" and type(reading.get("moves")) is int
                and reading["moves"] == expected, "Move reader abstained or exact expected counter differs")
        result = self.inspect(path)
        result["moves"] = reading["moves"]
        self.record({"phase": "scene_checked", "label": label, "sample": serializable(result)})
        return result

    def pair(self, expected, label, after=False):
        previous, last_error = None, None
        for i in range(6 if after else 2):
            try:
                current = self.sample(expected, label + f"_{i}")
            except (StopNative, RuntimeError) as error:
                self.record({"phase": "sample_abstained", "label": label, "error": str(error)})
                if not after:
                    raise
                previous, last_error = None, error
            else:
                if previous is not None and self.stable(previous, current):
                    current["stability_pair_files"] = [previous.get("path"),current.get("path")]
                    return current
                previous = current
            self.sleep(.15)
        raise StopNative("Two stable native scenes were not established" + (": " + str(last_error) if last_error else ""))

    def run(self, expected, maximum, label):
        require(type(maximum) is int and 1 <= maximum <= 3, "Maximum recorded board moves is1..3")
        require(type(expected) is int and 1 <= expected <= 99, "Explicit positive expected counter required")
        accepted, dispatched, attempted = 0, 0, 0
        cached = None
        try:
            for index in range(maximum):
                if self.rotate:
                    rotated = self.adapter.rotate_before_action(label)
                    if rotated:
                        self.record({"phase":"recording_rotated_before_input",**rotated})
                        cached = None
                if self.reuse_after and cached is not None:
                    before = cached
                    self.record({"phase":"planning_reuses_checked_after_pair","moves":expected,
                                 "source_pair":before.get("stability_pair_files"),
                                 "note":"Two new pretransport frames must still match this checked pair"})
                else:
                    before = self.pair(expected, label + f"_{index+1}_before")
                require(planning_targets_remain(before,self.objective), "No visible declared planning targets; inspect outcome or new objective")
                require(before["candidates"], "No high-confidence ordinary swap; inspect powers manually")
                move = before["candidates"][0]
                authorize_candidate(move, before, self.geometry, self.allow_powers)
                fresh = self.pair(expected, label + f"_{index+1}_pretransport")
                require(self.stable(before, fresh), "Scene changed after planning; no input")
                require(any(candidate_identity(m) == candidate_identity(move) for m in fresh["candidates"]),
                        "Planned match is absent from the final sampled scene")
                authorize_candidate(move, fresh, self.geometry, self.allow_powers)
                self.record({"phase": "decision", "expected": expected, "move": move,
                             "note": "Final sampled pair precedes guarded observer CLI; focus/headroom are checked there. No atomic counter guarantee."})
                attempted += 1
                self.record({"phase": "observer_request_attempted", "expected": expected})
                receipt = self.adapter.swipe(move, label + f"_{index+1}", expected)
                dispatched += 1
                self.record({"phase": "transport_completed", "receipt": receipt,
                             "note": "Receipt is not acceptance; checking exact decrement and stable board next"})
                after = self.pair(expected-1, label + f"_{index+1}_after", after=True)
                expected -= 1
                accepted += 1
                self.record({"phase": "accepted_by_sampled_counter", "moves": expected,
                             "sample": serializable(after)})
                cached = after
                if expected == 0 or not planning_targets_remain(after,self.objective):
                    break
        except (StopNative, RuntimeError, OSError, ValueError, subprocess.TimeoutExpired) as error:
            unresolved = attempted > accepted
            result = {"status": "stopped_for_review", "error": str(error), "accepted": accepted,
                      "observer_requests": attempted, "observer_completed_requests": dispatched,
                      "acceptance_unresolved": unresolved,
                      "expected_next": None if unresolved else expected,
                      "last_checked_expected": expected}
        else:
            result = {"status": "bounded_batch_finished", "accepted": accepted,
                      "observer_requests": attempted, "observer_completed_requests": dispatched,
                      "acceptance_unresolved": False, "expected_next": expected}
        self.record({"phase": "batch_end", **result})
        return result


def main():
    p = argparse.ArgumentParser(description=__doc__)
    for name in ("serial", "host-image", "boot-id"):
        p.add_argument("--" + name, required=True)
    for name in ("host-pid", "host-creation-filetime", "expected-moves"):
        p.add_argument("--" + name, required=True, type=int)
    p.add_argument("--adb", required=True, type=Path)
    p.add_argument("--reference", required=True, type=Path)
    p.add_argument("--max-moves", type=int, default=1)
    p.add_argument("--allow-known-powers", action="store_true",
                   help="opt in to exact-known native Rocket/TNT/Snitch taps/combos; no Orb/menu/tool actions")
    p.add_argument("--allow-empty", action="store_true",
                   help="opt in to blocking flat desaturated active-grid patches as empty; never target them or infer a mask")
    p.add_argument("--reuse-after-pair",action="store_true",
                   help="reuse the last checked after-pair for next planning; always retain new pretransport/after pairs")
    p.add_argument("--rotate-on-headroom",action="store_true",
                   help="rotate a healthy matching video before input when under80s remain; no error recovery")
    p.add_argument("--label", required=True)
    p.add_argument("--objective",choices=("crate","syrup","violet"),default="crate",
                   help="declared reviewed objective; syrup ranking uses visible magenta corners only")
    p.add_argument("--allow-violets",action="store_true")
    p.add_argument("--unknown", action="append", default=[], metavar="ROW,COL")
    p.add_argument("--exclude", action="append", default=[], metavar="ROW,COL")
    for name, default, kind in (("rows",9,int),("cols",9,int),("x0",90,float),("y0",508,float),
                                ("dx",90,float),("dy",90,float),("radius",29,int)):
        p.add_argument("--" + name, type=kind, default=default)
    args = p.parse_args()
    require(1 <= args.max_moves <= 3, "Maximum recorded board moves is1..3")
    target = BlueStacksTarget(args.serial, args.host_pid, args.host_image, args.host_creation_filetime,
                             args.boot_id, BASE / "Setup/ADBBlueStacksPrivateAuthHold.json")
    target.require_released()  # Blocks before any observer subprocess or guest call.
    geometry = {key: getattr(args, key) for key in ("rows","cols","x0","y0","dx","dy","radius")}
    def cells(values):
        result = set()
        for value in values:
            parts = value.split(",")
            require(len(parts) == 2, "Cells require ROW,COL")
            result.add(tuple(map(int, parts)))
        return result
    inspect = NativeInspector(geometry, args.reference, cells(args.unknown), cells(args.exclude),
                              allow_powers=args.allow_known_powers,allow_empty=args.allow_empty,objective=args.objective,
                              allow_violets=args.allow_violets)
    adapter = GuardedCLI(target, args.adb)
    decisions = adapter.out / "NativeVisualDecisions.jsonl"
    decisions.parent.mkdir(parents=True, exist_ok=True)
    def record(row):
        payload = json.dumps({"utc": dt.datetime.now(dt.timezone.utc).isoformat(),
                              "target": target.record(), "label": args.label, **row}) + "\n"
        descriptor = os.open(str(decisions), os.O_WRONLY | os.O_APPEND | os.O_CREAT, 0o666)
        try:
            os.write(descriptor, payload.encode("utf-8"))
        finally:
            os.close(descriptor)
    record({"phase": "batch_start", "expected": args.expected_moves, "maximum": args.max_moves,
            "geometry": geometry, "reference": inspect.evidence,
            "planning_objective":args.objective,
            "allow_known_powers": args.allow_known_powers,
            "allow_empty": args.allow_empty,
            "reuse_after_pair":args.reuse_after_pair,"rotate_on_headroom":args.rotate_on_headroom,
            "helper_sha256": hashlib.sha256(Path(__file__).read_bytes()).hexdigest(),
            "reader_sha256": hashlib.sha256(Path(__file__).with_name("read_native_hud.py").read_bytes()).hexdigest()})
    player = BoundedNativePlayer(adapter, NativeMoveReader(), inspect, geometry, record,
                                  allow_powers=args.allow_known_powers,reuse_after=args.reuse_after_pair,
                                  rotate=args.rotate_on_headroom)
    player.objective = args.objective
    result = player.run(args.expected_moves,args.max_moves,args.label)
    print(json.dumps(result))


if __name__ == "__main__":
    main()
