"""Streamcopy explicit finalized campaign sessions into verified browser MP4s.

Preserves raw movies. No game/window/device calls. A verified export establishes
container integrity only; original host-sampling limitations still apply.
"""
from __future__ import annotations

import argparse
import csv
import datetime as dt
import json
import math
import os
from pathlib import Path
import re
import struct
import subprocess
import tempfile

from audit_campaign import (DEFAULT, SESSION, PRINTWINDOW_BACKEND, WGC_BACKEND, RESIZE_ERROR,
                            digest, local, timestamp, validate_wgc_native, wgc_resize_error,
                            parse_wgc_qpc_age_error, write_report)


def run(command):
    result = subprocess.run(command, capture_output=True, text=True,
                            creationflags=(0x4000 | 0x08000000) if os.name == "nt" else 0)
    if result.returncode:
        raise RuntimeError(result.stderr.strip() or "Process failed")
    return result.stdout


def probe(path):
    return json.loads(run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-count_packets",
                           "-show_entries", "stream=codec_name,width,height,pix_fmt,r_frame_rate,avg_frame_rate,time_base,nb_frames,nb_read_packets,duration:format=duration",
                           "-of", "json", str(path)]))


def mp4_atoms(path):
    names = []
    total = path.stat().st_size
    with path.open("rb") as stream:
        offset = 0
        while offset < total:
            stream.seek(offset)
            head = stream.read(8)
            if len(head) != 8:
                raise ValueError("Truncated MP4 atom")
            size, kind = struct.unpack(">I4s", head)
            header = 8
            if size == 1:
                extended = stream.read(8)
                if len(extended) != 8:
                    raise ValueError("Truncated extended MP4 atom")
                size = struct.unpack(">Q", extended)[0]
                header = 16
            elif size == 0:
                size = total-offset
            if size < header or offset+size > total:
                raise ValueError("Invalid MP4 atom extent")
            names.append(kind.decode("ascii", errors="replace"))
            offset += size
    return names


def source_integrity(root, sid, allow_interrupted=False, *, qpc_age_review=None):
    if not SESSION.fullmatch(sid):
        raise ValueError("Session identifier must be explicit")
    receipt_path = local(root, f"Windows/VideoSession_{sid}.json")
    receipt = json.loads(receipt_path.read_text(encoding="utf-8-sig"))
    backend=receipt.get("recording_backend")
    resize=(receipt.get("status")=="error" and
            (backend==PRINTWINDOW_BACKEND and receipt.get("error")==RESIZE_ERROR or
             backend==WGC_BACKEND and wgc_resize_error(receipt.get("error"))))
    publication=(receipt.get("status")=="error" and backend==WGC_BACKEND and receipt.get("wrapper_failure_kind")=="state_publication")
    age=(receipt.get("status")=="error" and backend==WGC_BACKEND and isinstance(qpc_age_review,dict)
         and parse_wgc_qpc_age_error(receipt.get("error")) is not None)
    if qpc_age_review is not None and not age:
        raise ValueError("QPC-age review requires the exact advancing-but-too-old WGC ERROR source")
    interrupted=bool(resize or publication or age)
    if (receipt.get("session")!=sid or backend not in (PRINTWINDOW_BACKEND,WGC_BACKEND)
        or receipt.get("status")!="stopped" and not (allow_interrupted and interrupted)
        or type(receipt.get("ffmpeg_exit_code")) is not int or receipt["ffmpeg_exit_code"]!=0
        or receipt.get("forced_stop") or receipt.get("forced_owned_process_stop")
        or receipt.get("status")=="stopped" and receipt.get("error")):
        raise ValueError("Source is not finalized or lacks explicit permission for a reviewed interrupted part")
    frames=receipt.get("sampled_frames")
    if type(frames) is not int or frames<=0 or receipt.get("frames_reported") is not True:
        raise ValueError("Source has no validated nonempty frame progress")
    fps=receipt.get("nominal_fps")
    if type(fps) not in (int,float) or not math.isfinite(fps) or fps<=0:
        raise ValueError("Source nominal frame rate is invalid")
    source = local(root, "Windows/"+receipt.get("file", ""))
    source_hash = digest(source)
    if source.name != sid+".mkv" or source_hash != receipt.get("sha256") or source.stat().st_size != receipt.get("bytes"):
        raise ValueError("Source movie does not match the final receipt")
    timing_path=None;rows=[];qualifications=[];native=None
    timing=receipt.get("timing_sidecar")
    if timing:
        timing_path=local(root,"Windows/"+timing)
        if digest(timing_path)!=receipt.get("timing_sidecar_sha256"):
            raise ValueError("Source timing CSV hash differs from final receipt")
        with timing_path.open(encoding="utf-8-sig",newline="") as handle:rows=list(csv.DictReader(handle))
        if len(rows)!=frames or len(rows)!=receipt.get("timing_sidecar_rows"):
            raise ValueError("Source timing row count differs from sampled frames")
        previous=None
        for index,row in enumerate(rows):
            end=float(row["capture_end_monotonic"])
            if int(row["sample_index"])!=index or not math.isfinite(end) or previous is not None and end<previous:
                raise ValueError("Source timing sample indices/monotonic order are invalid")
            previous=end
    elif interrupted or backend==WGC_BACKEND:
        raise ValueError("Interrupted/WGC source requires its finalized timing CSV")
    else:qualifications.append("Legacy source has no per-frame host timing CSV; encoded time is not action UTC.")
    if backend==WGC_BACKEND:
        required={"sample_index","capture_start_monotonic","capture_end_monotonic","capture_end_utc",
                  "capture_start_elapsed_seconds","capture_end_elapsed_seconds","pipe_written_elapsed_seconds",
                  "encoded_time_seconds","wgc_qpc_seconds","wgc_age_seconds"}
        if (receipt.get("capture_backend")!="wgc" or receipt.get("forced_owned_process_stop") is not False
            or receipt.get("native_ready_receipt")!=f"WGCReady_{sid}.json"
            or receipt.get("native_final_receipt")!=f"WGCNativeSession_{sid}.json"
            or not rows or not required.issubset(rows[0])):
            raise ValueError("WGC source lacks the released canonical adapter/ready/native/QPC contract")
        native=validate_wgc_native(root,dict(receipt,crop=receipt.get("verified_client_crop")),source,timing_path,rows,
            native_path="Windows/"+receipt["native_final_receipt"],ready_path="Windows/"+receipt["native_ready_receipt"],
            native_sha256=receipt.get("native_final_receipt_sha256"),ready_sha256=receipt.get("native_ready_sha256"),
            allow_resize_error=bool(allow_interrupted and resize),allow_publication_error=bool(allow_interrupted and publication),
            qpc_age_review=qpc_age_review if allow_interrupted and age else None)
        qualifications.append(native["qualification"])
    if interrupted:
        qualifications.append("ROOT-EXPLICIT interrupted source export. Original adapter ERROR is retained; this copy does not establish a successful stop, complete attempt or continuous coverage.")
    if receipt.get("content_quality"):qualifications.append(str(receipt["content_quality"]))
    return dict(receipt=receipt,receipt_path=receipt_path,source=source,source_hash=source_hash,
                timing_path=timing_path,frames=frames,interrupted=interrupted,wgc_native=native,qualifications=qualifications)


def campaign_context(root,level,sid,failed_attempt=None):
    if level is None:
        if failed_attempt is not None:raise ValueError("Failed-attempt selection requires an explicit campaign level")
        return {}
    if type(level) is not int or not 1<=level<=100:raise ValueError("Level must be1..100")
    observed_path=local(root,"ObservedLevels.json")
    observed=json.loads(observed_path.read_text(encoding="utf-8-sig"))
    matches=[row for row in observed["levels"] if row.get("level")==level]
    if len(matches)!=1:
        raise ValueError("Campaign level is not unique in the ledger")
    if failed_attempt is None and (matches[0].get("status")!="completed" or matches[0].get("completion_confirmed") is not True):
        raise ValueError("Campaign export requires one explicitly completed ledger level; ongoing levels excluded")
    level_row=matches[0]
    if failed_attempt is not None:
        if type(failed_attempt) is not int or failed_attempt<1:raise ValueError("Positive failed-attempt number required")
        prior=[row for row in level_row.get("prior_attempts",[]) if row.get("attempt")==failed_attempt]
        if (len(prior)!=1 or prior[0].get("status")!="failed" or prior[0].get("completion_confirmed") is not False
            or prior[0].get("outcome",{}).get("result")!="loss" or prior[0].get("outcome",{}).get("primary_agent_confirmed") is not True):
            raise ValueError("Explicit failed-attempt export requires a uniquely confirmed retained prior loss")
        attempts=[(prior[0],"prior_failed_attempt")]
    else:attempts=[(level_row,"completed_attempt")]+[(row,"prior_attempt") for row in level_row.get("prior_attempts",[])]
    found=[]
    for attempt,role in attempts:
        parts=attempt.get("recording_parts") or [attempt.get("recording",{})]
        for ordinal,part in enumerate(parts,1):
            if part.get("session")==sid:
                evidence=([part["content_quality_evidence"]] if isinstance(part.get("content_quality_evidence"),str) else [])
                evidence+=part.get("supplemental_content_quality_evidence",[])
                proofs=[]
                for name in dict.fromkeys(evidence):
                    proof=local(root,name)
                    proofs.append(dict(file=str(proof.relative_to(root)),sha256=digest(proof),bytes=proof.stat().st_size))
                found.append(dict(level=level,attempt=attempt.get("attempt",1),attempt_status=attempt.get("status"),
                    level_registry_status=level_row.get("status"),explicit_prior_loss_selection=failed_attempt is not None,
                    role=role,recording_part=ordinal if attempt.get("recording_parts") else None,
                    recording_parts=len(parts),ledger_scope=part.get("scope"),ledger_content_quality=part.get("content_quality"),
                    qpc_age_review=part.get("qpc_age_review"),
                    recording_gaps_in_attempt=len(attempt.get("recording_gaps",[])),continuous_coverage_claimed=False,
                    content_quality_evidence=proofs,
                    association_scope="Ledger association only; this media export does not establish campaign completion or the outcome of this individual part.",
                    ledger_snapshot_sha256=digest(observed_path)))
    if len(found)!=1:raise ValueError("Session is not a unique retained recording of the selected completed level/attempt")
    return found[0]


def export(root, sid, level=None, *, event=None, failed_attempt=None, allow_interrupted=False, existing_entry=None):
    if event is not None and (level is not None or not re.fullmatch(r"[A-Za-z][A-Za-z0-9_-]{0,63}",event)):
        raise ValueError("Explicit event label must be distinct from campaign-level association")
    association=campaign_context(root,level,sid,failed_attempt)
    checked=source_integrity(root,sid,allow_interrupted,qpc_age_review=association.get("qpc_age_review"))
    receipt,receipt_path,source,source_hash=(checked[key] for key in ("receipt","receipt_path","source","source_hash"))
    before = probe(source)
    stream = before["streams"][0]
    if stream.get("codec_name") != "h264" or stream.get("pix_fmt") != "yuv420p":
        raise ValueError("Source does not have the validated browser-compatible codec")
    client=receipt.get("client_size")
    if (not isinstance(client,list) or len(client)!=2 or any(type(v) is not int or v<=0 for v in client)
        or [stream.get("width"),stream.get("height")]!=[(v+1)//2*2 for v in client]):
        raise ValueError("Encoded source dimensions differ from its verified padded client geometry")
    frames = int(stream["nb_read_packets"])
    if frames <= 0 or frames != receipt.get("sampled_frames"):
        raise ValueError("Source packet count differs from recorded sample count")
    destination = root/"Windows/Review"/(sid+".mp4")
    destination.parent.mkdir(parents=True, exist_ok=True)
    newly_created = not destination.exists()
    if not newly_created and (not existing_entry or existing_entry.get("source_sha256")!=source_hash
                              or existing_entry.get("output_sha256")!=digest(destination)):
        raise ValueError("Existing MP4 lacks matching retained provenance; preserving it without blessing or overwriting")
    temporary = None
    try:
        if newly_created:
            fd, name = tempfile.mkstemp(prefix=sid+"_", suffix=".mp4", dir=destination.parent)
            os.close(fd)
            temporary = Path(name)
            # Only this newly created empty temporary output can be overwritten.
            run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-nostdin", "-threads", "1", "-i", str(source),
                 "-map", "0:v:0", "-c:v", "copy", "-an", "-movflags", "+faststart", "-y", str(temporary)])
        candidate = temporary or destination
        after = probe(candidate)
        output_stream = after["streams"][0]
        for key in ("codec_name", "width", "height", "pix_fmt"):
            if stream[key] != output_stream[key]:
                raise ValueError("Output stream changed "+key)
        if int(output_stream["nb_read_packets"]) != frames or int(output_stream["nb_frames"]) != frames:
            raise ValueError("Output lost or added frames")
        tolerance = 1/float(receipt["nominal_fps"])+.002
        difference = float(after["format"]["duration"])-float(before["format"]["duration"])
        if abs(difference) > tolerance:
            raise ValueError("Output encoded duration differs beyond container rounding")
        atoms = mp4_atoms(candidate)
        if "moov" not in atoms or "mdat" not in atoms or atoms.index("moov") > atoms.index("mdat"):
            raise ValueError("Output lacks faststart atom order")
        if digest(source) != source_hash:
            raise ValueError("Source changed during export")
        if temporary:
            if destination.exists():
                raise ValueError("Destination appeared during export; preserving both existing files")
            temporary.rename(destination)
            temporary = None
        qualification=list(checked["qualifications"])
        for key in ("ledger_scope","ledger_content_quality"):
            if association.get(key):qualification.append(association[key])
        return dict(session=sid, observed_level_session=level, event_label=event,
                    association_kind="event" if event else "campaign" if level is not None else "unassigned_session",
                    campaign_association=association or None, source=str(source.relative_to(root)),
                    source_receipt=str(receipt_path.relative_to(root)), source_sha256=source_hash,
                    source_receipt_sha256=digest(receipt_path),source_final_status=receipt["status"],source_error=receipt.get("error",""),
                    source_recording_backend=receipt["recording_backend"],interrupted_source=checked["interrupted"],
                    root_explicit_interrupted_export=bool(allow_interrupted and checked["interrupted"]),
                    source_qualifications=qualification,wgc_native=checked["wgc_native"],
                    source_bytes=source.stat().st_size, output=str(destination.relative_to(root)),
                    output_sha256=digest(destination), output_bytes=destination.stat().st_size,
                    stream_copy=True, reencoded=False, faststart_verified=True, mp4_top_level_atoms=atoms,
                    source_probe=before, output_probe=after, video_frame_count=frames,
                    frame_count_method="Video packet count in both containers, cross-checked with MP4 nb_frames and source sampled_frames; no decoding.",
                    encoded_duration_difference_seconds=difference, duration_tolerance_seconds=tolerance,
                    scope="Windows host samples from the named source backend, not native Android presentation timing; no pixel-freshness, continuous-coverage or gameplay-completion claim.",
                    video_only=True,continuous_coverage_claimed=False,
                    host_frame_timing_sidecar_sha256=receipt.get("timing_sidecar_sha256"),
                    host_frame_timing_sidecar=("Windows/"+receipt["timing_sidecar"]) if receipt.get("timing_sidecar") else None)
    finally:
        if temporary and temporary.is_file():
            temporary.unlink()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--evidence", type=Path, default=DEFAULT)
    parser.add_argument("--session", action="append",default=[],help="Explicit SESSION or LEVEL:SESSION; repeat for finalized movies")
    parser.add_argument("--event",action="append",default=[],help="Explicit EVENT_LABEL:SESSION; no campaign completion association")
    parser.add_argument("--failed-attempt",action="append",default=[],metavar="LEVEL:ATTEMPT:SESSION",
                        help="Explicit confirmed prior loss only; may belong to an ongoing level, never the active retry")
    parser.add_argument("--allow-interrupted",action="append",default=[],metavar="SESSION",
                        help="ROOT-explicit permission for this finalized geometry/publication/hash-bound QPC-age error part only; repeat exact IDs")
    args = parser.parse_args()
    root = args.evidence.resolve()
    manifest = root/"Setup/VideoReviewExports.json"
    result = json.loads(manifest.read_text(encoding="utf-8-sig")) if manifest.is_file() else {"exports": []}
    by_session = {item["session"]: item for item in result["exports"]}
    requests=[]
    for value in args.session:
        level_text,separator,sid=value.partition(":")
        requests.append(dict(sid=sid if separator else value,level=int(level_text) if separator else None,event=None,failed_attempt=None))
    for value in args.event:
        event,separator,sid=value.partition(":")
        if not separator:parser.error("event must be EVENT_LABEL:SESSION")
        requests.append(dict(sid=sid,level=None,event=event,failed_attempt=None))
    for value in args.failed_attempt:
        fields=value.split(":")
        if len(fields)!=3:parser.error("failed attempt must be LEVEL:ATTEMPT:SESSION")
        requests.append(dict(sid=fields[2],level=int(fields[0]),event=None,failed_attempt=int(fields[1])))
    if not requests:parser.error("at least one explicit --session or --event is required")
    selected={item["sid"] for item in requests}
    if len(selected)!=len(requests):parser.error("select each session once with one association")
    interrupted=set(args.allow_interrupted)
    if not interrupted.issubset(selected) or any(not SESSION.fullmatch(sid) for sid in interrupted):
        parser.error("interrupted permission must name an explicitly selected canonical session")
    added = []
    for request in requests:
        sid=request["sid"]
        item=export(root,sid,request["level"],event=request["event"],failed_attempt=request["failed_attempt"],allow_interrupted=sid in interrupted,
                    existing_entry=by_session.get(sid))
        by_session[sid] = item
        added.append(dict(session=sid,frames=item["video_frame_count"],output=item["output"],source_status=item["source_final_status"],event=item["event_label"]))
        result.update(updated_utc=dt.datetime.now(dt.timezone.utc).isoformat(), status="verified",
                  scope="Verified video-only review containers from explicit finalized PrintWindow/WGC sources. ROOT-explicit geometry, publication or hash-bound QPC-age interrupted parts retain ERROR/native status and qualifications; event and failed-attempt associations are separate. Raw sources and legacy black-gdigrab rejection are preserved.",
                  processing="Sequential below-normal-priority verified H.264 streamcopy plus faststart; no reencoding/window/device/input calls.",
                  timing_limit="Per-frame host CSVs, where present, map nominal encoded positions to host samples. Native Android presentation times remain unknown.",
                  coverage_limit="No pixel-content freshness, continuous coverage, full-attempt recording or gameplay-completion certification. See each source status/qualification and the campaign ledger.",
                  exports=[by_session[key] for key in sorted(by_session)])
        write_report(manifest,result)  # Preserve each verified incremental result if a later explicit source fails.
    print(json.dumps(dict(verified_exports=added, manifest=str(manifest))))


if __name__ == "__main__":
    main()
