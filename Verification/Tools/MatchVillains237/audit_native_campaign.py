"""Validate explicit native campaign ledgers against retained local evidence.

Offline only: no device, subprocess, network, decoder, pixel or audio operations.
Manual visual reviewers assert acceptance and wins; this audit checks bindings,
accounting and finalized native MP4 receipts. It never modifies input evidence or
the primary CSV/browser audit. CLI output is stdout unless --output is supplied;
an existing output file is never overwritten.
"""
from __future__ import annotations

import argparse
import datetime as dt
import hashlib
import json
from pathlib import Path
import re


ROOT = Path(__file__).resolve().parents[3]
DEFAULT_EVIDENCE = ROOT / "Verification/Evidence/MatchVillains237"
LEVEL_DIRECTORY = "ADBBlueStacks/NativeCampaign/Levels"
SCOPE = ("Offline retained-evidence/accounting audit; manual visual assertions are authoritative. "
         "Qualified observed counter transitions stay separate from accepted actions. "
         "No pixel-win inference, MP4 decoding, animation/timing, freshness, audio or device claim.")


def union_level_sets(*level_sets):
    """Union explicitly validated integer level sets; overlapping clears count once."""
    result = set()
    for levels in level_sets:
        for level in levels:
            if type(level) is not int or not 1 <= level <= 100:
                raise ValueError("Explicit level sets require integers from 1 through 100")
            result.add(level)
    return result


def require(condition, message):
    if not condition:
        raise ValueError(message)


def timestamp(value):
    require(isinstance(value, str) and bool(value), "Missing timestamp")
    parsed = dt.datetime.fromisoformat(value.replace("Z", "+00:00"))
    require(parsed.tzinfo is not None, "Timestamp has no timezone")
    return parsed


def reviewed(value):
    return (isinstance(value.get("reviewer"), str) and bool(value["reviewer"].strip())
            or isinstance(value.get("reviewers"), list) and bool(value["reviewers"])
            and all(isinstance(item, str) and item.strip() for item in value["reviewers"]))


def reviewed_progression_completion(outcome, level):
    """Explicit alternative when the win transition obscures a final HUD check.

    This checks assertion shape only. Callers must still bind every proof file,
    journal capture, counter chain, target and finalized source receipt.
    """
    proof_keys = ("win_frame_evidence", "moves_remaining_evidence", "counter_extraction_evidence")
    return (outcome.get("result") == "win" and outcome.get("all_goals_checked") is False
            and outcome.get("all_goals_completed") is True
            and outcome.get("completion_basis") == "reviewed_win_and_next_home_progression"
            and type(level) is int and type(outcome.get("home_level")) is int
            and outcome["home_level"] == level + 1
            and isinstance(outcome.get("goal_check_visibility_qualification"), str)
            and bool(outcome["goal_check_visibility_qualification"].strip())
            and all(isinstance(outcome.get(key), dict) and outcome[key].get("file")
                    and re.fullmatch(r"[a-f0-9]{64}", str(outcome[key].get("sha256", "")))
                    for key in proof_keys))


class NativeCampaignAudit:
    def __init__(self, evidence):
        self.evidence = Path(evidence).resolve()
        self._hashes = {}
        self._journals = {}
        self._journal_qualifications = []

    def local(self, value, relative_to=None):
        require(isinstance(value, (str, Path)) and bool(str(value)), "Missing evidence path")
        value = str(value).replace("\\", "/")
        require(not re.match(r"^[a-z]+://", value, re.I), "Remote evidence is forbidden")
        path = Path(value)
        if not path.is_absolute():
            path = (relative_to or self.evidence) / path
        path = path.resolve()
        require(path.is_relative_to(self.evidence), "Evidence path escapes research directory")
        require(path.is_file(), "Missing retained evidence: " + str(path))
        return path

    def digest(self, path):
        # Stream large MP4s once per unchanged local file during this audit.
        before = path.stat()
        key = path, before.st_size, before.st_mtime_ns
        if key not in self._hashes:
            with path.open("rb") as source:
                digest = hashlib.file_digest(source, "sha256").hexdigest()
            after = path.stat()
            require((before.st_size, before.st_mtime_ns) == (after.st_size, after.st_mtime_ns),
                    "Evidence changed while hashing: " + str(path))
            self._hashes[key] = digest
        return self._hashes[key]

    def reference(self, ref, relative_to=None):
        require(isinstance(ref, dict), "Evidence requires a file/SHA-256 reference")
        expected = ref.get("sha256")
        require(isinstance(expected, str) and re.fullmatch(r"[0-9a-fA-F]{64}", expected),
                "Missing/invalid evidence SHA-256")
        path = self.local(ref.get("file"), relative_to)
        require(self.digest(path) == expected.lower(), "Evidence SHA-256 mismatch: " + str(path))
        return path

    @staticmethod
    def read_json(path):
        value = json.loads(path.read_text(encoding="utf-8-sig"))
        require(isinstance(value, dict), "Expected JSON object: " + str(path))
        return value

    def journal(self, boot):
        if boot not in self._journals:
            path = self.local(boot / "Actions.jsonl")
            text = path.read_text(encoding="utf-8-sig")
            lines, rows = text.splitlines(), []
            for index, line in enumerate(lines):
                if not line.strip():
                    continue
                try:
                    rows.append(json.loads(line))
                except json.JSONDecodeError:
                    if index == len(lines) - 1 and not text.endswith("\n"):
                        self._journal_qualifications.append(
                            "Ignored a provisional trailing partial append in " + str(path.relative_to(self.evidence))
                            + "; completed action IDs still require all exact earlier records.")
                        break
                    raise
            require(all(isinstance(row, dict) for row in rows), "Invalid action journal row")
            self._journals[boot] = rows
        return self._journals[boot]

    @staticmethod
    def coherent(row, target):
        identity = row.get("bluestacks_target", row.get("target"))
        require(isinstance(identity, dict), "Missing native target identity")
        for key in ("serial", "boot_id", "host_pid"):
            require(identity.get(key) == target[key], "Native target mismatch: " + key)
        for key in ("host_creation_filetime", "host_image"):
            if key in target:
                require(identity.get(key) == target[key], "Native target mismatch: " + key)
        if "serial" in row:
            require(row["serial"] == target["serial"], "Native outer serial mismatch")

    def installed_package(self, value, target):
        proof = self.read_json(self.reference(value.get("installed_package_evidence")))
        self.coherent(proof, target)
        package = proof.get("package")
        if isinstance(package, dict):
            name, version = package.get("name"), package.get("version_code")
        else:
            name = package
            version = proof.get("version_code", proof.get("versionCode"))
            if isinstance(version, str):
                match = re.fullmatch(r"(\d+)(?:\s+.*)?", version)
                version = int(match[1]) if match else None
        metadata = proof.get("metadata_lines", [])
        require(isinstance(metadata, list), "Invalid scoped package metadata lines")
        versions = [int(match[1]) for line in metadata if isinstance(line, str)
                    and (match := re.fullmatch(r"\s*versionCode=(\d+)(?:\s+.*)?", line))]
        require(len(versions) <= 1 and (not versions or version is None or version == versions[0]),
                "Conflicting/ambiguous installed version metadata")
        if version is None and versions:
            version = versions[0]
        require(name == target["package"] and version == target["version_code"],
                "Installed package/version differs from ledger target")

    def epochs(self, value):
        """Explicit identity/package bindings; old single-epoch ledgers stay valid."""
        declared = value.get("target_epochs")
        require(declared is None or isinstance(declared, list) and bool(declared),
                "Target epochs require a nonempty explicit list")
        entries = declared if declared is not None else [value]
        contexts = {}
        for entry in entries:
            require(isinstance(entry, dict), "Invalid target epoch")
            target = entry.get("target")
            require(isinstance(target, dict) and all(target.get(key) for key in ("serial", "boot_id", "package"))
                    and type(target.get("host_pid")) is int and target["host_pid"] > 0
                    and type(target.get("version_code")) is int and target["version_code"] > 0
                    and re.fullmatch(r"[A-Za-z0-9_-]+", target["boot_id"]), "Invalid native target identity")
            epoch = entry.get("epoch_id", target["boot_id"])
            require(isinstance(epoch, str) and epoch and epoch not in contexts, "Missing/duplicate target epoch")
            require(not any(context["target"]["boot_id"] == target["boot_id"] for context in contexts.values()),
                    "Duplicate boot identity across target epochs")
            self.installed_package(entry, target)
            boot = self.evidence / "ADBBlueStacks" / ("Boot_" + target["boot_id"])
            contexts[epoch] = {"target": target, "boot": boot, "rows": self.journal(boot)}
        first = next(iter(contexts))
        require(value.get("target") == contexts[first]["target"], "Primary target must retain the first epoch identity")
        return contexts, first

    @staticmethod
    def context(item, contexts, default, field="target_epoch"):
        require(isinstance(item, dict), "Epoch-bound record requires an object")
        epoch = item.get(field)
        require(epoch is not None or len(contexts) == 1, "Every multi-epoch source/action/evidence needs an explicit epoch")
        epoch = epoch if epoch is not None else default
        require(isinstance(epoch, str) and epoch in contexts, "Unknown target epoch")
        return epoch, contexts[epoch]

    def prior_attempts(self, value):
        """Retain interrupted/lost attempts without resetting the winning chain."""
        retained, seen = [], set()
        entries = value.get("prior_attempts", [])
        require(isinstance(entries, list), "Invalid prior-attempt reference list")
        if entries:
            require(type(value.get("attempt_number")) is int and value["attempt_number"] > 1,
                    "Winning attempt number required when retaining prior attempts")
        for entry in entries:
            path = self.reference(entry)
            prior = self.read_json(path)
            number = prior.get("attempt_number")
            require(prior.get("schema_version") == 1 and prior.get("study_id") == value["study_id"]
                    and prior.get("level") == value["level"] and type(number) is int
                    and 1 <= number < value["attempt_number"] and number not in seen,
                    "Prior attempt identity/order differs")
            require(prior.get("status") in ("interrupted", "failed", "abandoned")
                    and prior.get("completion_eligible") is False,
                    "Prior attempt must remain explicitly ineligible for completion")
            require(isinstance(prior.get("target"), dict) and prior["target"].get("boot_id"),
                    "Prior attempt must retain its own target identity")
            seen.add(number)
            retained.append({"file": str(path.relative_to(self.evidence)), "sha256": self.digest(path),
                             "attempt_number": number, "status": prior["status"],
                             "boot_id": prior["target"]["boot_id"], "eligible_completed": False,
                             "scope": "Hash-pinned retained attempt; pending/error source history is not promoted to finalized coverage."})
        return retained

    def zero_input_source_history(self, item, context):
        """Retain an idle ERROR, including pending clips, without finalizing it."""
        require(isinstance(item, dict) and reviewed(item) and type(item.get("reviewed_input_dispatches")) is int
                and item["reviewed_input_dispatches"] == 0
                and isinstance(item.get("review_basis"), str) and item["review_basis"].strip(),
                "Zero-input source history needs an explicit reviewer/basis")
        boot, target, rows = context["boot"], context["target"], context["rows"]
        sid = item.get("session")
        require(isinstance(sid, str) and re.fullmatch(r"[A-Za-z0-9_-]+", sid), "Invalid history session")
        canonical = self.local(item.get("receipt"))
        require(canonical == self.local(boot / "VideoSessions" / (sid + ".json")), "History source is outside its epoch")
        snapshot = self.reference({"file": item.get("receipt_snapshot"), "sha256": item.get("receipt_sha256")})
        state = self.read_json(snapshot)
        self.coherent(state, target)
        if "adb_server_port" in state:
            require(item.get("adb_server_port") == state["adb_server_port"], "History ADB routing differs")
        require(state.get("session") == sid and state.get("status") == item.get("status") == "error"
                and state.get("error") and state["error"] == item.get("error"),
                "History must preserve its original ERROR")
        started, ended = timestamp(state.get("started_utc")), timestamp(state.get("ended_utc"))
        require(started <= ended and state.get("native_ready") is False, "History worker is not ended")
        issued = [row for row in rows if row.get("phase") == "before" and row.get("action") in ("tap", "swipe", "key")
                  and started <= timestamp(row.get("utc")) <= ended]
        require(not issued, "An issued input request exists inside zero-input source history")
        require(item.get("pending") == state.get("pending"), "History pending state differs from snapshot")
        if state.get("pending") is not None:
            require(item.get("provisional") is True and item.get("recovery_complete") is False,
                    "Unresolved history cannot be relabeled finalized/recovered")
        raw_segments, claimed = state.get("segments"), item.get("segments")
        require(isinstance(raw_segments, list) and isinstance(claimed, list) and len(raw_segments) == len(claimed),
                "History segment inventory differs")
        for raw, retained in zip(raw_segments, claimed):
            path = self.reference(raw, boot)
            require(path == self.reference(retained) and path.is_relative_to(boot / "Video")
                    and path.suffix.lower() == ".mp4", "History segment differs or leaves its epoch")
            require(path.stat().st_size == raw.get("bytes") == retained.get("bytes"), "History segment bytes differ")
            require(all(raw.get(key) == retained.get(key) for key in ("ended_utc", "recovered_after_error")),
                    "History recovery metadata differs")
        return {"session": sid, "status": "error", "receipt_snapshot": str(snapshot.relative_to(self.evidence)),
                "pending_unrecovered": state.get("pending") is not None, "reviewed_input_dispatches": 0,
                "eligible_action_source": False,
                "qualification": "Retained zero-input error history; no continuous-recording or finalization claim."}

    def capture(self, ref, rows, boot, target, aid=None, suffix=None):
        path = self.reference(ref)
        matches = [row for row in rows if row.get("phase") == "capture"
                   and (aid is None or row.get("action_id") == aid)
                   and (suffix is None or str(row.get("label", "")).endswith(suffix))
                   and self.local(row.get("file"), boot) == path]
        require(len(matches) == 1, "Expected one exact journal capture binding")
        row = matches[0]
        self.coherent(row, target)
        self.reference({"file": str(path), "sha256": row.get("sha256")})
        return path, timestamp(row.get("utc"))

    def session(self, item, boot, target):
        require(isinstance(item, dict), "Invalid video session")
        sid = item.get("session")
        require(isinstance(sid, str) and re.fullmatch(r"[A-Za-z0-9_-]+", sid), "Invalid session ID")
        status = item.get("status")
        require(status in ("stopped", "error") and not item.get("provisional"),
                "Active/provisional recording is excluded")
        canonical = self.local(item.get("receipt"))
        require(canonical == self.local(boot / "VideoSessions" / (sid + ".json")),
                "Session receipt is outside the declared native boot/session")
        retained = item.get("receipt_snapshot") if status == "error" else item.get("receipt")
        require(retained, "ERROR recording requires an immutable receipt snapshot")
        receipt = self.reference({"file": retained, "sha256": item.get("receipt_sha256")})
        state = self.read_json(receipt)
        require(state.get("session") == sid and state.get("status") == status,
                "Session receipt identity/status differs from ledger")
        self.coherent(state, target)
        if "adb_server_port" in state:
            require(item.get("adb_server_port") == state["adb_server_port"], "Video ADB routing differs from its receipt")
        require(state.get("pending") is None and state.get("native_ready") is False,
                "Recording/recovery receipt is not final")
        started, ended = timestamp(state.get("started_utc")), timestamp(state.get("ended_utc"))
        require(started <= ended, "Reversed recording timestamps")
        if status == "error":
            require(item.get("recovery_complete") is True, "ERROR recovery is incomplete")
            require(bool(state.get("error")) and item.get("error") == state["error"],
                    "Original recording ERROR must be preserved")
        actual, asserted = state.get("segments"), item.get("segments")
        require(isinstance(actual, list) and bool(actual) and isinstance(asserted, list)
                and len(actual) == len(asserted), "Final segment inventory differs/missing")
        files = set()
        for raw, claimed in zip(actual, asserted):
            require(isinstance(raw, dict) and isinstance(claimed, dict), "Invalid segment")
            path = self.reference(raw, boot)
            require(path.suffix.lower() == ".mp4" and path.is_relative_to(boot / "Video"),
                    "Expected a native MP4 under this boot's Video directory")
            require(path == self.reference(claimed) and path not in files,
                    "Segment path differs or is duplicated")
            for key in ("bytes", "ended_utc", "recovered_after_error"):
                require(key in raw and raw[key] == claimed.get(key), "Segment metadata differs: " + key)
            require(type(raw["bytes"]) is int and raw["bytes"] > 0
                    and path.stat().st_size == raw["bytes"], "Segment byte count differs")
            require(type(raw["recovered_after_error"]) is bool, "Missing segment recovery qualification")
            retrieved = timestamp(raw["ended_utc"])
            require(started <= retrieved and (retrieved <= ended or
                    status == "error" and raw["recovered_after_error"] is True),
                    "Segment retrieval timestamp outside final/recovered session")
            files.add(path)
        return {"session": sid, "status": status, "segments": files, "started": started, "ended": ended,
                "adb_server_port": state.get("adb_server_port"),
                "receipt": str(receipt.relative_to(self.evidence)),
                "recovered_segments": sum(segment["recovered_after_error"] for segment in actual),
                "canonical_changed_since_snapshot": receipt != canonical and self.digest(canonical) != self.digest(receipt)}

    def action(self, action, previous, rows, boot, target, sessions, excluded_ids, previous_time):
        require(isinstance(action, dict), "Invalid accepted action")
        aid = action.get("action_id")
        require(isinstance(aid, str) and bool(aid) and aid not in excluded_ids,
                "Blocked/preflight/no-dispatch request cannot be accepted")
        require(reviewed(action) and isinstance(action.get("acceptance_basis"), str)
                and bool(action["acceptance_basis"].strip()), "Explicit acceptance reviewer/basis required")
        for key in ("reviewed_input_dispatches", "reported_input_dispatches", "reported_gameplay_dispatches"):
            require(action.get(key) != 0, "No-dispatch request cannot be accepted")
        before, after = action.get("before"), action.get("after")
        require(isinstance(before, dict) and isinstance(after, dict), "Explicit before/after states required")
        require(all(type(state.get("moves")) is int and state["moves"] >= 0 for state in (before, after)),
                "Move counts require nonnegative integers")
        require(before["moves"] == previous["moves"]
                and all(previous[key] == val for key, val in before.items() if key in previous),
                "Accepted action breaks move/known-state chain")
        debit, credit = action.get("move_debit", 1), action.get("move_credit", 0)
        require(type(debit) is int and debit in (0, 1) and type(credit) is int and credit >= 0
                and before["moves"] + credit - after["moves"] == debit,
                "Accepted action has inconsistent move debit")
        if credit:
            require(debit == 0 and before["moves"] == 0 and action.get("credit_kind") == "coin_continue"
                    and type(action.get("cost_coins")) is int and action["cost_coins"] > 0
                    and isinstance(action.get("move_credit_reason"), str)
                    and bool(action["move_credit_reason"].strip()),
                    "Move credit requires an explicitly reviewed virtual coin continue")
        else:
            require(not any(key in action for key in ("credit_kind", "cost_coins", "move_credit_reason", "offer_evidence")),
                    "Coin continue fields require a positive move credit")
        require(debit != 0 or isinstance(action.get("zero_move_reason"), str)
                and bool(action["zero_move_reason"].strip()), "Zero-move action requires an explicit reason")
        phases = {}
        for phase in ("before", "dispatch_result", "after"):
            found = [row for row in rows if row.get("action_id") == aid and row.get("phase") == phase]
            require(len(found) == 1, "Expected one exact " + phase + " journal event for " + aid)
            phases[phase] = found[0]
            self.coherent(found[0], target)
        raw, dispatch, end = (phases[key] for key in ("before", "dispatch_result", "after"))
        route = raw.get("adb_server_port")
        if "adb_server_port" in raw:
            require(action.get("adb_server_port") == route, "Action ADB routing differs from its receipt")
        require(all(row.get("adb_server_port") == route for row in (dispatch, end)),
                "ADB routing changed during an action")
        require(dispatch.get("dispatch_status") == "adb_completed" and dispatch.get("adb_exit_code") == 0
                and end.get("dispatch_status") == "adb_completed", "Uncertain/blocked transport cannot be accepted")
        for key in ("label", "action", "values"):
            require(key in action and action[key] == raw.get(key), "Action/journal field differs: " + key)
        for key, row in (("request_utc", raw), ("dispatch_receipt_utc", dispatch), ("after_receipt_utc", end)):
            require(action.get(key) == row.get("utc"), "Action/journal timestamp differs: " + key)
        requested, dispatched, finished = (timestamp(row.get("utc")) for row in (raw, dispatch, end))
        require(requested <= dispatched <= finished and (previous_time is None or previous_time <= requested),
                "Action chronology is inconsistent")
        if credit:
            _, offered = self.capture(action.get("offer_evidence"), rows, boot, target)
            require((previous_time is None or previous_time <= offered) and offered <= requested,
                    "Coin continue offer is outside the current accepted-action frontier")
        for key, row, suffix in (("before_evidence", raw, "_before"), ("after_evidence", end, "_after")):
            path, _ = self.capture(action.get(key), rows, boot, target, aid, suffix)
            require(path == self.local(row.get("before" if suffix == "_before" else "after"), boot),
                    "Action receipt screenshot pointer differs")
        if "settled_after_evidence" in action:
            self.capture(action["settled_after_evidence"], rows, boot, target)
        sid = action.get("video_session")
        require(sid in sessions, "Accepted action has no validated final video session")
        source = sessions[sid]
        require(source.get("adb_server_port") == route, "Action ADB routing differs from source session")
        require(source["started"] <= requested <= finished <= source["ended"], "Action outside source session")
        starts = [row for row in rows if row.get("phase") == "video_start"
                  and timestamp(row.get("utc")) <= requested]
        require(bool(starts), "No native source start before action")
        start = max(starts, key=lambda row: timestamp(row["utc"]))
        self.coherent(start, target)
        require(start.get("adb_server_port") == route, "Action ADB routing differs from source start")
        require(start.get("session") == sid, "Action source differs from current journal session")
        begins = [row for row in rows if row.get("phase") == "video_segment_begin"
                  and row.get("session") == sid and timestamp(row.get("utc")) <= requested]
        require(bool(begins), "No native segment start before action")
        segment = max(begins, key=lambda row: timestamp(row["utc"]))
        self.coherent(segment, target)
        require(segment.get("adb_server_port") == route, "Action ADB routing differs from segment start")
        source_path = self.local(action.get("source_segment_at_request"))
        require(source_path == self.local(segment.get("file"), boot) and source_path in source["segments"],
                "Action segment is not bound to finalized session inventory")
        return after, finished

    def observed_discontinuities(self, value, rows, boot, target):
        """Validate observations without attributing their counter change to an input."""
        result, seen = [], set()
        entries = value.get("observed_discontinuities", [])
        require(isinstance(entries, list), "Invalid observed-discontinuity list")
        for item in entries:
            require(isinstance(item, dict) and isinstance(item.get("transition_id"), str)
                    and item["transition_id"] and item["transition_id"] not in seen,
                    "Missing/duplicate observed-transition identity")
            seen.add(item["transition_id"])
            require(item.get("kind") == "unattributed_observed_counter_state_transition"
                    and item.get("accepted_action") is False and item.get("cause") == "unknown"
                    and reviewed(item) and isinstance(item.get("review_basis"), str)
                    and bool(item["review_basis"].strip())
                    and item.get("no_new_issued_observer_input_request_between") is True,
                    "Observed counter transition must remain unattributed and explicitly reviewed")
            before, after = item.get("before"), item.get("after")
            require(isinstance(before, dict) and isinstance(after, dict)
                    and type(before.get("moves")) is int and type(after.get("moves")) is int
                    and 0 <= after["moves"] < before["moves"], "Invalid observed counter decrease")
            _, t1 = self.capture(item.get("before_evidence"), rows, boot, target)
            _, t2 = self.capture(item.get("after_evidence"), rows, boot, target)
            require(t1 < t2 and item["before_evidence"]["sha256"] != item["after_evidence"]["sha256"],
                    "Observed counter transition needs distinct ordered captures")
            for key, actual in (("before_capture_receipt_utc", t1), ("after_capture_receipt_utc", t2)):
                if key in item:
                    require(timestamp(item[key]) == actual, "Transition/capture timestamp differs")
            issued = [row for row in rows if row.get("phase") in ("before", "dispatch_result")
                      and row.get("action") in ("tap", "swipe", "key")
                      and t1 < timestamp(row.get("utc")) <= t2]
            require(not issued, "An issued observer input exists inside the claimed no-input interval")
            result.append({"item": item, "before_time": t1, "after_time": t2})
        return sorted(result, key=lambda item: item["after_time"])

    def audit_level(self, path):
        result = {"ledger": str(Path(path).resolve().relative_to(self.evidence)), "eligible_completed": False,
                  "errors": [], "sources": []}
        try:
            ledger = self.local(path)
            value = self.read_json(ledger)
            result["ledger_sha256"] = self.digest(ledger)
            result.update({"study_id": value.get("study_id"), "level": value.get("level"),
                           "asserted_status": value.get("status")})
            require(value.get("schema_version") == 1 and type(value.get("level")) is int
                    and 1 <= value["level"] <= 100 and isinstance(value.get("study_id"), str)
                    and bool(value["study_id"].strip()), "Invalid native ledger schema/study/level identity")
            if value.get("status") != "completed":
                result["exclusion"] = "No explicit completed assertion; pending rows do not supply coverage."
                return result
            contexts, primary_epoch = self.epochs(value)
            target = contexts[primary_epoch]["target"]
            result["prior_attempts"] = self.prior_attempts(value)
            opening, outcome = value.get("opening"), value.get("outcome")
            require(isinstance(opening, dict) and type(opening.get("moves")) is int and opening["moves"] >= 0
                    and isinstance(opening.get("goals"), dict), "Missing opening state")
            self.reference(opening.get("evidence"))
            opening_epoch, opening_context = self.context(opening, contexts, primary_epoch)
            require(opening_epoch == primary_epoch, "Opening must retain the first epoch identity")
            if len(contexts) > 1:
                self.capture(opening["evidence"], opening_context["rows"], opening_context["boot"],
                             opening_context["target"])
            require(isinstance(outcome, dict) and outcome.get("result") == "win" and reviewed(outcome)
                    and (outcome.get("all_goals_checked") is True
                         or reviewed_progression_completion(outcome, value["level"])),
                    "Explicit reviewed all-goals check or qualified win/next-Home progression proof required")
            for key in ("win_frame_evidence", "moves_remaining_evidence", "counter_extraction_evidence", "counter_observation_evidence"):
                if key in outcome:
                    self.reference(outcome[key])
            sessions = {}
            require(isinstance(value.get("video_sessions"), list) and bool(value["video_sessions"]),
                    "No retained video sessions")
            for item in value["video_sessions"]:
                epoch, context = self.context(item, contexts, primary_epoch)
                source = self.session(item, context["boot"], context["target"])
                source["target_epoch"] = epoch
                require((epoch, source["session"]) not in sessions, "Duplicate native session")
                sessions[epoch, source["session"]] = source
                result["sources"].append({key: val for key, val in source.items()
                                          if key not in ("segments", "started", "ended")})
            history = value.get("zero_input_source_history", [])
            require(isinstance(history, list), "Invalid zero-input source history")
            result["zero_input_source_history"] = []
            history_ids = set()
            for item in history:
                epoch, context = self.context(item, contexts, primary_epoch)
                history_id = epoch, item.get("session")
                require(history_id not in sessions and history_id not in history_ids,
                        "History source is duplicated or also claimed as an accepted-action source")
                history_ids.add(history_id)
                retained = self.zero_input_source_history(item, context)
                retained["target_epoch"] = epoch
                result["zero_input_source_history"].append(retained)
            actions = value.get("accepted_actions")
            require(isinstance(actions, list) and bool(actions), "No explicitly accepted actions")
            excluded = {row.get("action_id") for key in ("blocked_requests", "preflight_abstentions", "non_debit_requests")
                        for row in value.get(key, []) if isinstance(row, dict) and row.get("action_id")}
            seen, previous, previous_time = set(), {"moves": opening["moves"], **opening["goals"]}, None
            observed_entries = value.get("observed_discontinuities", [])
            require(isinstance(observed_entries, list), "Invalid observed-discontinuity list")
            observation_groups = {epoch: [] for epoch in contexts}
            for item in observed_entries:
                epoch, _ = self.context(item, contexts, primary_epoch)
                observation_groups[epoch].append(item)
            observations = []
            for epoch, entries in observation_groups.items():
                context = contexts[epoch]
                observations.extend(self.observed_discontinuities({"observed_discontinuities": entries},
                                    context["rows"], context["boot"], context["target"]))
            observations.sort(key=lambda observation: observation["after_time"])
            require(len({item["item"]["transition_id"] for item in observations}) == len(observations),
                    "Observed-transition identity reused across epochs")
            qualifications = []
            action_refs = []

            def apply_observations(cutoff, state, last_time, action_count):
                while observations and observations[0]["after_time"] <= cutoff:
                    observation = observations.pop(0)
                    item = observation["item"]
                    require(last_time is None or last_time <= observation["before_time"],
                            "Observed transition overlaps a preceding accepted-action receipt")
                    require(item["before"]["moves"] == state["moves"]
                            and all(state[key] == val for key, val in item["before"].items() if key in state),
                            "Observed transition does not align with the known-state frontier")
                    if "after_accepted_action_count" in item:
                        require(item["after_accepted_action_count"] == action_count,
                                "Observed transition was assigned to the wrong action frontier")
                    qualifications.append({"transition_id": item["transition_id"], "kind": item["kind"],
                                           "accepted_action": False, "cause": "unknown",
                                           "observed_counter_decrease": item["before"]["moves"] - item["after"]["moves"],
                                           "before_evidence": item["before_evidence"], "after_evidence": item["after_evidence"],
                                           "qualification": "Unattributed observed state change; no accepted input invented."})
                    state, last_time = item["after"], observation["after_time"]
                return state, last_time

            for action in actions:
                require(isinstance(action, dict) and action.get("action_id") not in seen, "Duplicate accepted action ID")
                epoch, context = self.context(action, contexts, primary_epoch)
                previous, previous_time = apply_observations(timestamp(action.get("request_utc")), previous,
                                                              previous_time, len(seen))
                epoch_sessions = {sid: source for (source_epoch, sid), source in sessions.items() if source_epoch == epoch}
                previous, previous_time = self.action(action, previous, context["rows"], context["boot"],
                                                      context["target"], epoch_sessions, excluded, previous_time)
                seen.add(action["action_id"])
                action_refs.append({"boot_id": context["target"]["boot_id"], "action_id": action["action_id"]})
            terminal_epoch, terminal_context = self.context(outcome, contexts, primary_epoch, "terminal_target_epoch")
            home_epoch, home_context = self.context(outcome, contexts, primary_epoch, "home_target_epoch")
            _, terminal_time = self.capture(outcome.get("terminal_evidence"), terminal_context["rows"],
                                            terminal_context["boot"], terminal_context["target"])
            _, home_time = self.capture(outcome.get("home_evidence"), home_context["rows"],
                                        home_context["boot"], home_context["target"])
            previous, previous_time = apply_observations(terminal_time, previous, previous_time, len(seen))
            require(not observations, "Observed transition is later than the asserted terminal state")
            require(type(outcome.get("moves_remaining")) is int and outcome["moves_remaining"] == previous["moves"],
                    "Outcome remaining moves differ from accepted/qualified observed chain")
            require(timestamp(actions[-1]["request_utc"]) <= terminal_time <= home_time,
                    "Terminal/Home evidence precedes final accepted action")
            result.update({"eligible_completed": True, "accepted_action_count": len(actions),
                           "boot_id": target["boot_id"], "action_ids": sorted(seen),
                           "action_refs": action_refs, "target_epochs": list(contexts),
                           "terminal_target_epoch": terminal_epoch, "home_target_epoch": home_epoch,
                           "accounting_status": "qualified_unattributed_observed_counter_transition" if qualifications else "attributed_reviewed_actions",
                           "accounting_qualifications": qualifications})
        except (OSError, ValueError, TypeError, KeyError) as error:
            result["errors"].append(str(error))
        return result

    def audit(self):
        rows = [self.audit_level(path) for path in sorted((self.evidence / LEVEL_DIRECTORY).glob("L*.json"))]
        identities, actions = {}, {}
        for row in rows:
            if isinstance(row.get("study_id"), str) and type(row.get("level")) is int:
                identities.setdefault((row["study_id"], row["level"]), []).append(row)
            if row["eligible_completed"]:
                for ref in row["action_refs"]:
                    actions.setdefault((ref["boot_id"], ref["action_id"]), []).append(row)
        for group in [*identities.values(), *actions.values()]:
            if len(group) > 1:
                for row in group:
                    row["eligible_completed"] = False
                    row["errors"].append("Duplicate ledger identity or cross-ledger native action reuse")
        completed = sorted(union_level_sets(row["level"] for row in rows if row["eligible_completed"]))
        return {"schema_version": 1, "audit_kind": "offline_native_campaign_bindings", "scope": SCOPE,
                "created_utc": dt.datetime.now(dt.timezone.utc).isoformat(),
                "contract_source_sha256": hashlib.sha256(Path(__file__).read_bytes()).hexdigest(),
                "completed_levels": completed, "completed_level_count": len(completed), "level_rows": rows,
                "journal_qualifications": self._journal_qualifications}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--evidence", type=Path, default=DEFAULT_EVIDENCE)
    parser.add_argument("--output", type=Path, help="Create a separate JSON audit report; refuse existing files")
    args = parser.parse_args(argv)
    result = NativeCampaignAudit(args.evidence).audit()
    serialized = json.dumps(result, ensure_ascii=False, indent=2) + "\n"
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        with args.output.open("x", encoding="utf-8") as output:
            output.write(serialized)
    else:
        print(serialized, end="")
    return 0 if all(not row["errors"] for row in result["level_rows"]) else 1


if __name__ == "__main__":
    raise SystemExit(main())
