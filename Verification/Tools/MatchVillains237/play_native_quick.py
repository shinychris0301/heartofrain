"""Lean recorded native batches: stable before every input, checked SDK after-frame.

Uses the observer's existing before/after captures instead of requesting a
second after-pair. Every next input still requires two agreeing current-counter
scenes, strict typed endpoints and the observer's identity/focus/video guards.
Final after-samples are single-frame observations and are labeled accordingly.
No menus, inventory tools, private data, automatic error recovery or transitions.
"""
from __future__ import annotations

import argparse
import datetime as dt
import hashlib
import json
import os
from pathlib import Path
import subprocess
import time

import play_native_moves as core
from read_native_hud import NativeMoveReader


class CounterMismatch(core.StopNative):
    pass


class QuickAdapter(core.GuardedCLI):
    def receipt_path(self, receipt):
        path = Path(receipt["file"]).resolve()
        core.require(path.is_relative_to((self.out/"Screens").resolve()) and path.is_file(),
                     "Observer after-frame is outside the bound boot")
        return path


class QuickPlayer(core.BoundedNativePlayer):
    def existing(self, path, expected, label):
        reading = self.reader.read(path)
        self.record({"phase":"counter_checked","label":label,"reading":reading,"expected":expected})
        if not (reading.get("status") == "read" and type(reading.get("moves")) is int
                and reading["moves"] == expected):
            raise CounterMismatch("Exact counter differs or reader abstained")
        scene = self.inspect(path)
        scene["moves"] = reading["moves"]
        self.record({"phase":"scene_checked","label":label,"sample":core.serializable(scene)})
        return scene

    def stable_before(self, expected, cached, label):
        previous = cached
        for index in range(7):
            # Transport/identity failures stay outside the scene retry block.
            path = self.adapter.capture(label+f"_{index}")
            try:
                current = self.existing(path,expected,label)
            except core.StopNative as failure:
                previous = None
                self.record({"phase":("before_counter_rejected_no_input" if isinstance(failure,CounterMismatch)
                                      else "before_scene_rejected_no_input"),
                             "error":str(failure),"expected":expected,"file":str(path)})
                self.sleep(.15)
                continue
            if previous is not None and self.stable(previous,current):
                self.record({"phase":"current_pair_agrees_before_input","expected":expected,
                             "files":[previous.get("path"),current.get("path")]})
                return current
            previous = current
            self.sleep(.15)
        raise core.StopNative("Current board did not stabilize before input")

    def checked_after(self, receipt, expected, label):
        path = self.adapter.receipt_path(receipt)
        error = None
        for index in range(6):
            try:
                return self.existing(path,expected,label+f"_{index}")
            except (core.StopNative,RuntimeError) as failure:
                error = failure
                self.record({"phase":"after_sample_abstained","error":str(failure),"file":str(path)})
                if index < 5:
                    self.sleep(.15)
                    path = self.adapter.capture(label+f"_retry_{index}")
        raise core.StopNative("Observer after-frame never reached the exact next counter/known board: "+str(error))

    def run(self, expected, maximum, label):
        core.require(type(maximum) is int and 1 <= maximum <= 12,"Maximum recorded moves is1..12")
        core.require(type(expected) is int and 1 <= expected <= 99,"Explicit positive counter required")
        accepted = attempted = completed = 0
        cached = None
        try:
            for index in range(maximum):
                rotated = self.adapter.rotate_before_action(label)
                if rotated:
                    cached = None
                    self.record({"phase":"recording_rotated_before_input",**rotated})
                before = self.stable_before(expected,cached,label+f"_{index+1}_before")
                core.require(core.planning_targets_remain(before,self.objective),"No visible declared planning targets remain; inspect outcome")
                core.require(before["candidates"],"No known permitted board move")
                move = before["candidates"][0]
                core.authorize_candidate(move,before,self.geometry,self.allow_powers,self.allow_orbs)
                self.record({"phase":"decision","expected":expected,"move":move,
                             "verification_mode":"two agreeing scenes before input; single checked observer after-frame"})
                attempted += 1
                self.record({"phase":"observer_request_attempted","expected":expected})
                receipt = self.adapter.swipe(move,label+f"_{index+1}",expected)
                completed += 1
                self.record({"phase":"transport_completed","receipt":receipt})
                cached = self.checked_after(receipt,expected-1,label+f"_{index+1}_after")
                expected -= 1
                accepted += 1
                self.record({"phase":"accepted_by_checked_observer_after","moves":expected,
                             "sample":core.serializable(cached),"after_stability":"single checked frame; next input needs a new agreeing frame"})
                if expected == 0 or not core.planning_targets_remain(cached,self.objective):
                    break
        except (core.StopNative,RuntimeError,OSError,ValueError,subprocess.TimeoutExpired) as failure:
            unresolved = attempted > accepted
            result = dict(status="stopped_for_review",error=str(failure),accepted=accepted,
                          observer_requests=attempted,observer_completed_requests=completed,
                          acceptance_unresolved=unresolved,expected_next=None if unresolved else expected)
        else:
            result = dict(status="bounded_batch_finished",accepted=accepted,observer_requests=attempted,
                          observer_completed_requests=completed,acceptance_unresolved=False,expected_next=expected)
        self.record({"phase":"batch_end",**result})
        return result


def main():
    p = argparse.ArgumentParser(description=__doc__)
    for name in ("serial","host-image","boot-id"):
        p.add_argument("--"+name,required=True)
    for name in ("host-pid","host-creation-filetime","expected-moves"):
        p.add_argument("--"+name,required=True,type=int)
    p.add_argument("--adb",type=Path,required=True)
    p.add_argument("--adb-server-port",type=int)
    p.add_argument("--reference",type=Path,required=True)
    p.add_argument("--label",required=True)
    p.add_argument("--max-moves",type=int,default=3)
    p.add_argument("--objective",choices=("crate","syrup","violet","shapes","obstacles","soil"),default="crate")
    p.add_argument("--allow-native-blockers",action="store_true")
    p.add_argument("--allow-violets",action="store_true")
    p.add_argument("--allow-native-orbs",action="store_true")
    p.add_argument("--allow-known-powers",action="store_true")
    p.add_argument("--allow-empty",action="store_true")
    p.add_argument("--unknown",action="append",default=[])
    p.add_argument("--exclude",action="append",default=[])
    p.add_argument("--actor-reference",type=Path,
                   help="reviewed native screenshot of one unswappable moving actor")
    p.add_argument("--actor-cell",help="zero-based ROW,COL of the actor in --actor-reference")
    for name,default,kind in (("rows",9,int),("cols",9,int),("x0",90,float),("y0",508,float),
                             ("dx",90,float),("dy",90,float),("radius",29,int)):
        p.add_argument("--"+name,type=kind,default=default)
    p.add_argument("--allow-native-vacancies",action="store_true",
                   help="strict pinned native bare-floor vacancies; requires --allow-empty")
    args = p.parse_args()
    if (args.actor_reference is None) != (args.actor_cell is None):
        p.error("--actor-reference and --actor-cell must be supplied together")
    if args.allow_native_vacancies and not args.allow_empty:
        p.error("--allow-native-vacancies requires --allow-empty")
    core.require(1 <= args.max_moves <= 12,"Maximum recorded moves is1..12")
    target = core.BlueStacksTarget(args.serial,args.host_pid,args.host_image,args.host_creation_filetime,
                                   args.boot_id,core.BASE/"Setup/ADBBlueStacksPrivateAuthHold.json")
    target.require_released()
    geometry = {name:getattr(args,name) for name in ("rows","cols","x0","y0","dx","dy","radius")}
    def cells(values):
        result = set()
        for value in values:
            parts = value.split(",");core.require(len(parts)==2,"Cells require ROW,COL")
            result.add(tuple(map(int,parts)))
        return result
    inspector = core.NativeInspector(geometry,args.reference,cells(args.unknown),cells(args.exclude),
                                     allow_powers=args.allow_known_powers,allow_empty=args.allow_empty,objective=args.objective,
                                     allow_violets=args.allow_violets,allow_orbs=args.allow_native_orbs,
                                     allow_blockers=args.allow_native_blockers,allow_native_vacancies=args.allow_native_vacancies,
                                     actor_reference=args.actor_reference,
                                     actor_cell=next(iter(cells([args.actor_cell]))) if args.actor_cell else None)
    adapter = QuickAdapter(target,args.adb,server_port=args.adb_server_port)
    journal = adapter.out/"NativeQuickDecisions.jsonl";journal.parent.mkdir(parents=True,exist_ok=True)
    def record(row):
        data = json.dumps({"utc":dt.datetime.now(dt.timezone.utc).isoformat(),"target":target.record(),
                           "label":args.label,**row})+"\n"
        fd = os.open(str(journal),os.O_WRONLY|os.O_APPEND|os.O_CREAT,0o666)
        try:os.write(fd,data.encode("utf-8"))
        finally:os.close(fd)
    record({"phase":"batch_start","verification_mode":"quick observer-after pipeline","expected":args.expected_moves,
            "maximum":args.max_moves,"geometry":geometry,"allow_native_vacancies":args.allow_native_vacancies,"reference":inspector.evidence,"objective":args.objective,
            "quick_source_sha256":hashlib.sha256(Path(__file__).read_bytes()).hexdigest(),
            "core_source_sha256":hashlib.sha256(Path(core.__file__).read_bytes()).hexdigest(),
            "reader_sha256":hashlib.sha256(Path(__file__).with_name("read_native_hud.py").read_bytes()).hexdigest()})
    player = QuickPlayer(adapter,NativeMoveReader(),inspector,geometry,record,allow_powers=args.allow_known_powers,
                         allow_orbs=args.allow_native_orbs)
    player.objective = args.objective
    print(json.dumps(player.run(args.expected_moves,args.max_moves,args.label)))


if __name__ == "__main__":main()
