"""Two recorded menu taps from an explicitly reviewed next-level Home image.

Each tap needs two freshly captured matching menu scenes plus the observer's
target, focus and live-video checks. No purchases, booster selections, retries,
unfamiliar dialogs, outcome claims or automatic error recovery.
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


class MenuRunner:
    def __init__(self, adapter, inspector, record, sleep=time.sleep):
        self.adapter, self.inspector, self.record, self.sleep = adapter, inspector, record, sleep

    def pair(self, stage, label):
        previous = None
        for index in range(7):
            path = self.adapter.capture(label+f"_{index}")
            try:
                evidence = getattr(self.inspector, stage)(path)
            except ValueError as failure:
                previous = None
                self.record(dict(phase="menu_sample_rejected_no_input", stage=stage,
                                 file=str(path), error=str(failure)))
            else:
                self.record(dict(phase="menu_sample_checked", stage=stage, file=str(path), evidence=evidence))
                if previous is not None:
                    return dict(stage=stage, files=[str(previous), str(path)],
                                qualification="Two matching sampled menu scenes; not atomic state or a freshness guarantee")
                previous = path
            self.sleep(.15)
        raise core.StopNative("Reviewed "+stage+" page was not established twice; no next menu input")

    def run(self, label, open_only=False):
        attempted = completed = 0
        stage = "home"
        try:
            stages = (("home", (450, 1280)),) if open_only else (("home", (450, 1280)), ("prelevel", (450, 1050)))
            for stage, point in stages:
                rotation = self.adapter.rotate_before_action(label)
                if rotation:
                    self.record(dict(phase="recording_rotated_before_menu_input", **rotation))
                pair = self.pair(stage, label+"_"+stage)
                self.record(dict(phase="menu_decision", stage=stage, point=list(point), pair=pair))
                attempted += 1
                self.record(dict(phase="observer_menu_request_attempted", stage=stage))
                receipt = self.adapter.call(["tap", *point, "--wait", 6 if stage == "prelevel" else 2,
                    "--label", label+"_"+stage,
                    "--note", "Reviewed next-level menu navigation; sampled scene checks, no purchase or booster selection."])
                completed += 1
                self.record(dict(phase="menu_transport_completed", stage=stage, receipt=receipt))
        except (core.StopNative, RuntimeError, OSError, ValueError, subprocess.TimeoutExpired) as failure:
            result = dict(status="stopped_for_review", stage=stage, error=str(failure),
                          observer_requests=attempted, observer_completed_requests=completed)
        else:
            result = dict(status=("home_transport_completed_review_prelevel_after" if open_only else
                                  "two_menu_transports_completed_review_gameplay_after"), observer_requests=attempted,
                          observer_completed_requests=completed, after=receipt.get("file"),
                          qualification="Tap transport only; inspect the retained after-frame for tutorial, board, gate or other result")
        self.record(dict(phase="menu_batch_end", **result))
        return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("serial", "host-image", "boot-id", "label"):
        parser.add_argument("--"+name, required=True)
    for name in ("host-pid", "host-creation-filetime", "level"):
        parser.add_argument("--"+name, required=True, type=int)
    parser.add_argument("--adb", type=Path, required=True)
    parser.add_argument("--adb-server-port",type=int)
    parser.add_argument("--home-reference", type=Path, required=True)
    parser.add_argument("--open-only",action="store_true",help="open pre-level for reviewed starter selection; do not press Play")
    args = parser.parse_args()
    core.require(1 <= args.level <= 100, "Declared reviewed level must be 1..100")
    target = core.BlueStacksTarget(args.serial, args.host_pid, args.host_image, args.host_creation_filetime,
                                  args.boot_id, core.BASE/"Setup/ADBBlueStacksPrivateAuthHold.json")
    target.require_released()
    adapter = core.GuardedCLI(target, args.adb,server_port=args.adb_server_port)
    reference = args.home_reference.resolve()
    core.require(reference.is_relative_to((adapter.out/"Screens").resolve()) and reference.is_file(),
                 "Reviewed Home reference must belong to the explicitly bound boot's Screens directory")
    from read_native_menu import MenuInspector
    inspector = MenuInspector(reference, args.level)
    journal = adapter.out/"NativeMenuDecisions.jsonl"
    def record(row):
        raw = json.dumps(dict(utc=dt.datetime.now(dt.timezone.utc).isoformat(), target=target.record(),
                              label=args.label, declared_reviewed_level=args.level, **row))+"\n"
        fd = os.open(str(journal), os.O_WRONLY|os.O_CREAT|os.O_APPEND, 0o666)
        try:
            os.write(fd, raw.encode("utf-8"))
        finally:
            os.close(fd)
    record(dict(phase="menu_batch_start", open_only=args.open_only,reference=dict(file=str(reference),
                sha256=hashlib.sha256(reference.read_bytes()).hexdigest()),
                runner_sha256=hashlib.sha256(Path(__file__).read_bytes()).hexdigest(),
                inspector_sha256=hashlib.sha256(Path(__file__).with_name("read_native_menu.py").read_bytes()).hexdigest(),
                qualification="Caller-reviewed literal Home label bound to a declared level; no filename or hidden-state inference"))
    print(json.dumps(MenuRunner(adapter, inspector, record).run(args.label,open_only=args.open_only)))


if __name__ == "__main__":
    main()
