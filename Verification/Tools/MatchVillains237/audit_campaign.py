"""Reconcile the manual campaign registry against finalized recording artifacts.

Read-only toward the registry and game. Artifact checks do not recognize victory
screens, certify uninterrupted footage, or promote pending levels to completed.
The optional JSON report records what was checked and any coverage uncertainties.
"""
from __future__ import annotations

import argparse
import csv
import datetime as dt
import hashlib
import io
import json
import math
import os
from pathlib import Path
import re
import tempfile


DEFAULT = Path(__file__).resolve().parents[3] / "Verification/Evidence/MatchVillains237"
SESSION = re.compile(r"\d{8}T\d{6}_\d{9}")
RESIZE_ERROR = "Confirmed client resized during recording; stream stopped"
PRINTWINDOW_BACKEND = "PrintWindow BGRA piped to FFmpeg rawvideo"
WGC_BACKEND = "Windows Graphics Capture BGRA piped to FFmpeg rawvideo"


def wgc_resize_error(value):
    return bool(isinstance(value, str) and value.splitlines() and value.splitlines()[0] in {
        "System.InvalidOperationException: Client geometry changed; capture stopped",
        "System.InvalidOperationException: WGC frame/DWM/client geometry mismatch; no guessed crop"})


def parse_wgc_qpc_age_error(value):
    """Only the reviewed advancing-but-too-old frame rejection, never regression."""
    if not isinstance(value, str) or not value.splitlines():
        return None
    lines = value.splitlines()
    number = r"([+-]?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)"
    pattern = (r"System\.InvalidOperationException: Capture frame QPC regressed, predates session or is too old: current="
               + number + ", previous=" + number + ", start=" + number + ", age=" + number)
    match = re.fullmatch(pattern, lines[0])
    if not match or any(not line.startswith("   at ") for line in lines[1:]):
        return None
    current, previous, start, age = map(float, match.groups())
    if not (all(math.isfinite(x) for x in (current, previous, start, age))
            and current > previous >= start > 0 and age > 2):
        return None
    return dict(current_qpc=current, previous_qpc=previous, session_start_qpc=start, rejected_age_seconds=age)


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def timestamp(value):
    if not isinstance(value, str):
        raise ValueError("timestamp must be a string with a UTC offset")
    result = dt.datetime.fromisoformat(value.replace("Z", "+00:00"))
    if result.tzinfo is None:
        raise ValueError("UTC offset is required")
    return result


def local(root, value):
    if not isinstance(value, str) or not value.strip():
        raise ValueError("missing local evidence path")
    value = value.replace("\\", "/")
    if re.match(r"^[a-z]+://", value, re.I):
        raise ValueError("remote path is not retained evidence")
    path = Path(value)
    if not path.is_absolute():
        prefix = "Verification/Evidence/" + root.name + "/"
        path = root / (value[len(prefix):] if value.startswith(prefix) else value)
    path = path.resolve()
    if not path.is_relative_to(root):
        raise ValueError("path leaves evidence directory")
    if not path.is_file():
        raise ValueError("evidence file is missing: " + value)
    return path


def read_journal(root):
    path = root / "Windows/Actions.jsonl"
    if not path.is_file():
        return [], ["Windows action journal is absent"]
    snapshot = path.read_bytes()
    lines = snapshot.splitlines()
    rows, issues = [], []
    for index, line in enumerate(lines):
        try:
            row = json.loads(line)
            if not isinstance(row, dict):
                raise ValueError("row is not an object")
            rows.append(row)
        except (ValueError, UnicodeError) as error:
            # A live writer may be between bytes of its final append.
            label = "partial live tail" if index == len(lines)-1 and not snapshot.endswith(b"\n") else "invalid row"
            issues.append(f"Action journal line {index+1}: {label}: {error}")
    return rows, issues


def checked_pre_dispatch_rejections(root, attempt, journal, identity):
    """Retain explicit human-reviewed zero-transport facts; never infer them from an error alone."""
    declarations = attempt.get("pre_dispatch_rejections", [])
    if not isinstance(declarations, list):
        raise ValueError("pre_dispatch_rejections must be a list")
    checked = {}
    for item in declarations:
        if not isinstance(item, dict):
            raise ValueError("pre-dispatch rejection must be an object")
        aid, error = item.get("action_id"), item.get("error")
        if (not isinstance(aid, str) or not aid or aid in checked or not isinstance(error, str) or not error
                or item.get("zero_game_inputs") is not True or item.get("primary_agent_confirmed") is not True
                or item.get("rejection_stage") != "before first transport call"
                or not isinstance(item.get("review_basis"), str) or not item["review_basis"].strip()):
            raise ValueError("pre-dispatch rejection lacks an explicit primary-agent zero-transport classification")
        related = [entry for entry in journal if entry.get("action_id") == aid
                   and all(entry.get(key) == value for key, value in identity.items())]
        requests = [entry for entry in related if entry.get("phase") == "before"]
        failures = [entry for entry in related if entry.get("phase") == "error" and entry.get("error") == error]
        forbidden = {"dispatch_result", "button_down_dispatched", "button_release_cleanup", "button_release_cleanup_failed", "after"}
        if (len(requests) != 1 or not failures or any(entry.get("phase") in forbidden for entry in related)
                or any(timestamp(entry.get("utc")) < timestamp(requests[0].get("utc")) for entry in failures)):
            raise ValueError("pre-dispatch classification conflicts with exact-target request/error/delivery receipts: " + aid)
        evidence = item.get("evidence", [])
        if not isinstance(evidence, list):
            raise ValueError("pre-dispatch evidence must be a local-path list")
        for value in evidence:
            local(root, value)
        checked[aid] = dict(item, validation="Primary-agent transport-stage review retained; exact-target error and absence of delivery/cleanup receipts checked, not inferred gameplay acceptance.")
    return checked


def validate_publication_error(root, receipt):
    """One reviewed publication failure contract; native finalization stays separate."""
    error = receipt.get("wrapper_publication_error")
    if (receipt.get("status") != "error" or receipt.get("wrapper_failure_kind") != "state_publication"
            or receipt.get("native_finalization_status") != "stopped" or receipt.get("error") != error
            or not isinstance(error, str) or not error.startswith("WGC wrapper startup/error stop: [WinError 5] Access is denied:")
            or f"VideoState_{receipt.get('hwnd')}_{receipt.get('expected_pid')}.tmp" not in error
            or f"VideoState_{receipt.get('hwnd')}_{receipt.get('expected_pid')}.json" not in error):
        raise ValueError("WGC wrapper error is not the reviewed state-publication failure")
    repair = receipt.get("state_publication_repair")
    if not isinstance(repair, dict) or repair.get("status") != "repaired_wrapper_after_publication_failure":
        raise ValueError("WGC publication error lacks the retained repair provenance")
    retained = {}
    for key in ("original_wrapper_snapshot", "publication_failure_proof", "original_shared_state_snapshot", "worker_log_snapshot"):
        reference = receipt.get(key) if key in ("original_wrapper_snapshot", "publication_failure_proof") else repair.get(key)
        if key in ("original_wrapper_snapshot", "publication_failure_proof") and reference != repair.get(key):
            raise ValueError("WGC publication proof references differ between wrapper and repair")
        if reference is None and key not in ("original_wrapper_snapshot", "publication_failure_proof"):
            continue
        if not isinstance(reference, dict):
            raise ValueError("WGC publication proof reference is malformed: " + key)
        path = local(root, reference.get("path"))
        if digest(path) != reference.get("sha256") or path.stat().st_size != reference.get("bytes"):
            raise ValueError("WGC publication proof hash/bytes differs: " + key)
        retained[key] = dict(reference, file=str(path.relative_to(root)))
    original = json.loads(local(root, retained["original_wrapper_snapshot"]["file"]).read_text(encoding="utf-8-sig"))
    if not isinstance(original, dict) or original.get("status") != "recording" or original.get("frames_reported") is not True:
        raise ValueError("WGC original wrapper is not the retained active snapshot")
    for key in ("session", "recording_backend", "hwnd", "expected_pid", "expected_title", "expected_process_start_utc",
                "file", "timing_sidecar", "client_size", "verified_client_crop", "helper_assembly_sha256", "sampling_started_utc"):
        if original.get(key) != receipt.get(key):
            raise ValueError("WGC original wrapper identity/source differs from repaired wrapper: " + key)
    count = original.get("sampled_frames")
    if type(count) is not int or not 0 < count <= receipt.get("sampled_frames", 0):
        raise ValueError("WGC original snapshot count exceeds or invalidates the final count")
    proof = local(root, retained["publication_failure_proof"]["file"]).read_text(encoding="utf-8-sig").strip()
    if proof != error:
        raise ValueError("WGC retained publication proof does not contain the exact wrapper error")
    start, end = timestamp(receipt.get("sampling_started_utc")), timestamp(receipt.get("ended_utc"))
    if (timestamp(repair.get("repaired_utc")) < end
            or not start <= timestamp(repair.get("stop_request_file_modified_utc")) <= end):
        raise ValueError("WGC publication repair/stop chronology is inconsistent")
    return dict(wrapper_status="error", native_finalization_status="stopped", failure_kind="state_publication",
                error=error, old_snapshot_frames=count, final_frames=receipt["sampled_frames"], proofs=retained,
                qualification="Retained wrapper publication error and immutable earlier snapshot; native successful finalization does not erase the wrapper error, gaps or pixel-freshness limits.")


def validate_qpc_age_review(root, receipt, native_file, ready_file, movie, timing_path, timing_rows, metadata):
    """Bind an explicit offline review to a retained prefix; no live gate changes."""
    if not isinstance(metadata, dict):
        raise ValueError("WGC age interruption requires explicit reviewed metadata")
    review_file = local(root, metadata.get("file"))
    if digest(review_file) != metadata.get("sha256"):
        raise ValueError("WGC age interruption review hash differs")
    review = json.loads(review_file.read_text(encoding="utf-8-sig"))
    parsed = parse_wgc_qpc_age_error(receipt.get("error"))
    if (not isinstance(review, dict) or not parsed or review.get("schema_version") != 1
            or review.get("status") != "ROOT_REVIEWED_INTERRUPTED_SOURCE_NOT_STOPPED"
            or review.get("session") != receipt.get("session")
            or review.get("wrapper_status_preserved") != "error" or review.get("native_status_preserved") != "failed"
            or review.get("runtime_input_or_capture_guard_changed") is not False):
        raise ValueError("WGC age interruption review status/session/error differs")
    guard = review.get("guard_source", {})
    source = metadata.get("guard_source_snapshot", {})
    if (guard.get("file") != "Verification/Tools/MatchVillains237/WindowCapture/Program.cs"
            or guard.get("maximum_age_seconds") != 2 or guard.get("minimum_age_seconds") != -.1
            or not isinstance(source, dict) or source.get("sha256") != guard.get("sha256")
            or digest(local(root, source.get("file"))) != guard.get("sha256")):
        raise ValueError("WGC age interruption lacks the exact reviewed guard-source snapshot")
    for key, value in parsed.items():
        other = review.get("error_values", {}).get(key)
        if (isinstance(other, bool) or not isinstance(other, (int, float))
                or not math.isfinite(other) or not math.isclose(other, value, rel_tol=0, abs_tol=1e-7)):
            raise ValueError("WGC age interruption parsed error differs from review: " + key)
    qpcs = [float(row["wgc_qpc_seconds"]) for row in timing_rows]
    ages = [float(row["wgc_age_seconds"]) for row in timing_rows]
    if (not qpcs or not all(math.isfinite(x) and x > 0 for x in qpcs)
            or any(b <= a for a, b in zip(qpcs, qpcs[1:]))
            or not all(math.isfinite(x) and -.1 <= x <= 2 for x in ages)
            or not parsed["previous_qpc"] >= qpcs[-1] >= parsed["session_start_qpc"]
            or any(math.isclose(x, parsed["current_qpc"], rel_tol=0, abs_tol=1e-9) for x in qpcs)):
        raise ValueError("WGC age interruption does not retain only valid pre-rejection rows")
    stated = review.get("retained_rows", {})
    if (stated.get("count") != len(qpcs)
            or any(stated.get(key) is not True for key in ("all_ages_inside_original_gate", "qpcs_strictly_advance", "rejected_qpc_not_in_csv"))):
        raise ValueError("WGC age interruption reviewed retained-row count/flags differ")
    for key, actual in (("minimum_age_seconds", min(ages)), ("maximum_age_seconds", max(ages)), ("last_qpc", qpcs[-1])):
        value = stated.get(key)
        if (isinstance(value, bool) or not isinstance(value, (int, float))
                or not math.isfinite(value) or not math.isclose(value, actual, rel_tol=0, abs_tol=1e-7)):
            raise ValueError("WGC age interruption reviewed row statistic differs: " + key)
    wrapper = local(root, "Windows/VideoSession_" + receipt["session"] + ".json")
    expected = {path.resolve() for path in (movie, timing_path, native_file, ready_file, wrapper)}
    proofs = review.get("proofs")
    if not isinstance(proofs, list) or len(proofs) != 5:
        raise ValueError("WGC age interruption requires five exact source-proof bindings")
    seen = set()
    for proof in proofs:
        if not isinstance(proof, dict):
            raise ValueError("WGC age interruption proof is malformed")
        path = local(root, proof.get("file"))
        if path in seen or path not in expected or digest(path) != proof.get("sha256"):
            raise ValueError("WGC age interruption source proof differs or duplicates")
        seen.add(path)
    if seen != expected:
        raise ValueError("WGC age interruption source proof membership differs")
    return dict(review=str(review_file.relative_to(root)), review_sha256=metadata["sha256"],
                guard_source_snapshot=source, parsed_error=parsed, retained_rows=len(qpcs),
                qualification="Explicitly reviewed ERROR/FAILED interruption; rejected old frame is outside retained rows. No successful stop, uninterrupted footage or pixel-currency claim.")


def validate_wgc_native(root, receipt, movie, timing_path, timing_rows, *, native_path, ready_path,
                        native_sha256, ready_sha256, allow_resize_error=False, allow_publication_error=False,
                        qpc_age_review=None):
    """Check the explicit WGC native contract; QPC describes the host compositor."""
    native_file, ready_file = local(root, native_path), local(root, ready_path)
    if digest(native_file) != native_sha256 or digest(ready_file) != ready_sha256:
        raise ValueError("WGC native/ready receipt linkage hash differs")
    native = json.loads(native_file.read_text(encoding="utf-8-sig"))
    ready = json.loads(ready_file.read_text(encoding="utf-8-sig"))
    if not isinstance(native, dict) or not isinstance(ready, dict):
        raise ValueError("WGC native/ready receipts must be objects")
    retained_resize = (allow_resize_error and native.get("status") == "failed" and receipt.get("status") == "error"
                       and wgc_resize_error(native.get("error")) and native.get("error") == receipt.get("error"))
    retained_age = (qpc_age_review is not None and native.get("status") == "failed" and receipt.get("status") == "error"
                    and parse_wgc_qpc_age_error(native.get("error")) and native.get("error") == receipt.get("error"))
    if qpc_age_review is not None and not retained_age:
        raise ValueError("WGC age review cannot authorize another failure or a normal stop")
    normal_stop = (native.get("status") == "stopped" and native.get("error") == ""
                   and isinstance(native.get("stop_requested"), bool))
    publication = validate_publication_error(root, receipt) if allow_publication_error else None
    if publication and not normal_stop:
        raise ValueError("WGC publication-error exception requires a genuinely stopped native stream")
    expected_adapter_status = "error" if retained_resize or retained_age or publication else "stopped"
    if (native.get("schema_version") != 1 or native.get("recording_backend") != WGC_BACKEND
            or ready.get("recording_backend") != WGC_BACKEND or ready.get("status") != "recording"
            or not (normal_stop or retained_resize or retained_age) or type(native.get("ffmpeg_exit_code")) is not int
            or native.get("ffmpeg_exit_code") != 0 or native.get("forced_stop") is not False
            or not isinstance(native.get("stop_requested"), bool)
            or receipt.get("status") != expected_adapter_status
            or not publication and receipt.get("error") != native.get("error")):
        raise ValueError("WGC has no graceful finalized native/ready contract")
    for key in ("hwnd", "expected_pid", "expected_title", "expected_process_start_utc", "client_size",
                "sampling_started_utc"):
        if native.get(key) != receipt.get(key) or ready.get(key) != native.get(key):
            raise ValueError("WGC native/ready/adapter identity or sampling metadata differs: " + key)
    process_start = timestamp(native.get("expected_process_start_utc"))
    start, end = timestamp(native.get("sampling_started_utc")), timestamp(native.get("ended_utc"))
    if process_start > start or end < start or native.get("ended_utc") != receipt.get("ended_utc"):
        raise ValueError("WGC process/start/end timestamps are inconsistent")
    if not start <= timestamp(ready.get("ready_utc")) <= end:
        raise ValueError("WGC ready timestamp lies outside finalized sampling interval")
    for source in (native, ready):
        if local(root, source.get("output")) != movie or local(root, source.get("timing_sidecar")) != timing_path:
            raise ValueError("WGC native/ready output identity differs from adapter movie/CSV")
    if local(root, ready.get("receipt")) != native_file:
        raise ValueError("WGC ready receipt points at a different final native receipt")
    for key in ("sha256", "bytes", "sampled_frames", "nominal_fps"):
        if native.get(key) != receipt.get(key):
            raise ValueError("WGC native/adapter final metadata differs: " + key)
    if native.get("timing_sha256") != receipt.get("timing_sidecar_sha256"):
        raise ValueError("WGC native timing hash differs from adapter")
    frames = native.get("sampled_frames")
    ready_frames = ready.get("sampled_frames")
    if (not isinstance(frames, int) or isinstance(frames, bool) or frames <= 0 or len(timing_rows) != frames
            or not isinstance(ready_frames, int) or isinstance(ready_frames, bool) or not 0 < ready_frames <= frames):
        raise ValueError("WGC frame/ready/CSV counts are inconsistent")
    client = native.get("client_size")
    if (not isinstance(client, list) or len(client) != 2
            or not all(isinstance(value, int) and not isinstance(value, bool) and 0 < value <= 8192 for value in client)
            or [native.get("width"), native.get("height")] != client):
        raise ValueError("WGC client dimensions are invalid")
    crop = native.get("crop")
    names = ("X", "Y", "Width", "Height", "FrameWidth", "FrameHeight")
    if (not isinstance(crop, dict) or any(not isinstance(crop.get(key), int) or isinstance(crop[key], bool) for key in names)
            or min(crop["X"], crop["Y"]) < 0 or min(crop["FrameWidth"], crop["FrameHeight"]) <= 0
            or [crop["Width"], crop["Height"]] != client
            or crop["X"]+crop["Width"] > crop["FrameWidth"] or crop["Y"]+crop["Height"] > crop["FrameHeight"]
            or ready.get("crop") != crop or receipt.get("crop") != crop):
        raise ValueError("WGC client crop is invalid or differs across receipts")
    assembly = native.get("helper_assembly_sha256")
    if (not isinstance(assembly, str) or not re.fullmatch(r"[0-9a-fA-F]{64}", assembly)
            or ready.get("helper_assembly_sha256") != assembly or receipt.get("helper_assembly_sha256") != assembly):
        raise ValueError("WGC helper assembly identity differs across receipts")
    if native.get("cursor_capture") is not False or native.get("input_focus_activation_calls") is not False:
        raise ValueError("WGC native isolation flags differ from the reviewed capture contract")
    qpcs = [float(row["wgc_qpc_seconds"]) for row in timing_rows]
    ages = [float(row["wgc_age_seconds"]) for row in timing_rows]
    if (not all(math.isfinite(value) and value > 0 for value in qpcs)
            or any(right <= left for left, right in zip(qpcs, qpcs[1:]))):
        raise ValueError("WGC compositor QPC values are nonfinite, duplicated or regress")
    if not all(math.isfinite(value) and -.1 <= value <= 2 for value in ages):
        raise ValueError("WGC frame age leaves the reviewed -0.1..2-second gate or is nonfinite")
    host_times = [timestamp(row["capture_end_utc"]) for row in timing_rows]
    if (any(not start <= value <= end for value in host_times)
            or any(right < left for left, right in zip(host_times, host_times[1:]))):
        raise ValueError("WGC host UTC samples leave the finalized interval or regress")
    age_interruption = (validate_qpc_age_review(root, receipt, native_file, ready_file, movie, timing_path, timing_rows, qpc_age_review)
                        if retained_age else None)
    return dict(native_receipt=str(native_file.relative_to(root)), native_receipt_sha256=native_sha256,
                ready_receipt=str(ready_file.relative_to(root)), ready_receipt_sha256=ready_sha256,
                expected_process_start_utc=native["expected_process_start_utc"], client_size=client, crop=crop,
                helper_assembly_sha256=assembly, qpc_rows=len(qpcs), max_age_seconds=max(ages),
                native_status=native["status"], stop_requested=native.get("stop_requested"),
                retained_resize_error=bool(retained_resize), state_publication_error=publication,
                qpc_age_interruption=age_interruption,
                qualification="Advancing Windows compositor QPC/readback samples, not Android presentation timestamps or independently certified pixel freshness.")


def inspect_level(root, row, journal, attempt=None, *, allow_no_input=False,
                  allow_resize_error=False, allow_publication_error=False, associate_proofs=True,
                  qpc_age_review=None):
    if isinstance(attempt, dict) and ("recording_parts" in attempt or "recording_gaps" in attempt):
        return inspect_multipart_level(root, row, journal, attempt)
    result = dict(level=int(row["level"]), registry_status=row.get("status"),
                  artifact_checks_pass=False, errors=[], uncertainties=[])
    errors, uncertainties = result["errors"], result["uncertainties"]
    try:
        opening = local(root, row.get("opening_capture"))
        completion = local(root, row.get("completion_evidence"))
        result["opening"] = dict(file=str(opening.relative_to(root)), sha256=digest(opening))
        result["completion"] = dict(file=str(completion.relative_to(root)), sha256=digest(completion))
        sid = row.get("session", "").strip()
        if not SESSION.fullmatch(sid):
            raise ValueError("expected one explicit recording session identifier")
        receipt_path = local(root, f"Windows/VideoSession_{sid}.json")
        receipt = json.loads(receipt_path.read_text(encoding="utf-8-sig"))
        if not isinstance(receipt, dict):
            raise ValueError("recording final receipt must be an object")
        backend = receipt.get("recording_backend")
        retained_resize = (allow_resize_error and receipt.get("status") == "error" and
                           ((backend == PRINTWINDOW_BACKEND and receipt.get("error") == RESIZE_ERROR)
                            or (backend == WGC_BACKEND and wgc_resize_error(receipt.get("error")))))
        retained_publication = (allow_publication_error and backend == WGC_BACKEND and receipt.get("status") == "error"
                                and receipt.get("wrapper_failure_kind") == "state_publication")
        retained_age = (qpc_age_review is not None and backend == WGC_BACKEND and receipt.get("status") == "error"
                        and parse_wgc_qpc_age_error(receipt.get("error")))
        if (receipt.get("session") != sid or receipt.get("status") != "stopped" and not (retained_resize or retained_publication or retained_age)
                or type(receipt.get("ffmpeg_exit_code")) is not int or receipt.get("ffmpeg_exit_code") != 0):
            raise ValueError("recording has no matching successful final receipt")
        if backend not in (PRINTWINDOW_BACKEND, WGC_BACKEND):
            raise ValueError("recording is not the validated gameplay capture backend")
        movie = local(root, "Windows/" + receipt.get("file", ""))
        linked_movie = local(root, row.get("video_links"))
        if movie != linked_movie or movie.name != sid + ".mkv":
            raise ValueError("registry movie differs from the finalized session movie")
        actual = digest(movie)
        if movie.stat().st_size != receipt.get("bytes") or actual != receipt.get("sha256"):
            raise ValueError("movie size/hash differs from the final receipt")
        frames = receipt.get("sampled_frames")
        if not isinstance(frames, int) or isinstance(frames, bool) or frames <= 0 or receipt.get("frames_reported") is not True:
            raise ValueError("receipt does not establish nonempty encoded frame progress")
        result["recording"] = dict(session=sid, file=str(movie.relative_to(root)), sha256=actual,
                                   bytes=movie.stat().st_size, sampled_frames=frames,
                                   late_capture_intervals=receipt.get("late_capture_intervals"),
                                   status=receipt.get("status"), ffmpeg_exit_code=receipt.get("ffmpeg_exit_code"),
                                   recording_backend=backend)
        if retained_resize:
            result["recording"]["error"] = receipt["error"]
            uncertainties.append("Retained finalized resize-error part; capture was interrupted, not successfully stopped or continuous.")
        if retained_publication:
            result["recording"]["error"] = receipt.get("error")
            uncertainties.append("Retained wrapper publication ERROR; genuinely stopped native artifacts and linked earlier snapshot/proof are checked separately, not promoted to a successful wrapper stop.")
        if retained_age:
            result["recording"]["error"] = receipt.get("error")
            uncertainties.append("Retained reviewed QPC-age ERROR/FAILED interruption; unchanged guards exclude the rejected old frame, not a successful or uninterrupted stop.")
        timing = receipt.get("timing_sidecar")
        if timing:
            timing_path = local(root, "Windows/" + timing)
            if digest(timing_path) != receipt.get("timing_sidecar_sha256"):
                raise ValueError("host timing CSV hash differs from final receipt")
            with timing_path.open(encoding="utf-8-sig", newline="") as stream:
                timing_rows = list(csv.DictReader(stream))
            if len(timing_rows) != frames or len(timing_rows) != receipt.get("timing_sidecar_rows"):
                raise ValueError("host timing row count differs from final receipt")
            if any(int(item["sample_index"]) != index for index, item in enumerate(timing_rows)):
                raise ValueError("host timing sample indices are not consecutive")
            ends = [float(item["capture_end_monotonic"]) for item in timing_rows]
            if not all(math.isfinite(value) for value in ends) or any(right < left for left, right in zip(ends, ends[1:])):
                raise ValueError("host capture completion timestamps move backward")
            result["recording"]["timing_csv"] = str(timing_path.relative_to(root))
        else:
            uncertainties.append("Legacy recording has no per-frame host timing CSV; encoded time cannot be equated to action UTC.")
        if backend == WGC_BACKEND:
            if (not timing or receipt.get("capture_backend") != "wgc" or receipt.get("forced_owned_process_stop") is not False
                    or receipt.get("native_ready_receipt") != f"WGCReady_{sid}.json"
                    or receipt.get("native_final_receipt") != f"WGCNativeSession_{sid}.json"):
                raise ValueError("WGC adapter lacks the explicit canonical native/ready contract")
            required_columns = {"sample_index", "capture_start_monotonic", "capture_end_monotonic", "capture_end_utc",
                "capture_start_elapsed_seconds", "capture_end_elapsed_seconds", "pipe_written_elapsed_seconds",
                "encoded_time_seconds", "wgc_qpc_seconds", "wgc_age_seconds"}
            if not timing_rows or not required_columns.issubset(timing_rows[0]):
                raise ValueError("WGC timing CSV lacks the explicit host/QPC columns")
            native_projection = dict(receipt, crop=receipt.get("verified_client_crop"))
            result["recording"]["wgc_native"] = validate_wgc_native(root, native_projection, movie, timing_path, timing_rows,
                native_path="Windows/" + receipt["native_final_receipt"], ready_path="Windows/" + receipt["native_ready_receipt"],
                native_sha256=receipt.get("native_final_receipt_sha256"), ready_sha256=receipt.get("native_ready_sha256"),
                allow_resize_error=bool(retained_resize), allow_publication_error=bool(retained_publication),
                qpc_age_review=qpc_age_review if retained_age else None)
            uncertainties.append(result["recording"]["wgc_native"]["qualification"])
        if receipt.get("content_quality"):
            result["recording"]["content_quality"] = receipt["content_quality"]
            uncertainties.append("Receipt content qualification retained: " + str(receipt["content_quality"]))
        start = timestamp(receipt["sampling_started_utc"])
        end = timestamp(receipt["ended_utc"])
        if end < start:
            raise ValueError("recording receipt ends before sampling starts")
        identity = tuple(receipt.get(key) for key in ("hwnd", "expected_pid", "expected_title"))
        if (not all(isinstance(value, int) and not isinstance(value, bool) and value > 0 for value in identity[:2])
                or not isinstance(identity[2], str) or not identity[2]):
            raise ValueError("recording target identity is missing or invalid")
        result["target"] = dict(zip(("hwnd", "expected_pid", "expected_title"), identity))
        result["interval"] = dict(start_utc=receipt["sampling_started_utc"], end_utc=receipt["ended_utc"])
        relevant = []
        for entry in journal:
            if tuple(entry.get(key) for key in ("hwnd", "expected_pid", "expected_title")) != identity:
                continue
            try:
                when = timestamp(entry.get("utc", ""))
            except (ValueError, TypeError):
                continue
            if start <= when <= end:
                relevant.append(entry)
        requests = [entry for entry in relevant if entry.get("phase") == "before" and entry.get("action_id")]
        unknown = []
        for request in requests:
            aid = request["action_id"]
            related = [entry for entry in journal if entry.get("action_id") == aid and
                       tuple(entry.get(key) for key in ("hwnd", "expected_pid", "expected_title")) == identity]
            phases = {entry.get("phase") for entry in related}
            if "dispatch_result" not in phases and "error" not in phases:
                unknown.append(aid)
        result["journal"] = dict(input_requests=len(requests), unknown_dispatch_action_ids=unknown,
                                  snapshot_note="Input delivery records require visual outcome review.")
        if not requests and not allow_no_input:
            errors.append("No matching input request appears inside finalized recording interval")
        elif not requests:
            uncertainties.append("No input requests in this diagnostic capture part; it does not establish gameplay activity.")
        if unknown:
            uncertainties.append("Some input requests have no dispatch/error result; retain as unknown rather than accepted moves.")
        for name in (("opening", "completion") if associate_proofs else ()):
            proof_hash = result[name]["sha256"]
            matching = [entry for entry in relevant if entry.get("phase") == "capture" and entry.get("sha256") == proof_hash]
            if not matching:
                uncertainties.append(name + " PNG has no identical hashed capture inside the recording interval; visual/video reconciliation remains manual.")
        uncertainties.append("Artifact integrity does not verify the visible level, goal check, wallet, frame freshness, continuous coverage, native frame timing or representative human difficulty.")
        result["artifact_checks_pass"] = not errors
    except (OSError, ValueError, TypeError, KeyError, json.JSONDecodeError) as error:
        errors.append(str(error))
    return result


def inspect_multipart_level(root, row, journal, attempt):
    """Validate closed pieces and explicit gaps without certifying visual freshness."""
    result = dict(level=int(row["level"]), registry_status=row.get("status"),
                  artifact_checks_pass=False, errors=[], uncertainties=[], recording_parts=[], recording_gaps=[])
    errors, uncertainties = result["errors"], result["uncertainties"]
    try:
        parts, gaps = attempt.get("recording_parts"), attempt.get("recording_gaps", [])
        if not isinstance(parts, list) or not parts or not all(isinstance(part, dict) for part in parts):
            raise ValueError("recording_parts must contain explicit part records")
        if not isinstance(gaps, list) or not all(isinstance(gap, dict) for gap in gaps):
            raise ValueError("recording_gaps must be an explicit list")
        if attempt.get("attempt") != int(row.get("attempts", attempt.get("attempt", 1))):
            raise ValueError("multipart final attempt differs from registry attempt count")
        final = attempt.get("recording", {})
        if (not isinstance(final, dict) or final.get("session") != row.get("session")
                or parts[-1].get("session") != row.get("session")):
            raise ValueError("multipart final session differs from registry or last part")
        if local(root, final.get("file")) != local(root, parts[-1].get("file")):
            raise ValueError("multipart primary recording differs from last part")
        for key in ("status", "sha256", "bytes", "sampled_frames", "timing_sidecar_sha256", "timing_sidecar_rows",
                    "ffmpeg_exit_code", "sampling_started_utc", "ended_utc", "error", "client_size"):
            if key in final and final[key] != parts[-1].get(key):
                raise ValueError("multipart primary recording metadata differs from last part: " + key)
        if local(root, row.get("video_links")) != local(root, parts[-1].get("file")):
            raise ValueError("registry movie differs from multipart final part")
        for name, key in (("opening", "opening_capture"), ("completion", "completion_evidence")):
            proof = local(root, row.get(key))
            result[name] = dict(file=str(proof.relative_to(root)), sha256=digest(proof))
        intervals, seen, identity = [], set(), None
        for number, part in enumerate(parts, 1):
            sid = part.get("session", "")
            if sid in seen:
                raise ValueError("recording part session is duplicated")
            seen.add(sid)
            projection = dict(row, session=sid, video_links=part.get("file"))
            checked = inspect_level(root, projection, journal, allow_no_input=True,
                                    allow_resize_error=part.get("status") == "error" and
                                        (part.get("error") == RESIZE_ERROR or wgc_resize_error(part.get("error"))),
                                    allow_publication_error=part.get("status") == "error" and part.get("wrapper_failure_kind") == "state_publication",
                                    qpc_age_review=part.get("qpc_age_review") if part.get("status") == "error" else None,
                                    associate_proofs=False)
            checked["part"] = number
            if part.get("content_quality"):
                checked["content_quality"] = part["content_quality"]
                uncertainties.append(f"Part {number} content qualification retained: {part['content_quality']}")
            result["recording_parts"].append(checked)
            uncertainties.extend(f"Part {number}: {value}" for value in checked["uncertainties"])
            if checked["errors"]:
                errors.extend(f"Part {number}: {value}" for value in checked["errors"])
                continue
            receipt_path = local(root, f"Windows/VideoSession_{sid}.json")
            receipt = json.loads(receipt_path.read_text(encoding="utf-8-sig"))
            for key in ("status", "sha256", "bytes", "sampled_frames", "timing_sidecar_sha256", "timing_sidecar_rows",
                        "ffmpeg_exit_code", "sampling_started_utc", "ended_utc", "error", "client_size"):
                if key in part and part[key] != receipt.get(key):
                    raise ValueError(f"Part {number} sidecar {key} differs from final receipt")
            if part.get("status") != receipt.get("status"):
                raise ValueError(f"Part {number} must explicitly retain its final receipt status")
            if not receipt.get("timing_sidecar"):
                raise ValueError(f"Part {number} lacks the required host timing CSV")
            current_identity = checked["target"]
            if identity is None:
                identity = current_identity
            if current_identity != identity:
                raise ValueError("recording parts have different target identities")
            start, end = (timestamp(checked["interval"][key]) for key in ("start_utc", "end_utc"))
            if intervals and start < intervals[-1][1]:
                raise ValueError("recording parts are out of order or overlap")
            intervals.append((start, end))
        if errors:
            return result
        derived_gaps = [(left[1], right[0]) for left, right in zip(intervals, intervals[1:]) if right[0] > left[1]]
        if len(gaps) != len(derived_gaps):
            raise ValueError("declared recording gap count differs from derived part boundaries")
        relevant = []
        for entry in journal:
            if any(entry.get(key) != value for key, value in identity.items()):
                continue
            try:
                when = timestamp(entry.get("utc", ""))
            except (ValueError, TypeError):
                continue
            if intervals[0][0] <= when <= intervals[-1][1]:
                relevant.append((when, entry))
        requests = [(when, entry) for when, entry in relevant if entry.get("phase") == "before" and entry.get("action_id")]
        rejected = checked_pre_dispatch_rejections(root, attempt, journal, identity)
        result["pre_dispatch_rejections"] = list(rejected.values())
        if rejected:
            uncertainties.append("Explicit primary-agent pre-transport classifications exclude zero-delivery requests from game-input gap counts; raw requests remain counted and linked.")
        declared_ids = set()
        for key in ("input_request_ids", "move_request_ids"):
            values = attempt.get(key, [])
            if not isinstance(values, list) or not all(isinstance(value, str) and value for value in values):
                raise ValueError(key + " must contain explicit action identifier strings")
            declared_ids.update(values)
        reviewed_actions = attempt.get("reviewed_actions", [])
        if isinstance(reviewed_actions, list):
            declared_ids.update(action["action_id"] for action in reviewed_actions
                                if isinstance(action, dict) and isinstance(action.get("action_id"), str))
        for aid in sorted(declared_ids):
            matching = [entry for entry in journal if entry.get("phase") == "before" and entry.get("action_id") == aid
                        and all(entry.get(key) == value for key, value in identity.items())]
            if not matching or (aid not in rejected and any(not any(start <= timestamp(entry.get("utc")) <= end for start, end in intervals)
                                                            for entry in matching)):
                errors.append("Declared input has no exact-identity request inside a recording part: " + aid)
        uncovered = [entry["action_id"] for when, entry in requests if entry["action_id"] not in rejected
                     and not any(start <= when <= end for start, end in intervals)]
        if uncovered:
            errors.append("Logged input requests fall outside all recording parts: " + ", ".join(uncovered))
        if not any(entry["action_id"] not in rejected for _, entry in requests):
            errors.append("No matching input request appears in the multipart attempt")
        for index, (gap, (start, end)) in enumerate(zip(gaps, derived_gaps), 1):
            if timestamp(gap.get("start_utc", "")) != start or timestamp(gap.get("end_utc", "")) != end:
                raise ValueError(f"Gap {index} boundaries differ from exact adjacent part end/start")
            seconds = (end-start).total_seconds()
            stated_seconds = gap.get("seconds")
            if (not isinstance(stated_seconds, (int, float)) or isinstance(stated_seconds, bool)
                    or not math.isfinite(stated_seconds) or abs(stated_seconds-seconds) > .000001):
                raise ValueError(f"Gap {index} duration differs from exact part boundaries")
            raw_requests = sum(start < when < end for when, _ in requests)
            stated_requests = gap.get("logged_input_requests", 0)
            if type(stated_requests) is not int or stated_requests != raw_requests:
                raise ValueError(f"Gap {index} logged request count differs from action journal")
            actual = sum(start < when < end and entry["action_id"] not in rejected for when, entry in requests)
            stated = gap.get("logged_game_inputs")
            if not isinstance(stated, int) or isinstance(stated, bool) or stated != actual:
                raise ValueError(f"Gap {index} zero-input claim differs from action journal")
            if actual:
                errors.append(f"Gap {index} contains {actual} logged input requests")
            result["recording_gaps"].append(dict(gap, actual_logged_game_inputs=actual, actual_logged_input_requests=raw_requests,
                                                   validation="Exact finalized boundaries and journal snapshot checked"))
            uncertainties.append(f"Video gap {index}: {seconds:g} seconds; idle animation/content is unrecorded even with zero logged inputs.")
        result["target"] = identity
        result["recording"] = result["recording_parts"][-1]["recording"]
        result["interval"] = dict(start_utc=parts[0]["sampling_started_utc"], end_utc=parts[-1]["ended_utc"])
        unknown = sorted({aid for part in result["recording_parts"] for aid in part["journal"]["unknown_dispatch_action_ids"]})
        result["journal"] = dict(input_requests=len(requests), pre_dispatch_rejection_count=sum(entry["action_id"] in rejected for _, entry in requests),
                                  potentially_delivered_requests=sum(entry["action_id"] not in rejected for _, entry in requests),
                                  unknown_dispatch_action_ids=unknown,
                                  snapshot_note="Interval membership and delivery receipts do not certify accepted gameplay.")
        for name in ("opening", "completion"):
            if not any(entry.get("phase") == "capture" and entry.get("sha256") == result[name]["sha256"]
                       and any(start <= when <= end for start, end in intervals) for when, entry in relevant):
                uncertainties.append(name + " PNG has no identical hashed capture inside any part; visual/video reconciliation remains manual.")
        uncertainties.append("Multipart artifacts retain interruptions and any stale-frame qualifications; passing integrity does not establish reliable continuous visual coverage or a visible victory.")
        result["artifact_checks_pass"] = not errors
    except (OSError, ValueError, TypeError, KeyError, AttributeError, json.JSONDecodeError) as error:
        errors.append(str(error))
    return result


def audit(root):
    root = root.resolve()
    registry = root / "Levels.csv"
    snapshot = registry.read_bytes()
    rows = list(csv.DictReader(io.StringIO(snapshot.decode("utf-8-sig"))))
    errors, by_level = [], {}
    for index, row in enumerate(rows, 2):
        try:
            number = int(row.get("level", ""))
            if not 1 <= number <= 100:
                raise ValueError("level is outside 1–100")
            if number in by_level:
                errors.append(f"Duplicate level {number}; registry is ambiguous")
            by_level[number] = row
        except (ValueError, TypeError) as error:
            errors.append(f"Registry line {index}: {error}")
    missing = sorted(set(range(1, 101))-by_level.keys())
    if missing:
        errors.append("Registry lacks levels: " + ",".join(map(str, missing)))
    journal, journal_issues = read_journal(root)
    completed = [row for number, row in sorted(by_level.items()) if row.get("status", "").strip().lower() == "completed"]
    observed, observed_errors, sidecar_hash = read_observed(root)
    checks = [inspect_level(root, row, journal, observed.get(int(row["level"]))) for row in completed]
    previous, previous_errors, _ = inspect_prior_attempts(root, completed, journal,
        observed=observed, observed_errors=observed_errors, sidecar_hash=sidecar_hash)
    passed = not errors and not previous_errors and all(item["artifact_checks_pass"] for item in checks+previous)
    return dict(schema_version=3, audited_utc=dt.datetime.now(dt.timezone.utc).isoformat(),
                scope="Retained artifact reconciliation only; manual Levels.csv remains the completion authority.",
                registry_sha256=hashlib.sha256(snapshot).hexdigest(), requested_levels=100,
                registry_completed_count=len(completed),
                completed_with_passing_artifact_checks=sum(item["artifact_checks_pass"] for item in checks),
                sidecar_sha256=sidecar_hash, prior_attempts=previous, prior_attempt_errors=previous_errors,
                prior_attempt_count=len(previous),
                prior_attempts_with_passing_artifact_checks=sum(item["artifact_checks_pass"] for item in previous),
                registry_errors=errors, journal_snapshot_issues=journal_issues, levels=checks,
                passed=passed,
                campaign_finished_asserted=passed and len(completed) == 100)


def read_observed(root):
    path=root/"ObservedLevels.json"
    by_level={}
    sidecar_hash=None
    issues=[]
    if path.exists():
        try:
            snapshot=path.read_bytes()
            sidecar_hash=hashlib.sha256(snapshot).hexdigest()
            sidecar=json.loads(snapshot.decode("utf-8-sig"))
            for item in sidecar["levels"]:
                number=int(item["level"])
                if number in by_level:
                    raise ValueError("duplicate level in observed sidecar")
                by_level[number]=item
        except (OSError,ValueError,TypeError,KeyError) as error:
            issues.append("Observed sidecar: "+str(error))
    return by_level, issues, sidecar_hash


def inspect_prior_attempts(root, completed, journal, *, observed=None, observed_errors=None, sidecar_hash=None):
    """Check retained earlier attempts without promoting a loss to a level clear."""
    if observed is None:
        by_level, issues, sidecar_hash = read_observed(root)
    else:
        by_level, issues = observed, list(observed_errors or [])
    checks=[]
    for row in completed:
        level=int(row["level"])
        try:
            count=int(row.get("attempts","1"))
            if count<1:
                raise ValueError("attempt count must be positive")
            item=by_level.get(level,{})
            prior=item.get("prior_attempts",[])
            if not isinstance(prior,list) or len(prior)!=count-1:
                raise ValueError("prior_attempts count differs from registry total minus the final attempt")
            if count==1:
                continue
            if item.get("attempt")!=count or item.get("recording",{}).get("session")!=row.get("session"):
                raise ValueError("sidecar final attempt/session differs from registry")
            if sorted(attempt.get("attempt",0) for attempt in prior)!=list(range(1,count)):
                raise ValueError("prior attempt numbers must be unique and consecutive")
            for attempt in prior:
                result=attempt.get("outcome",{})
                proof=result.get("evidence",[])
                if not isinstance(result.get("result"),str) or not result["result"].strip():
                    raise ValueError("prior attempt has no reviewed outcome label")
                if isinstance(proof,str):
                    proof=[proof]
                if not isinstance(proof,list) or not proof:
                    raise ValueError("prior attempt has no retained outcome evidence")
                # Check every supplied outcome path, not only the selected last proof.
                for evidence in proof:
                    local(root,evidence)
                projection=dict(level=level,status=attempt.get("status"),
                    attempts=attempt.get("attempt"),
                    opening_capture=attempt.get("opening",{}).get("evidence"),
                    completion_evidence=proof[-1],
                    session=attempt.get("recording",{}).get("session",""),
                    video_links=attempt.get("recording",{}).get("file"))
                checked=inspect_level(root,projection,journal,attempt)
                checked.update(attempt=attempt["attempt"],outcome_label=result["result"],
                    role="Retained prior attempt; does not add a completed level")
                checks.append(checked)
        except (OSError,ValueError,TypeError,KeyError,AttributeError) as error:
            issues.append(f"Level{level} prior-attempt accounting: {error}")
    return checks,issues,sidecar_hash


def write_report(path, result):
    path.parent.mkdir(parents=True, exist_ok=True)
    fd, name = tempfile.mkstemp(prefix=path.name+".", dir=path.parent, suffix=".tmp")
    try:
        with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as stream:
            json.dump(result, stream, ensure_ascii=False, indent=2)
            stream.write("\n")
        os.replace(name, path)
    finally:
        if os.path.exists(name):
            os.unlink(name)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--evidence", type=Path, default=DEFAULT)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    result = audit(args.evidence)
    if args.output:
        write_report(args.output, result)
    print(json.dumps(dict(passed=result["passed"], registry_completed=result["registry_completed_count"],
                          artifact_checks_passed=result["completed_with_passing_artifact_checks"],
                          registry_errors=result["registry_errors"],
                          level_errors=[dict(level=row["level"], errors=row["errors"]) for row in result["levels"] if row["errors"]],
                          prior_attempt_count=result["prior_attempt_count"],
                          prior_attempt_errors=result["prior_attempt_errors"]+
                            [dict(level=row["level"],attempt=row["attempt"],errors=row["errors"]) for row in result["prior_attempts"] if row["errors"]],
                          output=str(args.output) if args.output else None)))
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
