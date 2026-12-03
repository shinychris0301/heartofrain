"""Offline native-profile bookkeeping from explicit visual-review assertions.

This module never contacts a device and never infers acceptance from labels,
transport success, filenames, or a counter classifier. Callers supply reviewed
before/after states; journals bind those assertions to retained evidence.
"""
from __future__ import annotations

import copy
import datetime as dt
import hashlib
import json
from pathlib import Path
import uuid


def atomic_json(path, value):
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_name(path.name + "." + uuid.uuid4().hex + ".tmp")
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    temporary.replace(path)


class NativeJournal:
    def __init__(self, evidence, boot_directory):
        self.evidence = Path(evidence).resolve()
        self.boot = self.local(boot_directory)
        self.rows = [json.loads(line) for line in
                     (self.boot / "Actions.jsonl").read_text(encoding="utf-8-sig").splitlines()
                     if line.strip()]

    def local(self, value):
        path = Path(str(value).replace("\\", "/"))
        path = path.resolve() if path.is_absolute() else (self.evidence / path).resolve()
        if not path.is_relative_to(self.evidence):
            raise ValueError("Evidence path escapes the research directory")
        return path

    def reference(self, value, expected_hash=None, boot_relative=False):
        path = Path(str(value).replace("\\", "/"))
        if boot_relative and not path.is_absolute():
            path = self.boot / path
        path = self.local(path)
        digest = hashlib.sha256(path.read_bytes()).hexdigest()
        if expected_hash is not None and digest != expected_hash:
            raise ValueError("Retained evidence hash differs: " + str(path))
        return {"file": path.relative_to(self.evidence).as_posix(), "sha256": digest}

    def one(self, action_id, phase):
        matches = [row for row in self.rows
                   if row.get("action_id") == action_id and row.get("phase") == phase]
        if len(matches) != 1:
            raise ValueError(f"Expected one {phase} event for {action_id}; got {len(matches)}")
        return matches[0]

    def capture(self, label=None, action_id=None, suffix=None):
        matches = [row for row in self.rows if row.get("phase") == "capture"
                   and (label is None or row.get("label") == label)
                   and (action_id is None or row.get("action_id") == action_id)
                   and (suffix is None or row.get("label", "").endswith(suffix))]
        if len(matches) != 1:
            raise ValueError("Expected one explicitly selected capture")
        row = matches[0]
        return self.reference(row["file"], row["sha256"], boot_relative=True)

    def reviewed_action(self, review):
        aid = review["action_id"]
        before = self.one(aid, "before")
        dispatch = self.one(aid, "dispatch_result")
        after = self.one(aid, "after")
        if dispatch.get("dispatch_status") != "adb_completed":
            raise ValueError("Uncertain transport needs a separate reviewed reconciliation")
        if not review.get("reviewer") or not review.get("acceptance_basis"):
            raise ValueError("Explicit visual reviewer and acceptance basis required")
        if review.get("move_credit", 0):
            offer = review.get("offer_evidence")
            if not isinstance(offer, dict) or not offer.get("file") or not offer.get("sha256"):
                raise ValueError("Coin continue requires explicit offer evidence")
            ref = self.reference(offer["file"], offer["sha256"])
            captures = [row for row in self.rows if row.get("phase") == "capture"
                        and self.local(self.boot / Path(row["file"])) == self.local(ref["file"])
                        and row.get("sha256") == ref["sha256"]]
            if len(captures) != 1 or captures[0].get("utc", "") > before["utc"]:
                raise ValueError("Coin continue offer must be captured before its input")
        source_starts = [row for row in self.rows if row.get("phase") == "video_start"
                         and row["utc"] <= before["utc"]]
        if not source_starts:
            raise ValueError("No source session precedes this action")
        session = source_starts[-1]["session"]
        value = {**copy.deepcopy(review), "action_id": aid, "label": before["label"], "action": before["action"],
                 "values": before["values"], "request_utc": before["utc"],
                 "dispatch_receipt_utc": dispatch["utc"], "after_receipt_utc": after["utc"],
                 "video_session": session,
                 "before_evidence": self.capture(action_id=aid, suffix="_before"),
                 "after_evidence": self.capture(action_id=aid, suffix="_after")}
        if "adb_server_port" in before:
            value["adb_server_port"] = before["adb_server_port"]
        if value.get("settled_label"):
            value["settled_after_evidence"] = self.capture(label=value.pop("settled_label"))
        segments = [row for row in self.rows if row.get("phase") == "video_segment_begin"
                    and row.get("session") == session and row["utc"] <= before["utc"]]
        if segments:
            value["source_segment_at_request"] = (self.boot / Path(segments[-1]["file"])).relative_to(
                self.evidence).as_posix()
        return value

    def append_review(self, ledger, review):
        aid = review["action_id"]
        if any(row["action_id"] == aid for row in ledger["accepted_actions"]):
            raise ValueError("Reviewed action already exists")
        if any(row.get("action_id") == aid for row in ledger.get("blocked_requests", [])):
            raise ValueError("Blocked request cannot also be an accepted action")
        previous = (ledger["accepted_actions"][-1]["after"] if ledger["accepted_actions"] else
                    {"moves": ledger["opening"]["moves"], **ledger["opening"]["goals"]})
        observed = [item for item in ledger.get("observed_discontinuities", [])
                    if item.get("after_accepted_action_count") == len(ledger["accepted_actions"])]
        if observed:
            previous = observed[-1]["after"]
        # Fast batches may omit intermediate objective counts. Require the move
        # chain and consistency of any mutually known fields; never fill gaps.
        if (review["before"].get("moves") != previous.get("moves")
                or any(previous[key] != value for key, value in review["before"].items()
                       if key in previous)):
            raise ValueError("Reviewed before-state breaks the accepted action chain")
        debit, credit = review.get("move_debit", 1), review.get("move_credit", 0)
        if (type(debit) is not int or debit not in (0, 1)
                or type(credit) is not int or credit < 0
                or any(type(state.get("moves")) is not int or state["moves"] < 0
                       for state in (review["before"], review["after"]))
                or review["before"]["moves"] + credit - review["after"]["moves"] != debit):
            raise ValueError("Reviewed move debit is inconsistent")
        if credit:
            if (debit != 0 or review["before"]["moves"] != 0
                    or review.get("credit_kind") != "coin_continue"
                    or type(review.get("cost_coins")) is not int or review["cost_coins"] <= 0
                    or not isinstance(review.get("move_credit_reason"), str)
                    or not review["move_credit_reason"].strip()):
                raise ValueError("Move credit requires an explicitly reviewed virtual coin continue")
        elif any(key in review for key in ("credit_kind", "cost_coins", "move_credit_reason", "offer_evidence")):
            raise ValueError("Coin continue fields require a positive move credit")
        if debit == 0 and not review.get("zero_move_reason"):
            raise ValueError("A zero-move action needs an explicit reason")
        value = self.reviewed_action(review)
        if credit and ledger["accepted_actions"]:
            offer_path = self.local(review["offer_evidence"]["file"])
            offer_row = next(row for row in self.rows if row.get("phase") == "capture"
                             and self.local(self.boot / Path(row["file"])) == offer_path)
            if offer_row["utc"] < ledger["accepted_actions"][-1]["after_receipt_utc"]:
                raise ValueError("Coin continue offer predates the accepted-action frontier")
        ledger["accepted_actions"].append(value)
        ledger["last_explicitly_reviewed_checkpoint"] = {"after_action": aid, **review["after"]}
        ledger["updated_utc"] = dt.datetime.now(dt.timezone.utc).isoformat()
        return value

    def apply_observed_transition(self, ledger, transition):
        """Advance an explicitly reviewed observation without inventing an input."""
        if (transition.get("kind") != "unattributed_observed_counter_state_transition"
                or transition.get("accepted_action") is not False or transition.get("cause") != "unknown"
                or not transition.get("reviewer") or not transition.get("review_basis")
                or not isinstance(transition.get("transition_id"), str) or not transition["transition_id"]
                or transition.get("no_new_issued_observer_input_request_between") is not True):
            raise ValueError("Explicit unattributed transition/reviewer required")
        entries = ledger.get("observed_discontinuities", [])
        if any(item.get("transition_id") == transition.get("transition_id") for item in entries):
            raise ValueError("Observed transition already exists")
        previous = (ledger["accepted_actions"][-1]["after"] if ledger["accepted_actions"] else
                    {"moves": ledger["opening"]["moves"], **ledger["opening"]["goals"]})
        aligned = [item for item in entries
                   if item.get("after_accepted_action_count") == len(ledger["accepted_actions"])]
        if aligned:
            previous = aligned[-1]["after"]
        before, after = transition["before"], transition["after"]
        if (type(before.get("moves")) is not int or before.get("moves") != previous.get("moves")
                or any(previous[key] != value for key, value in before.items() if key in previous)
                or type(after.get("moves")) is not int or not 0 <= after["moves"] < before["moves"]):
            raise ValueError("Observed transition state does not align with the reviewed frontier")
        for key in ("before_evidence", "after_evidence"):
            self.reference(transition[key]["file"], transition[key]["sha256"])
        if transition["before_evidence"]["sha256"] == transition["after_evidence"]["sha256"]:
            raise ValueError("Different counter observations require distinct retained images")
        item = copy.deepcopy(transition)
        item["after_accepted_action_count"] = len(ledger["accepted_actions"])
        entries.append(item)
        ledger["observed_discontinuities"] = entries
        ledger["accounting_status"] = "qualified_unattributed_observed_counter_transition"
        ledger["last_explicitly_reviewed_checkpoint"] = {"observed_transition": item["transition_id"], **after}
        return item

    def recordings(self, session_ids, target_epoch=None):
        result = []
        for sid in sorted(set(session_ids)):
            canonical = self.local(self.boot / "VideoSessions" / (sid + ".json"))
            raw = canonical.read_bytes()
            state = json.loads(raw)
            if state.get("session") != sid:
                raise ValueError("Session receipt identity differs")
            item = {"session": sid, "status": state["status"],
                    "receipt": canonical.relative_to(self.evidence).as_posix(), "segments": []}
            if "adb_server_port" in state:
                item["adb_server_port"] = state["adb_server_port"]
            if target_epoch is not None:
                if not isinstance(target_epoch, str) or not target_epoch:
                    raise ValueError("Explicit nonempty target epoch required")
                item["target_epoch"] = target_epoch
            finalized = (state["status"] in ("stopped", "error") and state.get("pending") is None
                         and state.get("native_ready") is False and bool(state.get("ended_utc")))
            if finalized:
                digest = hashlib.sha256(raw).hexdigest()
                item["receipt_sha256"] = digest
            else:
                item.update({"provisional": True, "pending": state.get("pending"),
                             "qualification": "Mutable recording/recovery state; not final footage."})
            if state["status"] == "error":
                digest = hashlib.sha256(raw).hexdigest()
                snapshot = self.evidence / "ADBBlueStacks/NativeCampaign/ReceiptSnapshots" / (sid + "_" + digest + ".json")
                snapshot.parent.mkdir(parents=True, exist_ok=True)
                if snapshot.exists() and snapshot.read_bytes() != raw:
                    raise ValueError("Immutable error snapshot differs")
                if not snapshot.exists():
                    snapshot.write_bytes(raw)
                item.update({"receipt_snapshot": snapshot.relative_to(self.evidence).as_posix(),
                             "receipt_sha256": digest, "error": state.get("error"),
                             "recovery_complete": finalized and bool(state.get("segments"))})
            for segment in state.get("segments", []):
                value = self.reference(segment["file"], segment["sha256"], boot_relative=True)
                value.update({key: segment[key] for key in ("bytes", "ended_utc", "recovered_after_error")})
                value["validation_scope"] = "Worker finalization/recovery receipt and local hash; full decode/effect review is separate."
                item["segments"].append(value)
            result.append(item)
        return result
