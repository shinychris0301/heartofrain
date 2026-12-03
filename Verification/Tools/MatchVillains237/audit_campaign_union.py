"""Combine explicitly audited profile coverage without counting replayed levels twice.

Offline only. Hash-pinned audit reports retain their manual visual authority and
limitations. This checks report/registry/ledger bindings; it does not decode
movies, recognize wins, re-run underlying audits or alter any input evidence.
"""
from __future__ import annotations

import argparse
import csv
import datetime as dt
import hashlib
import io
import json
from pathlib import Path
import re

DEFAULT = Path(__file__).resolve().parents[3] / "Verification/Evidence/MatchVillains237"
SCOPE = ("Offline union of explicit, hash-pinned profile audit assertions. "
         "Duplicate clears count once. No fresh underlying audit, pixel-win, "
         "continuous footage, timing, audio, native test or human balance claim.")


def require(condition, message):
    if not condition:
        raise ValueError(message)


def level(value):
    require(type(value) is int and 1 <= value <= 100, "Level must be an integer from1 through100")
    return value


def level_set(values):
    require(isinstance(values, list), "Explicit completed level list is required")
    result = [level(value) for value in values]
    require(len(set(result)) == len(result), "Duplicate level in a reported coverage list")
    return set(result)


class CoverageUnion:
    def __init__(self, evidence):
        self.evidence = Path(evidence).resolve()

    def local(self, value):
        require(isinstance(value, (str, Path)) and bool(str(value)), "Missing local evidence path")
        value = str(value).replace("\\", "/")
        require(not re.match(r"^[a-z]+://", value, re.I), "Remote evidence is forbidden")
        path = Path(value)
        path = (path if path.is_absolute() else self.evidence / path).resolve()
        require(path.is_relative_to(self.evidence), "Evidence path escapes research directory")
        require(path.is_file(), "Missing retained evidence: " + str(path))
        return path

    def read(self, value, expected=None):
        path = self.local(value)
        raw = path.read_bytes()
        digest = hashlib.sha256(raw).hexdigest()
        if expected is not None:
            require(isinstance(expected, str) and bool(re.fullmatch(r"[0-9a-f]{64}", expected)),
                    "Expected SHA256 must be explicit lowercase hexadecimal")
            require(digest == expected, "Retained evidence hash differs: " + str(path))
        return raw, {"file": path.relative_to(self.evidence).as_posix(), "sha256": digest}

    def report(self, value, expected):
        require(expected is not None, "Audit report SHA256 must be explicitly pinned")
        raw, proof = self.read(value, expected)
        value = json.loads(raw)
        require(isinstance(value, dict), "Audit report must be an object")
        return value, proof

    def bound(self, value, expected):
        require(expected is not None, "Source binding SHA256 is required")
        return self.read(value, expected)

    def combine(self, original_audit, original_sha256, native_audit, native_sha256,
                registry="Levels.csv", current_sidecar="ObservedLevels.json"):
        old, old_proof = self.report(original_audit, original_sha256)
        native, native_proof = self.report(native_audit, native_sha256)
        require(old.get("passed") is True and old.get("requested_levels") == 100,
                "Original audit is not a passing100-level coverage audit")
        for key in ("registry_errors", "prior_attempt_errors", "journal_snapshot_issues"):
            require(old.get(key) == [], "Original audit retains blocking errors: " + key)
        registry_raw, registry_proof = self.bound(registry, old.get("registry_sha256"))
        rows = list(csv.DictReader(io.StringIO(registry_raw.decode("utf-8-sig"))))
        registry_levels, original_completed = set(), set()
        for row in rows:
            text = row.get("level", "")
            require(bool(re.fullmatch(r"[1-9][0-9]*", text)), "Registry level is malformed")
            number = level(int(text))
            require(number not in registry_levels, "Duplicate registry level")
            registry_levels.add(number)
            if row.get("status") == "completed":
                original_completed.add(number)
        audited_old = old.get("levels")
        require(isinstance(audited_old, list), "Original audit has no level rows")
        old_numbers, records = [], []
        for index, row in enumerate(audited_old):
            number = level(row.get("level"))
            require(row.get("registry_status") == "completed" and row.get("artifact_checks_pass") is True
                    and row.get("errors") == [], "Original level is not an eligible audited completion")
            old_numbers.append(number)
            records.append({"level": number, "profile": "original_windows_profile",
                            "source_kind": "frozen_original_audit", "audit": old_proof,
                            "audit_row_index": index, "uncertainties": row.get("uncertainties", [])})
        require(level_set(old_numbers) == original_completed, "Original audit differs from completed registry")
        for key in ("registry_completed_count", "completed_with_passing_artifact_checks"):
            require(type(old.get(key)) is int and old[key] == len(original_completed),
                    "Original completed count differs: " + key)

        # Later pending-state sidecar edits do not rewrite the frozen audit or
        # contribute coverage. The original registry still binds exact bytes.
        _, sidecar_proof = self.read(current_sidecar)
        expected_sidecar = old.get("sidecar_sha256")
        require(isinstance(expected_sidecar, str) and bool(re.fullmatch(r"[0-9a-f]{64}", expected_sidecar)),
                "Frozen original sidecar hash is absent")
        sidecar_binding = {"frozen_audit_sidecar_sha256": expected_sidecar,
                           "current_sidecar": sidecar_proof,
                           "matches_frozen_audit": sidecar_proof["sha256"] == expected_sidecar,
                           "qualification": "Current sidecar supplies no completions. Frozen original audit and exact registry bytes remain the authority; later sidecar changes are not re-audited here."}

        require(native.get("audit_kind") == "offline_native_campaign_bindings"
                and native.get("schema_version") == 1, "Unsupported native audit contract")
        native_rows = native.get("level_rows")
        require(isinstance(native_rows, list), "Native audit has no level rows")
        native_completed, identities = set(), set()
        for index, row in enumerate(native_rows):
            require(row.get("errors") == [], "Native audit contains blocking row errors")
            require(type(row.get("eligible_completed")) is bool, "Native eligibility must be explicit")
            if not row["eligible_completed"]:
                continue
            number = level(row.get("level"))
            study = row.get("study_id")
            require(isinstance(study, str) and bool(study.strip()), "Native completion lacks profile identity")
            require((study, number) not in identities, "Duplicate native profile/level identity")
            identities.add((study, number))
            require(row.get("asserted_status") == "completed", "Native completion lacks manual assertion")
            ledger_raw, ledger_proof = self.bound(row.get("ledger"), row.get("ledger_sha256"))
            ledger = json.loads(ledger_raw)
            require(level(ledger.get("level")) == number and ledger.get("study_id") == study
                    and ledger.get("status") == "completed", "Native ledger identity/status differs")
            native_completed.add(number)
            records.append({"level": number, "profile": study, "source_kind": "native_profile_audit",
                            "audit": native_proof, "audit_row_index": index, "ledger": ledger_proof,
                            "accounting_status": row.get("accounting_status"),
                            "qualification": "Prior attempts, source errors, aids and accounting qualifications remain in the bound ledger and audit row."})
        require(level_set(native.get("completed_levels")) == native_completed,
                "Native reported levels differ from eligible rows")
        require(type(native.get("completed_level_count")) is int
                and native["completed_level_count"] == len(native_completed), "Native completed count differs")
        completed = original_completed | native_completed
        missing = set(range(1, 101)) - completed
        return {"schema_version": 1, "audit_kind": "offline_cross_profile_coverage_union", "scope": SCOPE,
                "created_utc": dt.datetime.now(dt.timezone.utc).isoformat(),
                "contract_source_sha256": hashlib.sha256(Path(__file__).read_bytes()).hexdigest(),
                "sources": {"original_audit": old_proof, "original_registry": registry_proof,
                            "native_audit": native_proof, "original_sidecar_binding": sidecar_binding},
                "completed_levels": sorted(completed), "completed_level_count": len(completed),
                "original_completed_levels": sorted(original_completed),
                "native_completed_levels": sorted(native_completed),
                "replayed_levels_counted_once": sorted(original_completed & native_completed),
                "new_native_levels": sorted(native_completed-original_completed),
                "missing_levels": sorted(missing), "contiguous_completed_through": min(missing)-1 if missing else 100,
                "target_complete": not missing, "profile_completion_records": records,
                "qualification": "Per-profile records and their attempts remain separate. Counts are explicit retained assertions, not independently recognized gameplay outcomes."}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--evidence", type=Path, default=DEFAULT)
    parser.add_argument("--original-audit", default="CoverageAudit.json")
    parser.add_argument("--original-sha256", required=True)
    parser.add_argument("--native-audit", required=True)
    parser.add_argument("--native-sha256", required=True)
    parser.add_argument("--output", type=Path, required=True, help="New union report; never overwrite input evidence")
    args = parser.parse_args(argv)
    result = CoverageUnion(args.evidence).combine(args.original_audit,args.original_sha256,
                                                args.native_audit,args.native_sha256)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as output:
        json.dump(result,output,ensure_ascii=False,indent=2)
        output.write("\n")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
