"""Build an offline review index from retained Match Villains player evidence.

Usage: python Verification/Tools/MatchVillains237/build_review.py
No device calls, network access, external dependencies, or source-game changes.
Reads native Actions.jsonl/VideoState receipts and the optional Windows/ journal
and per-window recordings. VisualDecisions.jsonl remains a separate helper audit.
Windows captures retain their host capture identity.

Levels.csv is the manual coverage registry. Only status=completed plus an existing
local completion_evidence file counts; screenshot names never imply a completion.
The file is initialized to 100 pending rows ONLY when it does not already exist.
An optional CoverageUnionSelection.json explicitly pins a cross-profile union.
Its bound audits/registry/ledgers are rechecked before it can supply the primary
unique-level count; invalid selections visibly fall back to the original registry.
Optional Findings.json: {"blocker_status": "...", "known_gaps": ["..."],
"observations": [{"category": "Power-ups", "title": "...", "summary": "...",
"qualification": "Observed", "evidence": ["Screens/example.png"]}]}.
"""
from __future__ import annotations

import argparse
import csv
import datetime as dt
import hashlib
import html
import json
import os
from pathlib import Path
import re
import tempfile
from urllib.parse import quote
from audit_native_campaign import reviewed_progression_completion

ROOT = Path(__file__).resolve().parents[3]
DEFAULT_EVIDENCE = ROOT / "Verification/Evidence/MatchVillains237"
LEVEL_FIELDS = ["level", "status", "app_version", "session", "attempts",
                "opening_capture", "moves_initial", "goals", "dimensions_and_mask",
                "obstacles_and_layers", "tutorial", "aids", "moves_remaining",
                "reward", "completion_evidence", "video_links", "unknowns", "notes"]
QUALIFICATIONS = {"Observed", "Measured", "Published", "Inferred", "Unknown"}


def esc(value):
    return html.escape(str(value if value is not None else ""), quote=True)


def stringify(value):
    return json.dumps(value, ensure_ascii=False) if isinstance(value, (dict, list)) else str(value or "")


class Review:
    def __init__(self, evidence: Path, output: Path):
        self.evidence = evidence.resolve()
        self.output = output.resolve()
        self.warnings = []

    def local(self, value):
        """Resolve evidence-root, project-relative, or absolute local paths safely."""
        if not value or not isinstance(value, str):
            return None
        normalized = value.replace("\\", "/")
        if re.match(r"^[a-z]+://", normalized, re.I):
            return None
        candidate = Path(normalized)
        if not candidate.is_absolute():
            prefix = "Verification/Evidence/" + self.evidence.name + "/"
            if normalized.startswith(prefix):
                candidate = self.evidence / normalized[len(prefix):]
            else:
                candidate = self.evidence / candidate
        candidate = candidate.resolve()
        return candidate if candidate.is_relative_to(self.evidence) else None

    def href(self, path):
        relative = os.path.relpath(path, self.output.parent).replace("\\", "/")
        return quote(relative, safe="/.")

    def link(self, value, label=None):
        path = self.local(value)
        name = label or value
        if path is None or not path.is_file():
            return '<span class="missing">' + esc(name) + ' (missing or outside evidence)</span>'
        return '<a href="' + esc(self.href(path)) + '">' + esc(name) + '</a>'

    def read_json(self, path):
        try:
            value = json.loads(path.read_text(encoding="utf-8-sig"))
            if not isinstance(value, dict):
                raise ValueError("expected a JSON object")
            return value
        except (OSError, ValueError) as error:
            self.warnings.append(f"{path.name}: {error}")
            return {}

    def read_jsonl(self, path):
        if not path.exists():
            self.warnings.append(f"{path.name} is absent; no actions can be reconstructed from it.")
            return []
        rows = []
        try:
            for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
                if not line.strip():
                    continue
                try:
                    value = json.loads(line)
                    if not isinstance(value, dict):
                        raise ValueError("expected a JSON object")
                    rows.append(value)
                except ValueError as error:
                    self.warnings.append(f"{path.name}, line {number}: {error}; row excluded.")
        except OSError as error:
            self.warnings.append(f"{path.name}: {error}")
        return rows

    def selected_coverage(self, original_completed):
        """Recheck an explicit frozen union; never discover a 'latest' audit."""
        original_completed = set(original_completed)
        fallback = {"authority": "manual_registry", "selection_status": "absent",
                    "completed_levels": sorted(original_completed),
                    "completed_level_count": len(original_completed),
                    "missing_levels": sorted(set(range(1, 101)) - original_completed)}
        selection_path = self.evidence / "CoverageUnionSelection.json"
        if not selection_path.exists():
            return fallback
        try:
            from audit_campaign_union import CoverageUnion
            verifier = CoverageUnion(self.evidence)
            selection = json.loads(verifier.local("CoverageUnionSelection.json").read_text(encoding="utf-8-sig"))
            if (not isinstance(selection, dict) or type(selection.get("schema_version")) is not int
                    or selection["schema_version"] != 1):
                raise ValueError("unsupported coverage selection contract")
            pin = selection["union_report"]
            report, proof = verifier.report(pin["file"], pin["sha256"])
            if (type(report.get("schema_version")) is not int or report["schema_version"] != 1
                    or report.get("audit_kind") != "offline_cross_profile_coverage_union"):
                raise ValueError("unsupported selected union contract")
            sources = report["sources"]
            original, native = sources["original_audit"], sources["native_audit"]
            rebuilt = verifier.combine(original["file"], original["sha256"],
                                       native["file"], native["sha256"],
                                       registry="Levels.csv", current_sidecar="ObservedLevels.json")
            if set(rebuilt["original_completed_levels"]) != original_completed:
                raise ValueError("selected original audit differs from eligible registry rows")

            def stable(value):
                value = json.loads(json.dumps(value))
                value.pop("created_utc", None)
                # This later sidecar supplies no completions. Preserve its frozen
                # audit hash/qualification while allowing new pending observations.
                sidecar = value["sources"]["original_sidecar_binding"]
                sidecar.pop("current_sidecar", None)
                sidecar.pop("matches_frozen_audit", None)
                # JSON comparison also rejects bool/int or int/float forgeries.
                return json.dumps(value, sort_keys=True, separators=(",", ":"))

            if stable(report) != stable(rebuilt):
                raise ValueError("selected union differs from rechecked source assertions")
            return {"authority": "audited_cross_profile_union", "selection_status": "verified",
                    "selection": "CoverageUnionSelection.json", "union_report": proof,
                    "completed_levels": rebuilt["completed_levels"],
                    "completed_level_count": rebuilt["completed_level_count"],
                    "missing_levels": rebuilt["missing_levels"],
                    "original_completed_levels": rebuilt["original_completed_levels"],
                    "native_completed_levels": rebuilt["native_completed_levels"],
                    "replayed_levels_counted_once": rebuilt["replayed_levels_counted_once"],
                    "new_native_levels": rebuilt["new_native_levels"],
                    "target_complete": rebuilt["target_complete"],
                    "current_sidecar_matches_selected_snapshot": (
                        sources["original_sidecar_binding"]["current_sidecar"]
                        == rebuilt["sources"]["original_sidecar_binding"]["current_sidecar"])}
        except (OSError, ValueError, TypeError, KeyError, AttributeError) as error:
            warning = "Selected cross-profile coverage rejected: " + str(error)
            self.warnings.append(warning)
            return {**fallback, "selection_status": "rejected", "selection_error": warning}

    def coverage_note(self, coverage):
        if coverage["authority"] == "audited_cross_profile_union":
            return ("<p>Count is the unique union of explicitly selected, hash-bound original and native profile audits. "
                    "Repeated level clears count once; per-profile attempts remain separate. "
                    + self.link(coverage["union_report"]["file"], "Selected coverage union") + " · "
                    + self.link(coverage["selection"], "Explicit selection")
                    + ". Audit/registry/ledger bindings were rechecked; this generator does not recognize wins inside pixels, "
                    "rerun the underlying source audits, or establish continuous footage, timing, sound or human difficulty.</p>")
        rejection = ("<p class='missing'>" + esc(coverage["selection_error"])
                     + ". The primary count uses only the eligible original manual registry.</p>"
                     if coverage["selection_status"] == "rejected" else "")
        return (rejection + "<p>Count comes exclusively from unique manual <code>Levels.csv</code> rows with <code>status=completed</code> "
                "and an existing local <code>completion_evidence</code> file. Filename patterns are never used to infer progress. "
                "The registry is a reviewer's assertion; this generator does not inspect a win inside images or video.</p>")

    def source_record(self, row, prefix, journal=None):
        """Normalize paths without changing the underlying source receipts."""
        result = {**row, "_source": prefix or "Android"}
        if journal is not None:
            result["_journal"] = str(journal.relative_to(self.evidence)).replace("\\", "/")
        for key in ("file", "before", "after", "screenshot"):
            value = result.get(key)
            if not prefix or not isinstance(value, str) or not value:
                continue
            value = value.replace("\\", "/")
            if (Path(value).is_absolute() or re.match(r"^[A-Za-z]:/|^[a-z]+://", value, re.I)
                    or value.startswith(prefix + "/") or value.startswith("Verification/Evidence/")):
                continue
            result[key] = prefix + "/" + value
        return result

    @staticmethod
    def action_key(row):
        return row.get("_journal", "Actions.jsonl"), row.get("action_id")

    def visual_decisions(self, path):
        """Keep helper observations separate from input/completion accounting."""
        phases = {"batch_start", "decision", "visual_capture", "observed_after",
                  "unsettled_or_unknown", "pre_dispatch_verified", "stopped"}
        action_phases = phases - {"batch_start", "stopped"}
        rows = []
        for number, row in enumerate(self.read_jsonl(path), 1):
            phase = row.get("phase")
            valid_target = (type(row.get("hwnd")) is int and row["hwnd"] > 0
                            and type(row.get("expected_pid")) is int and row["expected_pid"] > 0
                            and isinstance(row.get("expected_title"), str) and bool(row["expected_title"]))
            reason = None
            if not isinstance(phase, str) or phase not in phases:
                reason = "unknown helper phase"
            elif not valid_target:
                reason = "missing valid HWND/PID/title identity"
            elif phase in action_phases and not (isinstance(row.get("action_id"), str) and row["action_id"]):
                reason = "missing string action_id"
            elif phase in ("decision", "pre_dispatch_verified") and not isinstance(row.get("selected"), dict):
                reason = "selected decision must be an object"
            elif phase == "observed_after" and not isinstance(row.get("after"), dict):
                reason = "after observation must be an object"
            elif phase in ("visual_capture", "pre_dispatch_verified") and not isinstance(row.get("file"), str):
                reason = "capture file must be a string"
            if reason:
                self.warnings.append(f"{path.name}, helper row {number}: {reason}; row excluded.")
            else:
                rows.append(self.source_record(row, "Windows", path))
        return rows

    @staticmethod
    def visual_key(row):
        return (row.get("action_id"), row.get("hwnd"), row.get("expected_pid"), row.get("expected_title"))

    def visual_sample_file(self, row, key):
        sample = row.get(key)
        value = sample.get("path") or sample.get("file") if isinstance(sample, dict) else None
        return self.source_record({"file": value}, "Windows").get("file") if isinstance(value, str) else None

    def visual_groups(self, rows):
        groups = {}
        for row in rows:
            if not row.get("action_id"):
                continue
            group = groups.setdefault(self.visual_key(row), {"rows": [], "captures": [], "decisions": [],
                                                            "after": [], "pre_dispatch": [], "reasons": []})
            group["rows"].append(row)
            phase = row.get("phase")
            if phase == "visual_capture":
                group["captures"].append(row)
            elif phase == "decision":
                group["decisions"].append(row)
            elif phase == "observed_after":
                group["after"].append(row)
            elif phase == "pre_dispatch_verified":
                group["pre_dispatch"].append(row)
            elif phase == "unsettled_or_unknown" and row.get("reason") not in group["reasons"]:
                group["reasons"].append(row.get("reason"))
        for group in groups.values():
            if len(group["decisions"]) > 1:
                self.warnings.append(f"VisualDecisions.jsonl: action {group['rows'][0].get('action_id')} has multiple decisions; inspect raw journal.")
        return groups

    def matching_visual_group(self, row, groups):
        # Native Actions IDs and different Windows identities must never join.
        if row.get("_journal") != "Windows/Actions.jsonl" or row.get("_source") != "Windows":
            return None
        return groups.get(self.visual_key(row))

    def render_visual(self, rows, groups, path):
        count = lambda phase: sum(row.get("phase") == phase for row in rows)
        pieces = ["<h2 id='visual'>Bounded visual helper audit</h2><p>"
                  + self.link(str(path), "Raw VisualDecisions.jsonl") + " · "
                  + str(count("decision")) + " decisions · " + str(count("visual_capture"))
                  + " screenshot records · " + str(count("pre_dispatch_verified"))
                  + " pre-dispatch guard checks · " + str(count("stopped")) + " stop records.</p>",
                  "<p>AI-assisted screenshot guidance, separate from human difficulty evidence. A decision is not an input receipt or an accepted move. "
                  "Associations below require the same Windows action ID, HWND, PID and title. Repeated stability captures and reasons are compacted; "
                  "the raw journal retains every row. Candidate arrays are not reproduced.</p>",
                  "<div class='scroll'><table><thead><tr><th>UTC / target</th><th>Action ID / decision</th>"
                  "<th>Confidence / bounds / observation</th><th>Linked captures</th></tr></thead><tbody>"]
        for group in groups.values():
            row = (group["decisions"] or group["rows"])[0]
            selected = row.get("selected", {})
            selected_fields = {key: selected[key] for key in ("action", "from_cell", "to_cell", "from_pixel", "to_pixel", "power_types", "shapes")
                               if key in selected}
            details = {key: selected[key] for key in ("confidence", "confidence_label", "heuristic_score", "rationale") if key in selected}
            links = []
            if group["pre_dispatch"]:
                guard = group["pre_dispatch"][-1]
                links.append(self.link(guard.get("file"), "verified pre-dispatch screenshot"))
                guard_fields = {key: guard[key] for key in ("note", "hud_gate") if key in guard}
                avoidance = guard.get("planning_avoidance")
                if isinstance(avoidance, dict):
                    guard_fields["planning_avoidance"] = {key: avoidance[key] for key in ("inclusive_rectangles", "qualification") if key in avoidance}
                details["pre_dispatch_guard"] = guard_fields
            before = self.visual_sample_file(row, "before")
            if before:
                links.append(self.link(before, "decision screenshot"))
            if group["after"]:
                after = self.visual_sample_file(group["after"][-1], "after")
                if after:
                    links.append(self.link(after, "observed-after screenshot"))
            captures = group["captures"]
            for capture, label in ((captures[0], "first stability capture"), (captures[-1], "last stability capture")) if captures else []:
                links.append(self.link(capture.get("file"), label))
            observation = ("Observed-after receipt; acceptance still requires review" if group["after"] else "No helper observed-after receipt")
            pieces.append("<tr><td>" + esc(row.get("utc")) + "<br>" + esc(self.context(row)) + "</td><td>"
                          + esc(row.get("action_id")) + "<br>" + esc(stringify(selected_fields)) + "</td><td>"
                          + esc(stringify(details)) + "<br>" + esc(observation) + "<br>"
                          + esc(str(len(captures)) + " capture records") + "<br>"
                          + "<br>".join(esc(stringify(reason)) for reason in group["reasons"])
                          + "</td><td>" + "<br>".join(links) + "</td></tr>")
        for row in rows:
            if row.get("phase") not in ("batch_start", "stopped"):
                continue
            details = {key: row[key] for key in ("max_moves", "moves_dispatched", "allow_known_powers", "geometry", "reason") if key in row}
            pieces.append("<tr><td>" + esc(row.get("utc")) + "<br>" + esc(self.context(row)) + "</td><td>"
                          + esc(row.get("phase")) + "</td><td colspan='2'>" + esc(stringify(details)) + "</td></tr>")
        pieces.append("</tbody></table></div>")
        return pieces

    def review_exports(self, path):
        """Only attach an MP4 when the manifest and both local file hashes agree."""
        if not path.is_file():
            return {}
        manifest = self.read_json(path)
        exports = manifest.get("exports")
        if manifest.get("status") != "verified" or not isinstance(exports, list):
            self.warnings.append("VideoReviewExports.json is not a verified export list; review copies excluded.")
            return {}
        matched = {}
        for index, row in enumerate(exports, 1):
            try:
                if not isinstance(row, dict) or row.get("stream_copy") is not True or row.get("reencoded") is not False:
                    raise ValueError("expected a non-reencoded stream-copy receipt")
                source, output, receipt = (self.local(row.get(key)) for key in ("source", "output", "source_receipt"))
                if not all(p and p.is_file() for p in (source, output, receipt)):
                    raise ValueError("missing/outside local source, review copy or canonical receipt")
                if source.suffix.lower() != ".mkv" or output.suffix.lower() != ".mp4":
                    raise ValueError("unexpected source/output container")
                receipt_hash = row.get("source_receipt_sha256")
                if receipt_hash is not None:
                    if (not isinstance(receipt_hash, str) or not re.fullmatch(r"[0-9a-fA-F]{64}", receipt_hash)
                            or hashlib.sha256(receipt.read_bytes()).hexdigest() != receipt_hash.lower()):
                        raise ValueError("canonical source receipt SHA-256 mismatch")
                    canonical = json.loads(receipt.read_text(encoding="utf-8-sig"))
                    if not isinstance(canonical, dict):
                        raise ValueError("canonical source receipt is not an object")
                    if canonical.get("status") != row.get("source_final_status"):
                        raise ValueError("export source status differs from canonical receipt")
                    if canonical.get("status") == "error" and (row.get("interrupted_source") is not True
                            or row.get("root_explicit_interrupted_export") is not True):
                        raise ValueError("ERROR source lacks an explicit interrupted-export receipt")
                for file, prefix in ((source, "source"), (output, "output")):
                    expected = row.get(prefix + "_sha256")
                    if not isinstance(expected, str) or not re.fullmatch(r"[0-9a-fA-F]{64}", expected):
                        raise ValueError("missing SHA-256")
                    if file.stat().st_size != row.get(prefix + "_bytes"):
                        raise ValueError("file size mismatch")
                    with file.open("rb") as handle:
                        actual = hashlib.file_digest(handle, "sha256").hexdigest()
                    if actual != expected.lower():
                        raise ValueError("file SHA-256 mismatch")
                matched[source] = {**row, "_output": output}
            except (OSError, ValueError) as error:
                self.warnings.append(f"VideoReviewExports.json, export {index}: {error}; review copy excluded.")
        return matched

    def render_export_context(self, export):
        if not export:
            return ""
        association = export.get("campaign_association")
        identity = ""
        if export.get("event_label"):
            identity = "EVENT: " + str(export["event_label"]) + "; separate from campaign completion"
        elif isinstance(association, dict):
            identity = ("Campaign level " + str(association.get("level", "unknown"))
                        + "; attempt " + str(association.get("attempt", "unknown"))
                        + "; role " + str(association.get("role", "unknown")))
            if association.get("recording_part"):
                identity += "; part " + str(association["recording_part"]) + " of " + str(association.get("recording_parts", "unknown"))
        qualifications = export.get("source_qualifications", [])
        qualifications = qualifications if isinstance(qualifications, list) else [qualifications]
        qualifications = list(dict.fromkeys(str(value) for value in qualifications if value))
        if not identity and not qualifications and not export.get("source_final_status"):
            return ""
        pieces = ["<details class='export-context'" + (" open" if export.get("interrupted_source") else "")
                  + "><summary>Source role and limitations</summary><p>" + esc(identity)
                  + "<br>Retained source status: " + esc(export.get("source_final_status", "inspect canonical receipt")) + "</p>"]
        if export.get("source_error"):
            pieces.append("<p class='missing'>Original source error retained: " + esc(export["source_error"]) + "</p>")
        pieces.extend("<p>" + esc(value) + "</p>" for value in qualifications)
        if isinstance(association, dict):
            evidence = association.get("content_quality_evidence", [])
            if isinstance(evidence, list):
                links = [self.link(item.get("file"), "Content-quality evidence") for item in evidence if isinstance(item, dict) and item.get("file")]
                if links:
                    pieces.append("<p>" + " | ".join(links) + "</p>")
        pieces.append("<p>Stream-copy and hash checks do not establish current pixels, uninterrupted coverage, Android presentation time or a campaign clear.</p></details>")
        return "".join(pieces)

    def levels(self):
        path = self.evidence / "Levels.csv"
        try:
            with path.open("x", encoding="utf-8", newline="") as handle:
                writer = csv.DictWriter(handle, fieldnames=LEVEL_FIELDS, lineterminator="\n")
                writer.writeheader()
                writer.writerows({"level": number, "status": "pending"} for number in range(1, 101))
        except FileExistsError:
            pass
        rows = {}
        duplicates = set()
        try:
            with path.open(encoding="utf-8-sig", newline="") as handle:
                reader = csv.DictReader(handle)
                if not {"level", "status", "completion_evidence"}.issubset(reader.fieldnames or []):
                    self.warnings.append("Levels.csv lacks required level/status/completion_evidence columns; completions excluded.")
                    return rows, set()
                for line, row in enumerate(reader, 2):
                    try:
                        number = int(row.get("level", ""))
                        if not 1 <= number <= 100:
                            raise ValueError()
                    except (TypeError, ValueError):
                        self.warnings.append(f"Levels.csv, line {line}: invalid level; row excluded.")
                        continue
                    if number in rows:
                        duplicates.add(number)
                    rows[number] = row
        except (OSError, csv.Error) as error:
            self.warnings.append(f"Levels.csv: {error}")
        if duplicates:
            self.warnings.append("Duplicate level rows excluded from completions: " + ", ".join(map(str, sorted(duplicates))))
        if len(rows) != 100:
            self.warnings.append(f"Levels.csv contains {len(rows)} distinct valid levels; missing rows display as pending.")
        completed = set()
        for number, row in rows.items():
            if str(row.get("status") or "").strip().lower() != "completed" or number in duplicates:
                continue
            proof = self.local(row.get("completion_evidence", ""))
            if proof and proof.is_file():
                completed.add(number)
            else:
                self.warnings.append(f"Level {number}: completed assertion has no existing local completion_evidence; excluded.")
        return rows, completed

    def category(self, label, explicit=None):
        if explicit:
            return str(explicit)
        text = str(label).lower()
        if re.search(r"launch|startup|redirect|google|welcome|install|setup|sign.?in|playstore", text):
            return "Setup and access"
        if re.search(r"event|cup|pass|tournament|claim|mission|race", text):
            return "Events and rewards"
        if re.search(r"home|shop|setting|profile|team|offer|menu", text):
            return "Navigation and offers"
        if re.search(r"level|board|move|swap|power|booster|bomb|rocket|snitch|obstacle", text):
            return "Gameplay candidates"
        return "Other captures"

    def context(self, row):
        if row.get("_source") == "Windows" or str(row.get("capture_kind", "")).startswith("Windows host"):
            return ("Windows host per-window capture of the Google Play Games on PC Android emulator "
                    "(not ADB or a physical device) · " + str(row.get("expected_title", "window identity not journaled"))
                    + " · HWND " + str(row.get("hwnd", "unknown")) + " / PID " + str(row.get("expected_pid", "unknown")))
        if row.get("avd"):
            return "Android Emulator AVD " + str(row["avd"]) + " · " + str(row.get("serial", ""))
        if row.get("device_model"):
            return "Physical Android device " + str(row["device_model"]) + " · " + str(row.get("serial", ""))
        if row.get("ldplayer_index") is not None:
            return "LDPlayer index " + str(row["ldplayer_index"]) + " · " + str(row.get("serial", ""))
        return str(row.get("serial", "Unspecified target; inspect receipt"))

    def budget_chart(self, levels, completed):
        """Display observed budgets and the separate HOTR source audit snapshot."""
        reference = {}
        for number in sorted(completed):
            raw = str(levels[number].get("moves_initial", "")).strip()
            if re.fullmatch(r"\d{1,3}", raw) and 0 < int(raw) <= 200:
                reference[number] = int(raw)
        snapshot_path = self.evidence / "HOTRComparison.json"
        snapshot = self.read_json(snapshot_path) if snapshot_path.is_file() else {}
        own = {}
        authored = snapshot.get("levels") if isinstance(snapshot, dict) else None
        for row in authored if isinstance(authored, list) else []:
            if not isinstance(row, dict):
                continue
            number, moves = row.get("level"), row.get("moves")
            if type(number) is int and type(moves) is int and 1 <= number <= 100 and 0 < moves <= 200:
                own[number] = moves
        if not reference and not own:
            return "<h2 id='budgets'>Move budgets</h2><p>No checked opening budgets available.</p>"
        ceiling = max(10, ((max([*reference.values(), *own.values()])+9)//10)*10)
        left, top, width, height = 48, 32, 900, 230

        def x(number):
            return left+(number-1)*width/99

        def y(moves):
            return top+height-moves*height/ceiling

        svg = ["<svg viewBox='0 0 1000 310' role='img' aria-labelledby='budget-title budget-description' "
               "style='width:100%;min-width:700px;background:#16232d;border-radius:12px'>",
               "<title id='budget-title'>Opening move budgets by level</title>",
               "<desc id='budget-description'>Blue is the recorded Match Villains opening budget for manually completed levels. "
               "Green is the separate Heart of the Rain source audit. Missing points mean no plotted data. "
               "Different objectives, masks and assistance prevent interpreting these as comparable difficulty scores.</desc>"]
        tick = 10 if ceiling <= 60 else 20
        for value in range(0, ceiling+1, tick):
            svg.append(f"<path d='M{left},{y(value):.2f}h{width}' stroke='#344b57' stroke-width='1'/>"
                       f"<text x='{left-10}' y='{y(value)+4:.2f}' fill='#c3d2d9' font-size='12' text-anchor='end'>{value}</text>")
        for number in [1, *range(10, 101, 10)]:
            svg.append(f"<text x='{x(number):.2f}' y='{top+height+24}' fill='#c3d2d9' font-size='12' text-anchor='middle'>{number}</text>")
        svg.append("<text x='500' y='305' fill='#c3d2d9' font-size='12' text-anchor='middle'>Level</text>"
                   "<text x='12' y='17' fill='#c3d2d9' font-size='12'>Moves</text>")
        for values, color, label in ((own, "#95cf9d", "HOTR authored source snapshot"),
                                     (reference, "#66c7ff", "Match Villains recorded opening")):
            chunks, chunk = [], []
            for number in sorted(values):
                if chunk and number != chunk[-1]+1:
                    chunks.append(chunk)
                    chunk = []
                chunk.append(number)
            if chunk:
                chunks.append(chunk)
            for chunk in chunks:
                points = " ".join(f"{x(number):.2f},{y(values[number]):.2f}" for number in chunk)
                svg.append(f"<polyline points='{points}' fill='none' stroke='{color}' stroke-width='2'/>")
            for number, moves in values.items():
                title = esc(f"{label}: Level {number}, {moves} moves")
                svg.append(f"<circle cx='{x(number):.2f}' cy='{y(moves):.2f}' r='3.5' fill='{color}' "
                           f"tabindex='0' aria-label='{title}'><title>{title}</title></circle>")
        svg.append("</svg>")
        return ("<h2 id='budgets'>Opening move budgets</h2><p><span style='color:#66c7ff'>● Match Villains recorded opening</span> "
                " · <span style='color:#95cf9d'>● HOTR authored source snapshot</span>. Hover or focus a point for its value.</p>"
                "<p>Only registry-confirmed completed reference levels are plotted. Goals, masks and AI-assisted choices differ; "
                "these budgets are not comparable difficulty scores. Blank regions have no plotted data, including HOTR levels 51–100.</p>"
                "<div class='scroll'>"+"".join(svg)+"</div><p>Sources: "+self.link("Levels.csv")+" · "
                +self.link("HOTRComparison.json")+". HOTR values are a read-only source audit, not an installed-build test.</p>")

    def prior_attempt_evidence(self):
        """Read historical attempts for display only; registry counting is separate."""
        path = self.evidence / "ObservedLevels.json"
        if not path.is_file():
            return {}
        rows = self.read_json(path).get("levels", [])
        if not isinstance(rows, list):
            self.warnings.append("ObservedLevels.json: levels is not a list; prior-attempt display omitted.")
            return {}
        result = {}
        for row in rows:
            if not isinstance(row, dict) or not any(key in row for key in ("prior_attempts", "recording_parts", "recording_gaps")):
                continue
            number = row.get("level")
            if type(number) is not int or not 1 <= number <= 100:
                self.warnings.append("ObservedLevels.json: invalid prior-attempt level; display omitted.")
                continue
            if not isinstance(row.get("prior_attempts", []), list):
                self.warnings.append(f"ObservedLevels.json, level {number}: prior_attempts is not a list.")
                continue
            if row.get("prior_attempts") or row.get("recording_parts") or row.get("recording_gaps"):
                result[number] = row
        return result

    def render_recording_parts(self, row, review_exports):
        parts = row.get("recording_parts", [])
        gaps = row.get("recording_gaps", [])
        if not isinstance(parts, list) or not isinstance(gaps, list):
            self.warnings.append(f"ObservedLevels.json, level {row.get('level')}: malformed recording_parts/gaps omitted.")
            return "<p class='missing'>Recording-part metadata is malformed; inspect the raw sidecar.</p>"
        if not parts and not gaps:
            return ""
        pieces = ["<details class='recording-parts' open><summary>Recording parts for attempt "
                  + esc(row.get("attempt", "unknown")) + "</summary><p>Separate host-capture parts and declared gaps; "
                  "no uninterrupted-coverage claim.</p><ul>"]
        for number, part in enumerate(parts, 1):
            if not isinstance(part, dict):
                self.warnings.append("ObservedLevels.json: malformed recording part omitted.")
                continue
            links = [self.link(part.get(key), label) for key, label in (
                ("file", "recording"), ("receipt", "receipt"), ("timing_sidecar", "host frame CSV")) if part.get(key)]
            export = review_exports.get(self.local(part.get("file")))
            if export:
                links.append(self.link(str(export["_output"]), "verified MP4 review copy"))
            pieces.append("<li>Part " + str(number) + " &middot; " + esc(part.get("status", "unknown"))
                          + " &middot; " + " | ".join(links) + "<br>"
                          + esc(part.get("sampling_started_utc", "start unknown")) + " to "
                          + esc(part.get("ended_utc") or "not finalized") + "<br>"
                          + esc(part.get("error", "")) + "</li>")
            if part.get("content_quality"):
                quality_link = self.link(part.get("content_quality_evidence"), "review evidence") if part.get("content_quality_evidence") else ""
                pieces.append("<li class='missing'>Content quality: " + esc(part["content_quality"])
                              + (" &middot; " + quality_link if quality_link else "") + "</li>")
        pieces.append("</ul>")
        for gap in gaps:
            if not isinstance(gap, dict):
                self.warnings.append("ObservedLevels.json: malformed recording gap omitted.")
                continue
            pieces.append("<p class='missing'>Declared video gap: " + esc(gap.get("start_utc", "unknown"))
                          + " to " + esc(gap.get("end_utc") or "open at the documented review")
                          + ". " + esc(gap.get("reason", "Reason unrecorded.")) + "<br>"
                          + esc(gap.get("scope", "Endpoint evidence does not reconstruct the interval.")) + "</p>")
        pieces.append("</details>")
        return "".join(pieces)

    def render_prior_attempts(self, row, review_exports):
        if not row:
            return ""
        pieces = [self.render_recording_parts(row, review_exports)]
        if row.get("prior_attempts"):
            pieces.append("<p><strong>Historical attempts below never count as completed levels.</strong></p>")
        if not row.get("completion_confirmed"):
            pieces.append("<p>Current attempt " + esc(row.get("attempt", "unknown")) + " &middot; "
                          + esc(row.get("status", "unknown")) + ". Outcome and final recording remain pending.</p>")
            opening = row.get("opening")
            if isinstance(opening, dict) and isinstance(opening.get("evidence"), str):
                pieces.append("<p>" + self.link(opening["evidence"], "Current attempt opening observation") + "</p>")
            checkpoint = row.get("current_checkpoint")
            if isinstance(checkpoint, dict) and isinstance(checkpoint.get("evidence"), str):
                pieces.append("<p>" + self.link(checkpoint["evidence"], "Retained partial checkpoint")
                              + " &middot; Moves remaining: " + esc(checkpoint.get("moves_remaining", "unknown"))
                              + "; goals remaining: " + esc(stringify(checkpoint.get("goals_remaining", "unknown")))
                              + ". This manual checkpoint is not a completion assertion.<br>"
                              + esc(checkpoint.get("scope", "")) + "</p>")
            if isinstance(row.get("control_status"), dict):
                pieces.append("<p>" + esc(row["control_status"].get("input_status", "Control status unknown")) + "</p>")
        for prior in row.get("prior_attempts", []):
            if not isinstance(prior, dict):
                self.warnings.append(f"ObservedLevels.json, level {row.get('level')}: malformed prior attempt omitted.")
                continue
            opening = prior.get("opening") if isinstance(prior.get("opening"), dict) else {}
            outcome = prior.get("outcome") if isinstance(prior.get("outcome"), dict) else {}
            recording = prior.get("recording") if isinstance(prior.get("recording"), dict) else {}
            pieces.append("<details class='prior-attempt' open><summary>Prior attempt "
                          + esc(prior.get("attempt", "unknown")) + " &middot; "
                          + esc(prior.get("status", "unknown")) + " / " + esc(outcome.get("result", "unknown"))
                          + "</summary><p>Opening moves: " + esc(opening.get("moves", "unknown"))
                          + "; ending moves: " + esc(outcome.get("moves_remaining", "unknown"))
                          + ". " + esc(outcome.get("visible_result", "")) + "</p><ul>")
            pieces.append("<li>" + self.link(opening.get("evidence"), "Prior opening") + "</li>")
            evidence = outcome.get("evidence", [])
            evidence = evidence if isinstance(evidence, list) else [evidence]
            for index, value in enumerate(evidence, 1):
                if isinstance(value, str):
                    pieces.append("<li>" + self.link(value, f"Prior outcome evidence {index}") + "</li>")
            for key, label in (("file", "Prior recording"), ("receipt", "Prior recording receipt"),
                               ("timing_sidecar", "Prior host frame timing CSV")):
                if recording.get(key):
                    pieces.append("<li>" + self.link(recording[key], label) + "</li>")
            source = self.local(recording.get("file"))
            export = review_exports.get(source)
            if export:
                pieces.append("<li>" + self.link(str(export["_output"]), "Verified prior-attempt MP4 review copy") + "</li>")
            pieces.append("</ul>" + self.render_recording_parts(prior, review_exports)
                          + "<p>Recording status: " + esc(recording.get("status", "unknown"))
                          + "; source SHA-256: " + esc(recording.get("sha256", "unknown"))
                          + ". Host samples are not native Android timing.</p></details>")
        return "".join(pieces)

    def native_campaign(self, union_selected=False):
        """Render explicitly maintained native ledgers without merging their journals/counts."""
        directory = self.evidence / "ADBBlueStacks/NativeCampaign/Levels"
        rows = []
        identities = {}
        for path in sorted(directory.glob("L*.json")):
            value = self.read_json(path)
            number, study = value.get("level"), value.get("study_id")
            if (value.get("schema_version") != 1 or type(number) is not int or not 1 <= number <= 100
                    or not isinstance(study, str) or not study):
                self.warnings.append(f"{path.name}: invalid separate native ledger identity; row omitted.")
                continue
            identity = study, number
            identities[identity] = identities.get(identity, 0) + 1
            rows.append((path, value))
        if not rows:
            return "", {"level_rows": 0, "completed_profile_rows": 0}

        def file_value(value):
            return value.get("file") if isinstance(value, dict) else value

        hash_cache = {}

        def bound(value):
            if not isinstance(value, dict) or not re.fullmatch(r"[a-f0-9]{64}", str(value.get("sha256", ""))):
                return False
            path = self.local(value.get("file"))
            if path is None or not path.is_file():
                return False
            stat = path.stat()
            key = path, stat.st_size, stat.st_mtime_ns
            if key not in hash_cache:
                digest = hashlib.sha256()
                with path.open("rb") as stream:
                    for chunk in iter(lambda: stream.read(1024 * 1024), b""):
                        digest.update(chunk)
                hash_cache[key] = digest.hexdigest()
            return hash_cache[key] == value["sha256"]

        def final_source(item):
            if (not isinstance(item, dict) or item.get("status") not in ("stopped", "error")
                    or item.get("provisional") or not isinstance(item.get("segments"), list)
                    or not item["segments"]):
                return False
            receipt = item.get("receipt_snapshot") or item.get("receipt")
            if not bound({"file": receipt, "sha256": item.get("receipt_sha256")}):
                return False
            state = self.read_json(self.local(receipt))
            if (state.get("session") != item.get("session") or state.get("status") != item["status"]
                    or state.get("pending") is not None or state.get("native_ready") is not False
                    or not state.get("ended_utc") or not isinstance(state.get("segments"), list)
                    or len(state["segments"]) != len(item["segments"])):
                return False
            if item["status"] == "error" and item.get("recovery_complete") is not True:
                return False
            canonical = self.local(item.get("receipt"))
            if canonical is None:
                return False
            boot_directory = canonical.parent.parent
            for listed, recorded in zip(item["segments"], state["segments"]):
                if not isinstance(listed, dict) or not isinstance(recorded, dict) or not bound(listed):
                    return False
                source_path = self.local(str(boot_directory / str(recorded.get("file", ""))))
                listed_path = self.local(listed.get("file"))
                if (source_path is None or source_path != listed_path
                        or recorded.get("sha256") != listed.get("sha256")
                        or recorded.get("bytes") != listed_path.stat().st_size
                        or recorded.get("recovered_after_error") != listed.get("recovered_after_error")):
                    return False
            return True

        def evidence_link(value, label):
            return self.link(file_value(value), label) if value else ""

        completed = 0
        table = []
        for path, value in sorted(rows, key=lambda item: (item[1]["study_id"], item[1]["level"])):
            number = value["level"]
            opening = value.get("opening") if isinstance(value.get("opening"), dict) else {}
            outcome = value.get("outcome") if isinstance(value.get("outcome"), dict) else {}
            sessions = value.get("video_sessions") if isinstance(value.get("video_sessions"), list) else []
            priors = value.get("prior_attempts", [])
            prior_refs_bound = isinstance(priors, list) and all(bound(item) for item in priors)
            idle_history = value.get("zero_input_source_history", [])
            history_refs_bound = (isinstance(idle_history, list) and all(isinstance(item, dict)
                                  and item.get("reviewed_input_dispatches") == 0
                                  and bound({"file": item.get("receipt_snapshot"), "sha256": item.get("receipt_sha256")})
                                  and all(bound(segment) for segment in item.get("segments", [])) for item in idle_history))
            final_sources = bool(sessions) and all(final_source(item) for item in sessions)
            counter_refs_bound = all(bound(outcome[key]) for key in ("win_frame_evidence", "moves_remaining_evidence",
                                     "counter_extraction_evidence", "counter_observation_evidence") if key in outcome)
            progression_completion = reviewed_progression_completion(outcome, number)
            verified_terminal_refs = (outcome.get("result") == "win"
                                      and (outcome.get("all_goals_checked") is True or progression_completion)
                                      and bound(outcome.get("terminal_evidence"))
                                      and bound(outcome.get("home_evidence")) and final_sources
                                      and prior_refs_bound and history_refs_bound and counter_refs_bound)
            duplicate = identities[value["study_id"], number] > 1
            claimed_completed = value.get("status") == "completed"
            counted = claimed_completed and verified_terminal_refs and not duplicate
            completed += int(counted)
            status_note = ""
            if duplicate:
                status_note = " Duplicate native ledger identity; excluded from profile clear count."
                self.warnings.append(f"Native study {value['study_id']} level{number}: duplicate ledger identity.")
            elif claimed_completed and not verified_terminal_refs:
                status_note = " Terminal/source references incomplete; excluded from profile clear count."
                self.warnings.append(f"Native level{number}: completed assertion lacks terminal/final-source references.")
            target = value.get("target") if isinstance(value.get("target"), dict) else {}
            identity = (f"Level {number} · {value.get('status', 'unknown')}" + status_note
                        + "\n" + value["study_id"] + "\nPlay version " + str(target.get("version_code", "unknown"))
                        + " · attempt " + str(value.get("attempt_number", 1))
                        + "\nBoot " + str(target.get("boot_id", "unobserved"))
                        + " · host PID " + str(target.get("host_pid", "unobserved")))
            grid = opening.get("grid") if isinstance(opening.get("grid"), dict) else {}
            opening_text = (str(opening.get("moves", "unknown")) + " moves · " + stringify(opening.get("goals", {}))
                            + " · " + str(opening.get("columns", grid.get("cols", grid.get("columns", "?"))))
                            + "×" + str(opening.get("rows", grid.get("rows", "?")))
                            + " · " + str(opening.get("active_cells", grid.get("active_cells", "?"))) + " active")
            action_count = len(value.get("accepted_actions", []))
            blocked_count = len(value.get("blocked_requests", []))
            preflight_count = len(value.get("preflight_abstentions", []))
            no_debit_count = len(value.get("non_debit_requests", []))
            observed_count = len(value.get("observed_discontinuities", []))
            action_text = (f"{action_count} reviewed accepted; {no_debit_count} delivered without observed debit; "
                           f"{blocked_count} blocked; {preflight_count} preflight abstentions; "
                           f"{observed_count} unattributed observed counter transitions.")
            aids = value.get("aids") if isinstance(value.get("aids"), dict) else {}
            starters = value.get("starting_aids") if isinstance(value.get("starting_aids"), dict) else {}
            if "starting_boosters_selected" in aids:
                action_text += (" Selected starters " + str(aids["starting_boosters_selected"])
                                + "; in-level tools " + str(aids.get("in_level_tools_used", "unobserved"))
                                + "; continues " + str(aids.get("continues", "unobserved")) + ".")
            if starters.get("used"):
                action_text += " Starting-aid offer: " + str(starters.get("offer_label", "unobserved")) + "."
                if starters.get("numeric_stock_observed") is False and starters.get("numeric_debit_observed") is False:
                    action_text += " Numeric stock/debit unobserved."
                elif starters.get("numeric_stock_observed") is False:
                    action_text += " Numeric stock unobserved."
                elif starters.get("numeric_debit_observed") is False:
                    action_text += " Numeric debit unobserved."
            outcome_text = (str(outcome.get("moves_remaining", "unknown")) + " moves left; Home "
                            + str(outcome.get("home_level", "unknown")) + "; wallet "
                            + str(outcome.get("home_wallet", "unobserved"))) if outcome else "Outcome pending."
            if progression_completion:
                outcome_text += (" Completion reviewed from win and next Home; final HUD check not separately visible. "
                                 + outcome["goal_check_visibility_qualification"])
            sources = []
            for item in sessions:
                if not isinstance(item, dict):
                    continue
                receipt = item.get("receipt_snapshot") or item.get("receipt")
                source = "<strong>" + esc(item.get("status", "unknown")) + "</strong> · " + esc(item.get("session", "unknown"))
                if item.get("target_epoch"):
                    source += " · epoch " + esc(item["target_epoch"])
                if item.get("adb_server_port") is not None:
                    source += " · ADB server " + esc(item["adb_server_port"])
                if receipt:
                    source += " · " + self.link(receipt, "receipt")
                if item.get("error"):
                    source += "<br>" + esc(item["error"])
                if item.get("provisional"):
                    source += "<br>Provisional recording/recovery state."
                for index, segment in enumerate(item.get("segments", []), 1):
                    if not isinstance(segment, dict):
                        continue
                    source += ("<br>" + evidence_link(segment, "MP4 chunk " + str(index))
                               + " · SHA256 " + esc(str(segment.get("sha256", "unknown"))[:12]))
                    if segment.get("recovered_after_error"):
                        source += " · recovered after error"
                sources.append(source)
            for item in idle_history if isinstance(idle_history, list) else []:
                if not isinstance(item, dict):
                    continue
                source = ("<details><summary>Zero-input source history · " + esc(item.get("session"))
                          + " · " + esc(item.get("status")) + "</summary><p>"
                          + self.link(item.get("receipt_snapshot"), "Retained ERROR receipt")
                          + " · excluded from accepted-action source coverage.</p>")
                if item.get("pending"):
                    source += "<p>Pending clip remains unrecovered; recording is unresolved.</p>"
                for chunk, segment in enumerate(item.get("segments", []), 1):
                    source += evidence_link(segment, "Retained MP4 chunk " + str(chunk)) + " "
                sources.append(source + "</details>")
            links = [self.link(str(path), "Action/outcome JSON"), evidence_link(opening.get("evidence"), "Opening"),
                     evidence_link(outcome.get("terminal_evidence"), "Terminal"),
                     evidence_link(outcome.get("home_evidence"), "Home"),
                     evidence_link(outcome.get("moves_remaining_evidence"), "Decoded counter/goal frame"),
                     evidence_link(outcome.get("counter_extraction_evidence"), "Frame extraction")]
            history = []
            for ref in priors if isinstance(priors, list) else []:
                if not bound(ref):
                    history.append("<p>Prior attempt reference missing or changed; retained source cannot be verified.</p>")
                    continue
                prior = self.read_json(self.local(ref["file"]))
                prior_target = prior.get("target") if isinstance(prior.get("target"), dict) else {}
                caption = ("Prior attempt " + str(prior.get("attempt_number", "unknown")) + " · "
                           + str(prior.get("status", "unknown")) + " · contributes no completion")
                detail = ("<details><summary>" + esc(caption) + "</summary><p>"
                          + evidence_link(ref, "Prior action/outcome JSON") + " · "
                          + esc(len(prior.get("accepted_actions", []))) + " reviewed accepted actions; boot "
                          + esc(prior_target.get("boot_id", "unobserved")) + "</p>")
                for old_source in prior.get("video_sessions", []):
                    if not isinstance(old_source, dict):
                        continue
                    detail += "<p>" + esc(old_source.get("session")) + " · " + esc(old_source.get("status"))
                    if old_source.get("provisional"):
                        detail += " · unresolved/provisional recovery"
                    detail += " · " + self.link(old_source.get("receipt_snapshot") or old_source.get("receipt"), "receipt")
                    for chunk, segment in enumerate(old_source.get("segments", []), 1):
                        detail += " · " + evidence_link(segment, "MP4 chunk " + str(chunk))
                    detail += "</p>"
                history.append(detail + "</details>")
            table.append("<tr><td>" + esc(identity).replace("\n", "<br>") + "</td><td>" + esc(opening_text)
                         + "</td><td>" + esc(action_text) + "<br>" + " · ".join(filter(None, links))
                         + "".join(history) + "</td><td>" + esc(outcome_text) + "</td><td>" + "<hr>".join(sources) + "</td></tr>")
        navigation = self.evidence / "ADBBlueStacks/NativeCampaign/Navigation.json"
        count_scope = ("The primary metric uses only the explicitly selected union's audited rows, with duplicate levels counted once. "
                       if union_selected else "These rows do not change the primary unique-level metric. ")
        contents = ("<h2 id='native'>Separate native profile</h2><p>" + str(completed)
                    + " manually completed native-profile rows. " + count_scope
                    + "The original journal tables and verified browser-copy count remain separate. Repeated clears of already covered levels stay separate. "
                    "This table checks ledger identity, retained receipt finality and terminal/source hashes, not the win inside pixels.</p>"
                    "<p>BlueStacks guest captures and AI-assisted reviews retain their own profile/version. "
                    "Encoded time is not exact Android game presentation timing. ERROR/recovered and active sources retain their qualifications; "
                    "Artifact integrity is not a decoder, freshness, sound or human-difficulty test.</p>")
        if navigation.is_file():
            contents += "<p>" + self.link(str(navigation), "Profile/navigation interactions and source history") + "</p>"
        contents += ("<div class='scroll'><table><thead><tr><th>Native profile/level</th><th>Opening</th>"
                     "<th>Reviewed actions/evidence</th><th>Outcome</th><th>Separate native sources</th>"
                     "</tr></thead><tbody>" + "".join(table) + "</tbody></table></div>")
        return contents, {"level_rows": len(rows), "completed_profile_rows": completed}

    def build(self, blocker_override=None):
        self.evidence.mkdir(parents=True, exist_ok=True)
        self.output.parent.mkdir(parents=True, exist_ok=True)
        levels, completed = self.levels()
        coverage = self.selected_coverage(completed)
        union_selected = coverage["authority"] == "audited_cross_profile_union"
        prior_levels = self.prior_attempt_evidence()
        journals = [(self.evidence / "Actions.jsonl", "")]
        windows = self.evidence / "Windows"
        if (windows / "Actions.jsonl").is_file():
            journals.append((windows / "Actions.jsonl", "Windows"))
        actions = [self.source_record(row, prefix, path)
                   for path, prefix in journals for row in self.read_jsonl(path)]
        actions.sort(key=lambda row: str(row.get("utc", "")))
        visual_path = windows / "VisualDecisions.jsonl"
        visual = self.visual_decisions(visual_path) if visual_path.is_file() else []
        visual_groups = self.visual_groups(visual)
        setup = [(path, self.read_json(path)) for path in sorted((self.evidence / "Setup").glob("*.json"))]
        export_manifest = self.evidence / "Setup/VideoReviewExports.json"
        review_exports = self.review_exports(export_manifest)
        video_states = [(path, self.read_json(path)) for path in sorted(self.evidence.glob("VideoState*.json"))]
        for path in sorted({*windows.glob("VideoState*.json"), *windows.glob("VideoSession*.json")}):
            video_states.append((path, self.source_record(self.read_json(path), "Windows")))
        findings_path = self.evidence / "Findings.json"
        findings = self.read_json(findings_path) if findings_path.exists() else {}
        blocker = blocker_override or findings.get("blocker_status") or (
            "No current blocker status has been entered in Findings.json. "
            "Fresh Google Play AVD access is under investigation; inspect the latest setup receipts."
            if not completed else "No current blocker status has been entered in Findings.json.")
        captures = []
        seen = set()

        def add_capture(value, label, row, category, note=""):
            path = self.local(value)
            if not path or not path.is_file():
                self.warnings.append(f"Capture {value!r} is missing or outside the evidence directory.")
                return
            if path in seen:
                return
            seen.add(path)
            captures.append((path, label, row, category, note))

        for path, data in setup:
            if data.get("screenshot"):
                protected = data.get("preexistingInstall") is True
                category = "Protected existing save" if protected else "Setup and access"
                label = "Existing installation snapshot" if protected else path.stem
                note = ("Reported Level 890 owner save. Read-only snapshot; excluded from fresh levels 1–100."
                        if protected else "Setup receipt; no level completion asserted.")
                screenshot = data["screenshot"]
                if isinstance(screenshot, dict):
                    screenshot = screenshot.get("file")
                add_capture(screenshot, label, data, category, note)
        labels = {self.action_key(row): row.get("label") for row in actions
                  if row.get("phase") == "before" and row.get("action_id")}
        for row in actions:
            if row.get("phase") == "capture" and row.get("file"):
                filename_label = re.sub(r"^\d{8}T\d{6}_\d{9}_", "", Path(row["file"].replace("\\", "/")).stem)
                label = row.get("label") or labels.get(self.action_key(row)) or filename_label
                category = self.category(label, row.get("category"))
                if row.get("_source") == "Windows":
                    category = "Windows host · " + category
                add_capture(row["file"], label, row, category)
        for row in visual:
            files = [row.get("file")] if row.get("phase") == "visual_capture" else []
            files += [self.visual_sample_file(row, key) for key in ("before", "after")]
            for value in filter(None, files):
                add_capture(value, row.get("label") or "Visual helper " + str(row.get("phase")), row,
                            "Windows host · Visual helper captures",
                            "Screenshot-only helper evidence; not a completion or accepted-input assertion.")
        for path in sorted((self.evidence / "Setup").glob("*.png")):
            if path not in seen:
                add_capture(str(path), path.name, {}, "Setup and access", "No linked JSON screenshot receipt.")
        for folder, prefix in ((self.evidence / "Screens", ""), (windows / "Screens", "Windows")):
            for path in sorted(folder.glob("*.png")):
                if path not in seen:
                    add_capture(str(path), path.name, {"_source": prefix},
                                ("Windows host · " if prefix else "") + "Unjournaled captures",
                                "No matching capture action; coverage gap.")
                    self.warnings.append(f"{path.relative_to(self.evidence)}: no matching capture action.")
        afters = {self.action_key(row): row for row in actions
                  if row.get("phase") == "after" and row.get("action_id")}
        inputs = [row for row in actions if row.get("phase") == "before"]
        for row in inputs:
            if self.action_key(row) not in afters:
                helper = self.matching_visual_group(row, visual_groups)
                note = ("no after receipt in Actions.jsonl; separate helper screenshot observations are linked and require review."
                        if helper else "no after receipt; outcome unknown.")
                self.warnings.append(f"{row.get('_journal')}, input {row.get('action_id', '?')}: {note}")
        segment_receipts = {}
        received = set()
        recording_errors = set()
        for statepath, state in video_states:
            state_name = str(statepath.relative_to(self.evidence)).replace("\\", "/")
            error_key = state.get("_source", "Android"), state.get("session"), state.get("error")
            if state.get("error") and error_key not in recording_errors:
                recording_errors.add(error_key)
                self.warnings.append(f"{state_name}: recording error: {state['error']}")
            if state.get("pending"):
                self.warnings.append(f"{state_name}: pending segment has not been finalized/recovered.")
            state_segments = [state] if state.get("_source") == "Windows" and state.get("file") else state.get("segments", [])
            if not isinstance(state_segments, list):
                self.warnings.append(f"{state_name}: segments must be a list.")
                continue
            for segment in state_segments:
                if not isinstance(segment, dict):
                    self.warnings.append(f"{state_name}: invalid segment receipt.")
                    continue
                path = self.local(segment.get("file"))
                if path:
                    received.add(path)
                receipt = {**state, **segment}
                candidate = segment.get("file", ""), state_name, receipt
                key = path or (state_name, segment.get("file", ""))
                previous = segment_receipts.get(key)
                # VideoState is the current snapshot; VideoSession retains history.
                # Prefer an ended receipt when snapshots overlap and list each file once.
                if previous is None or (bool(receipt.get("ended_utc")), bool(receipt.get("sha256"))) >= (
                        bool(previous[2].get("ended_utc")), bool(previous[2].get("sha256"))):
                    segment_receipts[key] = candidate
                if not path or not path.is_file():
                    self.warnings.append(f"{state_name}: recording receipt points to a missing local file.")
                elif state.get("_source") == "Windows" and state.get("status") in ("starting", "recording"):
                    self.warnings.append(f"{state_name}: Windows host recording is active; the file is not a final artifact.")
        segments = list(segment_receipts.values())
        for folder, pattern, prefix in ((self.evidence / "Video", "*.mp4", ""),
                                        (windows, "*.mkv", "Windows"), (windows / "Video", "*.mkv", "Windows")):
            for path in sorted(folder.glob(pattern)):
                if path not in received:
                    segments.append((str(path.relative_to(self.evidence)), "No recording receipt", {"_source": prefix}))
                    self.warnings.append(f"{path.relative_to(self.evidence)}: local video has no recording receipt; inspect/recover it.")
        gaps = findings.get("known_gaps", [])
        if not isinstance(gaps, list):
            gaps = [gaps]
        coverage_gap = (f"{len(coverage['missing_levels'])} of 100 levels lack an audited completion in the selected unique-profile union."
                        if union_selected else
                        f"{100 - len(completed)} of 100 levels lack a documented completion in the manual registry.")
        gaps = [coverage_gap,
                "Captured access screens and a protected Level 890 snapshot do not establish fresh-player progression.",
                "Video and action receipts do not prove that an input was accepted; visible results require review.",
                *map(stringify, gaps)]
        budget_html = self.budget_chart(levels, completed)
        figure_receipt = self.evidence / "Derived/Progression/OpeningMoveLimits.json"
        figure_samples = self.read_json(figure_receipt).get("samples") if figure_receipt.is_file() else None
        figure_sample_count = len(figure_samples) if isinstance(figure_samples, list) else "unknown"
        native_html, native_summary = self.native_campaign(union_selected=union_selected)
        pieces = ["<!doctype html><html lang='en'><meta charset='utf-8'>",
                  "<meta name='viewport' content='width=device-width,initial-scale=1'>",
                  "<title>Match Villains · Review 237 evidence</title>", STYLE,
                  "<body><main><h1>Match Villains · player observation</h1>",
                  "<p>Local evidence index · generated " + esc(dt.datetime.now(dt.timezone.utc).isoformat(timespec="seconds")) + "</p>",
                  f"<div class='metric'><strong>{coverage['completed_level_count']} / 100</strong><span>"
                  + ("unique documented level completions" if union_selected else "documented level completions") + "</span></div>",
                  self.coverage_note(coverage),
                  "<div class='callout'><h2>Current blocker status</h2><p>" + esc(blocker) + "</p></div>",
                  "<nav><a href='#gallery'>Captures</a><a href='#actions'>Actions</a><a href='#visual'>Visual helper</a><a href='#video'>Video</a>"
                  "<a href='#levels'>Levels 1–100</a><a href='#native'>Native profile</a><a href='#budgets'>Move budgets</a><a href='#findings'>Findings</a><a href='#setup'>Setup</a><a href='#gaps'>Gaps</a></nav>",
                  native_html,
                  ("<p>The opening-budget chart and original level table use only the original <code>Levels.csv</code> registry ("
                   + str(len(completed)) + " completed levels). Native-profile budgets and outcomes remain in their separate ledgers.</p>"
                   if union_selected else ""),
                  budget_html,
                  ("<figure><a href='" + esc(self.href(self.evidence / "Derived/Progression/OpeningMoveLimits.png"))
                   + "'><img style='width:100%;height:auto' src='" + esc(self.href(self.evidence / "Derived/Progression/OpeningMoveLimits.png"))
                   + "' alt='Recorded opening move limits for the completed levels in this chart snapshot'></a>"
                   + "<figcaption>Exportable snapshot of " + esc(figure_sample_count)
                   + " recorded opening budgets; Continue moves are excluded. "
                   + self.link("Derived/Progression/OpeningMoveLimits.svg", "SVG") + " &middot; "
                   + self.link("Derived/Progression/OpeningMoveLimits.json", "Snapshot sources and plotted levels")
                   + ". This figure does not measure human difficulty or establish an adaptive formula.</figcaption></figure>"
                   if (self.evidence / "Derived/Progression/OpeningMoveLimits.png").is_file() else ""),
                  "<h2 id='gaps'>Errors and coverage gaps</h2><ul>" + "".join("<li>" + esc(x) + "</li>" for x in gaps + self.warnings) + "</ul>",
                  "<h2 id='gallery'>Capture gallery</h2><p>Categories organize labels only; they are not verified mechanic findings. "
                  "Native Android/ADB, LDPlayer, physical-device and Windows host per-window receipts retain their own identities. "
                  "Windows captures show the official Google Play Games on PC Android emulator through its host window.</p>"]
        for category in dict.fromkeys(entry[3] for entry in captures):
            pieces.append("<h3>" + esc(category) + "</h3><div class='gallery'>")
            for path, label, row, group, note in captures:
                if group != category:
                    continue
                url = esc(self.href(path))
                pieces.append(f"<figure><a href='{url}'><img loading='lazy' src='{url}' alt='{esc(label)}'></a>"
                              f"<figcaption><strong>{esc(label)}</strong><br>{esc(row.get('utc', 'Time not journaled'))}<br>"
                              f"{esc(self.context(row))}<br>Action: {esc(row.get('action_id') or 'none')}<br>{esc(note)}</figcaption></figure>")
            pieces.append("</div>")
        if not captures:
            pieces.append("<p>No retained screenshots.</p>")
        pieces.extend(["<h2 id='actions'>Action audit</h2>", "<p>" + str(len(inputs)) + " journaled input requests; "
                       + str(len(actions)) + " total journal records across " + str(len(journals)) + " sources. "
                       + " · ".join(self.link(str(path), ("Windows host journal" if prefix else "Native Android/ADB journal"))
                                    for path, prefix in journals) + "</p>",
                       "<div class='scroll'><table><thead><tr><th>UTC / target</th><th>ID / phase</th><th>Action / label</th><th>Coordinates / note / result</th></tr></thead><tbody>"])
        before_files = {self.action_key(row): row["file"] for row in actions
                        if row.get("phase") == "before_capture" and row.get("file")}
        for row in actions:
            if row.get("phase") == "capture":
                continue
            result = afters.get(self.action_key(row), {}) if row.get("phase") == "before" else row
            links = [self.link(row[key], key) for key in ("before", "file") if row.get(key)]
            if row.get("phase") == "before":
                if self.action_key(row) in before_files:
                    links.append(self.link(before_files[self.action_key(row)], "before capture"))
                if result.get("after") or result.get("file"):
                    links.append(self.link(result.get("after") or result["file"], "after"))
                visual_group = self.matching_visual_group(row, visual_groups)
                if visual_group:
                    if visual_group["decisions"]:
                        before = self.visual_sample_file(visual_group["decisions"][0], "before")
                        if before:
                            links.append(self.link(before, "helper decision screenshot"))
                    if visual_group["after"]:
                        after = self.visual_sample_file(visual_group["after"][-1], "after")
                        if after:
                            links.append(self.link(after, "helper observed-after screenshot"))
                    elif visual_group["captures"]:
                        links.append(self.link(visual_group["captures"][-1].get("file"), "last helper capture; outcome requires review"))
                    links.append("<a href='#visual'>Bounded helper audit</a>")
            details = [row.get("values"), row.get("point"), row.get("note"), row.get("result"),
                       row.get("error"), row.get("status")]
            pieces.append("<tr><td>" + esc(row.get("utc")) + "<br>" + esc(self.context(row)) + "</td><td>"
                          + esc(row.get("action_id") or row.get("session")) + "<br>" + esc(row.get("phase"))
                          + "<br>" + esc(row.get("_journal"))
                          + "</td><td>" + esc(row.get("action")) + "<br>" + esc(row.get("label")) + "</td><td>"
                          + "<br>".join(esc(stringify(x)) for x in details if x is not None and x != "")
                          + "<br>" + " · ".join(links) + "</td></tr>")
        pieces.append("</tbody></table></div>")
        pieces.extend(self.render_visual(visual, visual_groups, visual_path))
        pieces.append("<h2 id='video'>Video evidence</h2>"
                      "<p>Native Android screenrecord and Windows host per-window recordings are separate sources. "
                      "Receipt paths below are normalized for this index; each original receipt remains linked. "
                      "A Windows error/active receipt does not establish a continuous or finalized gameplay recording. "
                      "Windows Graphics Capture QPC values describe host compositor frames, not Android presentation timestamps. "
                      "Host timestamps, encoded frames and matching hashes do not by themselves certify content freshness.</p>")
        if export_manifest.is_file():
            pieces.append("<p>" + self.link(str(export_manifest), "Browser review export manifest")
                          + " · " + str(len(review_exports)) + " MP4 copies match their manifest source/output sizes and SHA-256 hashes. "
                          "Original MKVs remain canonical. Host sampling timestamps do not establish precise Android animation durations.</p>")
        if not video_states:
            pieces.append("<p>No video state receipts.</p>")
        for path, state in video_states:
            pieces.append("<details open><summary>" + esc(path.relative_to(self.evidence)) + " · " + esc(state.get("status", "unknown"))
                          + "</summary><pre>" + esc(json.dumps(state, ensure_ascii=False, indent=2)) + "</pre>"
                          + self.link(str(path), "Raw receipt") + "</details>")
        for value, state_name, receipt in segments:
            path = self.local(value)
            pieces.append("<p>" + self.link(value) + " · " + esc(state_name) + "<br>Receipt SHA-256: "
                          + esc(receipt.get("sha256", "none")) + "<br>"
                          + esc(self.context(receipt) if receipt.get("_source") == "Windows" else "Native Android screenrecord")
                          + " · Status: " + esc(receipt.get("status", "segment receipt; inspect source")) + "</p>")
            if path and path.is_file():
                export = review_exports.get(path)
                display_path = export["_output"] if export else path
                if export:
                    pieces.append("<p>" + self.link(str(display_path), "Verified MP4 browser review copy")
                                  + " · Stream copy; original MKV and receipt above are preserved.</p>")
                pieces.append(self.render_export_context(export))
                pieces.append("<video controls preload='none' src='" + esc(self.href(display_path)) + "'></video>")
                if path.suffix.lower() == ".mkv":
                    pieces.append("<p>Original MKV container: use the file link with a local video player if this browser cannot play it.</p>")
        if not segments:
            pieces.append("<p>No local video segments. A recorder start is not a completed recording.</p>")
        if (self.evidence / "Setup/WGCCaptureValidation.json").is_file():
            pieces.append("<p>" + self.link("Setup/WGCCaptureValidation.json", "Exact-window WGC capture validation")
                          + " &middot; Native Windows capture tests and retained failures have their own scope. "
                          "Compositor QPC advances and fresh readbacks do not establish Android presentation times "
                          "or full gameplay-content freshness.</p>")
        if (self.evidence / "Setup/AudioCaptureValidation.json").is_file():
            audio_tool = ROOT / "Verification/Tools/MatchVillains237/ProcessAudio/Program.cs"
            tool_link = (" <a href=\"" + esc(self.href(audio_tool)) + "\">Capture tool source</a>."
                         if audio_tool.is_file() else "")
            pieces.append("<p>" + self.link("Setup/AudioCaptureValidation.json", "Separate process-audio validation")
                          + " &middot; Exact game-process routing and non-silent smoke packets are verified; "
                          "content has not been auditioned. Existing videos remain video-only. The separate "
                          "campaign companion began during Level 14, so it does not provide full Level 14 audio "
                          "or a synchronized mux. Running WAV/CSV data remain provisional until a final receipt."
                          + tool_link + "</p>")
        pieces.extend([("<h2 id='levels'>Original profile registry · Levels 1–100</h2><p>" if union_selected
                        else "<h2 id='levels'>Levels 1–100</h2><p>") + self.link("Levels.csv", "Manual coverage registry")
                       + " · Existing rows are never overwritten by this generator. Blank fields remain unknown.</p>",
                       ("<p>" + self.link("ObservedLevels.json", "Reviewed per-level observation sidecar")
                        + " · Additional manual observations only; never used to count completions.</p>"
                        if (self.evidence / "ObservedLevels.json").is_file() else ""),
                       ("<p>" + self.link("CoverageAudit.json", "Artifact reconciliation report")
                        + " &middot; Snapshot of file/receipt checks only; manual screen review remains required. "
                        + ("The explicitly selected union rechecks this frozen audit's bindings; underlying source checks are not rerun here.</p>"
                           if union_selected else "This report is never used to count completions.</p>")
                        if (self.evidence / "CoverageAudit.json").is_file() else ""),
                       ("<p>" + self.link("HOTRComparison.json", "Current HOTR source comparison")
                        + " &middot; Source audit and proposed adaptations only; no runtime migration or native validation.</p>"
                        if (self.evidence / "HOTRComparison.json").is_file() else ""),
                       ("<p>" + self.link("FrameworkIntegrationRoadmap.json", "Requested framework: evidence, gaps and implementation roadmap")
                        + " &middot; Reference adaptations remain component proposals. Review253 implements and validates the configurable local event foundation; active event configuration/UI and automatic board bonuses remain pending.</p>"
                        if (self.evidence / "FrameworkIntegrationRoadmap.json").is_file() else ""),
                       ("<p>" + self.link("PublishedSupport.json", "Publisher rule library")
                        + " &middot; Published article summaries are separate from installed encounters and level completion. "
                        + self.link("Setup/PublishedExpansionReview.json", "Item expansion source review") + ".</p>"
                        if (self.evidence / "PublishedSupport.json").is_file() else ""),
                       "<div class='scroll'><table><thead><tr><th>Level</th><th>Status</th><th>Version / session / attempts</th>"
                       "<th>Opening / moves / goals / board</th><th>Obstacles / aids / result</th><th>Evidence / unknowns</th></tr></thead><tbody>"])
        for number in range(1, 101):
            row = levels.get(number, {})
            status = row.get("status", "pending") or "pending"
            if str(status).strip().lower() == "completed" and number not in completed:
                status += " · excluded from completed count"
            opening = self.link(row["opening_capture"], "opening") if row.get("opening_capture") else "Opening unknown"
            proof = self.link(row["completion_evidence"], "completion") if row.get("completion_evidence") else "No completion evidence"
            values = [str(number), esc(status), "<br>".join(esc(row.get(k)) for k in ("app_version", "session", "attempts")),
                      opening + "<br>" + "<br>".join(esc(row.get(k)) for k in ("moves_initial", "goals", "dimensions_and_mask")),
                      "<br>".join(esc(row.get(k)) for k in ("obstacles_and_layers", "aids", "moves_remaining", "reward")),
                       proof + "<br>" + "<br>".join(esc(row.get(k)) for k in ("video_links", "unknowns", "notes"))
                       + self.render_prior_attempts(prior_levels.get(number), review_exports)]
            pieces.append("<tr class='" + ("completed" if number in completed else "pending") + "'><td>"
                          + "</td><td>".join(values) + "</td></tr>")
        pieces.append("</tbody></table></div><h2 id='findings'>Manual findings</h2>")
        observations = findings.get("observations", [])
        if not isinstance(observations, list):
            observations = []
            pieces.append("<p class='missing'>Findings observations must be a list.</p>")
        if not observations:
            pieces.append("<p>No mechanic or event findings have been manually entered. "
                          "RNG, power recipes, move budgets, obstacles, timing, scaling and event rules remain unestablished.</p>")
        for finding in observations:
            if not isinstance(finding, dict):
                continue
            qualification = finding.get("qualification", "Unknown")
            if qualification not in QUALIFICATIONS:
                qualification = "Unknown (unrecognized qualification)"
            evidence = finding.get("evidence", [])
            evidence = evidence if isinstance(evidence, list) else [evidence]
            pieces.append("<article><h3>" + esc(finding.get("title", "Untitled finding")) + "</h3><p>"
                          + esc(finding.get("category", "Uncategorized")) + " · " + esc(qualification) + "</p><p>"
                          + esc(stringify(finding.get("summary", ""))) + "</p><p>"
                          + " · ".join(self.link(value) for value in evidence) + "</p></article>")
        pieces.append("<h2 id='setup'>Setup receipts</h2>")
        for path, value in setup:
            raw = json.dumps(value, ensure_ascii=False, indent=2)
            pieces.append("<details><summary>" + esc(path.name) + "</summary><pre>" + esc(raw[:16000])
                          + ("\n[Display truncated; open raw receipt.]" if len(raw) > 16000 else "")
                          + "</pre>" + self.link(str(path), "Raw receipt") + "</details>")
        for path in sorted((self.evidence / "Setup").glob("*.jsonl")):
            pieces.append("<p>" + self.link(str(path), "Setup journal: " + path.name) + "</p>")
        for path in sorted((self.evidence / "Setup").glob("*.log")):
            pieces.append("<p>" + self.link(str(path), "Setup log: " + path.name) + "</p>")
        pieces.append("<h2>Official publication references</h2><p>Published claims; these do not establish observed play.</p><ul>"
                      "<li><a href='https://play.google.com/store/apps/details?id=com.goodjobgames.matchvillains'>Android distribution · Google Play</a></li>"
                      "<li><a href='https://www.goodjobgames.com/games'>Publisher catalog · Good Job Games</a></li>"
                      "<li><a href='https://goodjobgames.helpshift.com/hc/en/5-match-villains/'>Official Help &amp; Support · publisher knowledge base</a></li>"
                      "<li><a href='https://apps.apple.com/us/app/match-villains/id6479752688'>iOS publication/history · separate platform</a></li></ul>"
                      "<p>Heart of the Rain source, art, save data, and gameplay are not modified by this index generator. "
                      "This artifact is documentation, not a Unity/device test result.</p></main></body></html>")
        with tempfile.NamedTemporaryFile("w", encoding="utf-8", dir=self.output.parent,
                                         prefix=self.output.name + ".", suffix=".tmp", delete=False) as handle:
            handle.write("\n".join(pieces))
            temporary = handle.name
        os.replace(temporary, self.output)
        source_counts = {str(path.relative_to(self.evidence)).replace("\\", "/"):
                         {"journal_records": sum(row.get("_journal") == str(path.relative_to(self.evidence)).replace("\\", "/") for row in actions),
                          "input_requests": sum(row.get("_journal") == str(path.relative_to(self.evidence)).replace("\\", "/") for row in inputs)}
                         for path, _ in journals}
        return {"output": str(self.output), "completed_levels": coverage["completed_level_count"], "requested_levels": 100,
                "original_registry_completed_levels": len(completed), "unique_coverage": coverage,
                "input_requests": len(inputs), "journal_records": len(actions), "captures": len(captures),
                "visual_helper_records": len(visual),
                "visual_helper_decisions": sum(row.get("phase") == "decision" for row in visual),
                "visual_helper_stops": sum(row.get("phase") == "stopped" for row in visual),
                "verified_browser_review_copies": len(review_exports),
                "video_files_listed": len(segments), "sources": source_counts,
                "separate_native_profile": native_summary, "warnings": self.warnings}


STYLE = """<style>
:root{color-scheme:dark}*{box-sizing:border-box}body{margin:0;background:#111b24;color:#e7eef3;font:15px/1.5 system-ui,sans-serif}
main{max-width:1500px;margin:auto;padding:28px}h1{font-size:30px}h2{margin-top:36px}h3{margin-top:24px}
a{color:#90d9e8}nav{display:flex;flex-wrap:wrap;gap:18px;margin:24px 0}p{max-width:1100px}
.metric{display:flex;gap:24px;align-items:center;padding:20px;background:#223946;border-radius:12px}
.metric strong{font-size:38px}.callout{border-left:5px solid #d9b56d;background:#29333b;padding:1px 20px 8px;margin-top:24px}
.gallery{display:grid;grid-template-columns:repeat(auto-fill,minmax(240px,1fr));gap:20px}figure{margin:0;background:#21303b;padding:12px;border-radius:8px}
img{width:100%;height:420px;object-fit:contain;background:#0b1117}figcaption{overflow-wrap:anywhere;font-size:13px;margin-top:10px}
.scroll{overflow:auto}table{border-collapse:collapse;width:100%;font-size:13px}th,td{border:1px solid #3b4c5a;padding:9px;text-align:left;vertical-align:top;min-width:90px;overflow-wrap:anywhere}
th{background:#253e4a}.completed{background:#183f38}.missing{color:#ffb798}pre{white-space:pre-wrap;overflow-wrap:anywhere;font-size:12px;background:#16232d;padding:14px}
details{margin:12px 0}summary{cursor:pointer}video{max-width:100%;width:450px;max-height:620px;background:#080e13}article{border-top:1px solid #3b4c5a}
</style>"""


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--evidence", type=Path, default=DEFAULT_EVIDENCE)
    parser.add_argument("--output", type=Path, help="defaults to EVIDENCE/Comparison.html")
    parser.add_argument("--blocker-status", help="explicit reviewer-entered status overriding Findings.json")
    args = parser.parse_args()
    output = args.output or args.evidence / "Comparison.html"
    print(json.dumps(Review(args.evidence, output).build(args.blocker_status), ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
