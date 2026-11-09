"""Synthetic artifact-accounting regression tests; not Unity/device/video tests."""
import hashlib
import json
import datetime as dt
import csv
import copy
from pathlib import Path
import tempfile
import unittest

import audit_campaign as audit


class PriorAttemptAccounting(unittest.TestCase):
    def setUp(self):
        base=Path(__file__).resolve().parents[3]/".verification-cache/MatchVillains237/AuditTests"
        base.mkdir(parents=True,exist_ok=True)
        self.base=base.resolve()
        self.temp=tempfile.TemporaryDirectory(prefix="prior_attempt_",dir=self.base)
        self.root=Path(self.temp.name).resolve()
        self.assertTrue(self.root.is_relative_to(self.base))
        (self.root/"Windows").mkdir()
        self.sid="20261108T120000_000000001"
        self.final_sid="20261108T120100_000000002"
        self.journal=[]
        self.prior=self.fixture(self.sid)
        self.row=dict(level="24",status="completed",attempts="2",session=self.final_sid)
        self.sidecar=dict(levels=[dict(level=24,attempt=2,recording=dict(session=self.final_sid),
                                      prior_attempts=[self.prior])])
        self.save()

    def tearDown(self):
        # Verify the exact generated recursive-cleanup target before cleanup.
        self.assertTrue(self.root.resolve().is_relative_to(self.base))
        self.temp.cleanup()

    def save(self):
        (self.root/"ObservedLevels.json").write_text(json.dumps(self.sidecar),encoding="utf-8")

    def fixture(self,sid):
        opening=self.root/"opening.png";outcome=self.root/"loss.png"
        opening.write_bytes(b"synthetic opening proof")
        outcome.write_bytes(b"synthetic loss proof")
        movie=self.root/"Windows"/(sid+".mkv")
        movie.write_bytes(b"synthetic retained movie payload, not encoded video")
        timing=self.root/"Windows"/(sid+"_frames.csv")
        timing.write_text("sample_index,capture_end_monotonic\n0,10.0\n")
        identity=dict(hwnd=1,expected_pid=2,expected_title="Synthetic fixture")
        receipt=dict(session=sid,status="stopped",ffmpeg_exit_code=0,
            recording_backend="PrintWindow BGRA piped to FFmpeg rawvideo",file=movie.name,
            bytes=movie.stat().st_size,sha256=audit.digest(movie),sampled_frames=1,frames_reported=True,
            timing_sidecar=timing.name,timing_sidecar_rows=1,timing_sidecar_sha256=audit.digest(timing),
            sampling_started_utc="2026-11-08T12:00:00Z",ended_utc="2026-11-08T12:00:03Z",**identity)
        (self.root/"Windows"/("VideoSession_"+sid+".json")).write_text(json.dumps(receipt))
        for phase,stamp,extra in (
            ("capture","00",dict(sha256=audit.digest(opening))),
            ("before","01",dict(action_id="synthetic action")),
            ("dispatch_result","01",dict(action_id="synthetic action")),
            ("capture","02",dict(sha256=audit.digest(outcome)))):
            self.journal.append(dict(phase=phase,utc="2026-11-08T12:00:"+stamp+"Z",**identity,**extra))
        return dict(attempt=1,status="failed",opening=dict(evidence="opening.png"),
                    recording=dict(session=sid,file="Windows/"+movie.name),
                    outcome=dict(result="loss",evidence=["loss.png"]))

    def check(self):
        self.save()
        return audit.inspect_prior_attempts(self.root,[self.row],self.journal)

    def test_failed_recording_checked_without_extra_completion(self):
        checks,errors,_=self.check()
        self.assertEqual(errors,[])
        self.assertEqual(len(checks),1)
        self.assertTrue(checks[0]["artifact_checks_pass"])
        self.assertEqual(checks[0]["outcome_label"],"loss")
        self.assertNotIn("completion_confirmed",checks[0])
        self.assertEqual(self.row["status"],"completed")

    def test_missing_prior_record_cannot_silently_pass(self):
        self.sidecar["levels"][0]["prior_attempts"]=[]
        self.assertTrue(self.check()[1])

    def test_missing_loss_proof_rejected(self):
        (self.root/"loss.png").unlink()
        self.assertTrue(self.check()[1])

    def test_corrupt_failed_movie_rejected(self):
        (self.root/"Windows"/(self.sid+".mkv")).write_bytes(b"corrupt replacement")
        checks,errors,_=self.check()
        self.assertEqual(errors,[])
        self.assertFalse(checks[0]["artifact_checks_pass"])
        self.assertTrue(checks[0]["errors"])

    def test_attempt_number_gap_rejected(self):
        self.prior["attempt"]=3
        self.assertTrue(self.check()[1])

    def test_final_session_mismatch_rejected(self):
        self.sidecar["levels"][0]["recording"]["session"]=self.sid
        self.assertTrue(self.check()[1])

    def test_single_attempt_legacy_without_sidecar_remains_supported(self):
        (self.root/"ObservedLevels.json").unlink()
        checks,errors,_=audit.inspect_prior_attempts(self.root,[dict(level="1",attempts="1")],[])
        self.assertEqual((checks,errors),([],[]))

    def test_wrong_registry_total_rejected(self):
        self.row["attempts"]="3"
        self.assertTrue(self.check()[1])


class MultipartAccounting(unittest.TestCase):
    """Closed fake byte fixtures exercise accounting, never encoded video or a device."""

    def setUp(self):
        self.base=(Path(__file__).resolve().parents[3]/".verification-cache/MatchVillains237/AuditTests").resolve()
        self.base.mkdir(parents=True,exist_ok=True)
        self.temp=tempfile.TemporaryDirectory(prefix="multipart_",dir=self.base)
        self.root=Path(self.temp.name).resolve()
        self.assertTrue(self.root.is_relative_to(self.base))
        (self.root/"Windows").mkdir()
        (self.root/"opening.png").write_bytes(b"synthetic opening")
        (self.root/"win.png").write_bytes(b"synthetic win")
        self.identity=dict(hwnd=1,expected_pid=2,expected_title="Synthetic multipart fixture")
        self.journal=[]
        self.parts=[self.part(1,0,3,error=True),self.part(2,6,9),self.part(3,12,15)]
        self.request(1,"first")
        self.request(13,"last")
        for second,path in [(0,"opening.png"),(14,"win.png")]:
            self.journal.append(dict(phase="capture",utc=self.utc(second),sha256=audit.digest(self.root/path),**self.identity))
        self.row=dict(level="24",status="completed",attempts="2",session=self.parts[-1]["session"],
            video_links=self.parts[-1]["file"],opening_capture="opening.png",completion_evidence="win.png")
        self.attempt=dict(level=24,attempt=2,recording=self.parts[-1].copy(),recording_parts=self.parts,
            recording_gaps=[dict(start_utc=self.utc(a),end_utc=self.utc(b),seconds=b-a,logged_game_inputs=0,
                                 reason="Synthetic diagnostic pause") for a,b in [(3,6),(9,12)]])

    def tearDown(self):
        self.assertTrue(self.root.resolve().is_relative_to(self.base))
        self.temp.cleanup()

    @staticmethod
    def utc(second):
        return (dt.datetime(2026,11,8,12,tzinfo=dt.timezone.utc)+dt.timedelta(seconds=second)).isoformat()

    def receipt_path(self,index):
        return self.root/"Windows"/("VideoSession_"+self.parts[index]["session"]+".json")

    def mutate_receipt(self,index,**values):
        path=self.receipt_path(index)
        receipt=json.loads(path.read_text());receipt.update(values)
        path.write_text(json.dumps(receipt))

    def request(self,second,aid):
        for phase in ["before","dispatch_result"]:
            self.journal.append(dict(phase=phase,utc=self.utc(second),action_id=aid,action="drag",**self.identity))

    def part(self,number,start,end,error=False):
        sid=f"20261108T1200{number:02d}_00000000{number}"
        movie=self.root/"Windows"/(sid+".mkv");movie.write_bytes(f"synthetic payload{number}".encode())
        timing=self.root/"Windows"/(sid+"_frames.csv");timing.write_text("sample_index,capture_end_monotonic\n0,10.0\n")
        receipt=dict(session=sid,status="error" if error else "stopped",ffmpeg_exit_code=0,
            recording_backend="PrintWindow BGRA piped to FFmpeg rawvideo",file=movie.name,
            bytes=movie.stat().st_size,sha256=audit.digest(movie),sampled_frames=1,frames_reported=True,
            timing_sidecar=timing.name,timing_sidecar_rows=1,timing_sidecar_sha256=audit.digest(timing),
            sampling_started_utc=self.utc(start),ended_utc=self.utc(end),client_size=[567,934],**self.identity)
        if error:receipt["error"]=audit.RESIZE_ERROR
        (self.root/"Windows"/("VideoSession_"+sid+".json")).write_text(json.dumps(receipt))
        part={key:value for key,value in receipt.items() if key not in self.identity and key not in ("file","timing_sidecar","recording_backend","frames_reported")}
        part.update(file="Windows/"+movie.name,timing_sidecar="Windows/"+timing.name)
        return part

    def check(self):
        return audit.inspect_level(self.root,self.row,self.journal,self.attempt)

    def assertRejected(self,fragment=None):
        result=self.check();self.assertFalse(result["artifact_checks_pass"])
        self.assertTrue(result["errors"])
        if fragment:self.assertIn(fragment," ".join(result["errors"]))
        return result

    def test_error_and_no_input_diagnostic_parts_remain_distinct(self):
        result=self.check()
        self.assertTrue(result["artifact_checks_pass"],result["errors"])
        self.assertEqual([x["recording"]["status"] for x in result["recording_parts"]],["error","stopped","stopped"])
        self.assertEqual(result["recording_parts"][1]["journal"]["input_requests"],0)
        self.assertEqual(result["journal"]["input_requests"],2)
        self.assertEqual(result["recording"]["session"],self.row["session"])
        self.assertFalse(any("PNG has no identical" in x for x in result["uncertainties"]))

    def test_middle_movie_corruption_rejected(self):
        (self.root/self.parts[1]["file"]).write_bytes(b"corrupt")
        self.assertRejected("size/hash")

    def test_timing_corruption_rejected(self):
        (self.root/self.parts[1]["timing_sidecar"]).write_text("corrupt")
        self.assertRejected("CSV hash")

    def test_forged_timing_count_rejected(self):
        self.mutate_receipt(1,timing_sidecar_rows=5)
        self.assertRejected("row count")

    def test_nonfinite_capture_clock_rejected(self):
        path=self.root/self.parts[1]["timing_sidecar"]
        path.write_text("sample_index,capture_end_monotonic\n0,nan\n")
        self.mutate_receipt(1,timing_sidecar_sha256=audit.digest(path))
        self.assertRejected("timestamps")

    def test_error_with_nonzero_ffmpeg_exit_rejected(self):
        self.mutate_receipt(0,ffmpeg_exit_code=1)
        self.assertRejected("final receipt")

    def test_error_reason_must_be_explicit_resize(self):
        self.parts[0]["error"]="Some unrelated recorder failure"
        self.mutate_receipt(0,error=self.parts[0]["error"])
        self.assertRejected("final receipt")

    def test_error_without_final_end_rejected(self):
        path=self.receipt_path(0);receipt=json.loads(path.read_text());del receipt["ended_utc"]
        path.write_text(json.dumps(receipt))
        self.assertRejected("ended_utc")

    def test_error_cannot_be_relabelled_stopped(self):
        self.parts[0]["status"]="stopped"
        self.assertRejected("final receipt")

    def test_empty_error_part_rejected(self):
        self.mutate_receipt(0,sampled_frames=0)
        self.assertRejected("nonempty")

    def test_cross_target_identity_rejected(self):
        self.mutate_receipt(1,expected_pid=3)
        self.assertRejected("different target identities")

    def test_overlapping_parts_rejected(self):
        self.parts[1]["sampling_started_utc"]=self.utc(2)
        self.mutate_receipt(1,sampling_started_utc=self.utc(2))
        self.assertRejected("overlap")

    def test_part_order_rejected(self):
        self.parts[0],self.parts[1]=self.parts[1],self.parts[0]
        self.assertRejected("out of order")

    def test_final_session_mismatch_rejected(self):
        self.attempt["recording"]=self.parts[0].copy()
        self.assertRejected("final session")

    def test_gap_boundary_corruption_rejected(self):
        self.attempt["recording_gaps"][0]["end_utc"]=self.utc(5)
        self.assertRejected("boundaries")

    def test_gap_duration_corruption_rejected(self):
        self.attempt["recording_gaps"][0]["seconds"]=2
        self.assertRejected("duration")

    def test_unlogged_claim_input_in_gap_rejected(self):
        self.request(4,"uncovered input")
        self.assertRejected("outside all recording parts")

    def test_zero_input_claim_checked_against_journal(self):
        self.attempt["recording_gaps"][0]["logged_game_inputs"]=1
        self.assertRejected("zero-input claim")

    def test_missing_gap_rejected(self):
        self.attempt["recording_gaps"].pop()
        self.assertRejected("gap count")

    def test_active_part_rejected(self):
        self.parts[-1]["status"]="recording"
        self.attempt["recording"]["status"]="recording"
        self.mutate_receipt(2,status="recording")
        self.assertRejected("final receipt")

    def test_stale_visual_qualification_retained_not_certified(self):
        self.parts[-1]["content_quality"]="Confirmed stale background frames; effects need review"
        result=self.check()
        self.assertTrue(result["artifact_checks_pass"],result["errors"])
        self.assertIn("Confirmed stale",result["recording_parts"][-1]["content_quality"])
        self.assertTrue(any("stale" in x for x in result["uncertainties"]))

    def test_declared_input_before_first_part_rejected(self):
        self.request(-1,"before recording")
        self.attempt["input_request_ids"]=["first","last","before recording"]
        self.assertRejected("Declared input")

    def test_declared_input_after_final_part_rejected(self):
        self.request(16,"after recording")
        self.attempt["move_request_ids"]=["after recording"]
        self.assertRejected("Declared input")

    def preflight_in_gap(self):
        self.journal.extend([dict(phase=phase,utc=self.utc(4),action_id="preflight",**extra,**self.identity)
            for phase,extra in [("before",{}),("error",{"error":"Selected recording has stopped/finalized"})]])
        self.attempt["pre_dispatch_rejections"]=[dict(action_id="preflight",error="Selected recording has stopped/finalized",
            zero_game_inputs=True,primary_agent_confirmed=True,rejection_stage="before first transport call",
            review_basis="Synthetic primary-agent review of point.verify traceback; no transport called")]
        self.attempt["recording_gaps"][0]["logged_input_requests"]=1

    def test_gap_preflight_request_is_counted_separately_from_delivered_input(self):
        self.preflight_in_gap();result=self.check()
        self.assertTrue(result["artifact_checks_pass"],result["errors"])
        self.assertEqual(result["journal"]["input_requests"],3)
        self.assertEqual(result["journal"]["potentially_delivered_requests"],2)
        self.assertEqual(result["recording_gaps"][0]["actual_logged_input_requests"],1)
        self.assertEqual(result["recording_gaps"][0]["actual_logged_game_inputs"],0)

    def test_error_without_primary_transport_review_does_not_establish_zero_input(self):
        self.preflight_in_gap();del self.attempt["pre_dispatch_rejections"][0]["primary_agent_confirmed"]
        self.assertRejected("primary-agent")

    def test_delivery_receipt_conflicts_with_zero_transport_declaration(self):
        self.preflight_in_gap();self.journal.append(dict(phase="dispatch_result",utc=self.utc(4),action_id="preflight",**self.identity))
        self.assertRejected("conflicts")

    def test_preflight_raw_request_cannot_be_hidden_in_zero_request_gap(self):
        self.preflight_in_gap();self.attempt["recording_gaps"][0]["logged_input_requests"]=0
        self.assertRejected("logged request count")

    def test_primary_recording_hash_disagreement_rejected(self):
        self.attempt["recording"]["sha256"]="forged hash"
        self.assertRejected("primary recording metadata")

    def test_nonfinite_gap_duration_rejected(self):
        self.attempt["recording_gaps"][0]["seconds"]=float("nan")
        self.assertRejected("duration")

    def test_full_audit_uses_multipart_without_extra_completion(self):
        self.row["attempts"]="1";self.attempt["attempt"]=1
        self.attempt["input_request_ids"]=["first","last"]
        (self.root/"ObservedLevels.json").write_text(json.dumps(dict(levels=[self.attempt])))
        (self.root/"Windows/Actions.jsonl").write_text("".join(json.dumps(row)+"\n" for row in self.journal))
        with (self.root/"Levels.csv").open("w",newline="") as stream:
            writer=csv.DictWriter(stream,fieldnames=list(self.row));writer.writeheader()
            for level in range(1,101):
                writer.writerow(self.row if level==24 else dict(level=str(level),status="pending"))
        result=audit.audit(self.root)
        self.assertTrue(result["passed"],result)
        self.assertEqual(result["registry_completed_count"],1)
        self.assertEqual(result["completed_with_passing_artifact_checks"],1)
        self.assertEqual(len(result["levels"][0]["recording_parts"]),3)
        self.assertFalse(result["campaign_finished_asserted"])

    def test_full_registry_with_missing_artifacts_cannot_assert_finished(self):
        with (self.root/"Levels.csv").open("w",newline="") as stream:
            writer=csv.DictWriter(stream,fieldnames=list(self.row));writer.writeheader()
            for level in range(1,101):
                writer.writerow(dict(level=str(level),status="completed",attempts="1"))
        result=audit.audit(self.root)
        self.assertEqual(result["registry_completed_count"],100)
        self.assertFalse(result["passed"])
        self.assertFalse(result["campaign_finished_asserted"])

    def test_prior_multipart_loss_does_not_add_a_clear(self):
        prior=dict(self.attempt,status="failed",outcome=dict(result="loss",evidence=["win.png"]),
                   opening=dict(evidence="opening.png"))
        prior["attempt"]=1
        final_sid="20261108T120099_000000009"
        sidecar=dict(levels=[dict(level=24,attempt=2,recording=dict(session=final_sid),prior_attempts=[prior])])
        (self.root/"ObservedLevels.json").write_text(json.dumps(sidecar))
        checks,issues,_=audit.inspect_prior_attempts(self.root,[dict(level="24",attempts="2",session=final_sid)],self.journal)
        self.assertEqual(issues,[])
        self.assertEqual(len(checks),1)
        self.assertTrue(checks[0]["artifact_checks_pass"],checks[0]["errors"])
        self.assertEqual(checks[0]["outcome_label"],"loss")


class WGCNativeContract(unittest.TestCase):
    def setUp(self):
        self.base=(Path(__file__).resolve().parents[3]/".verification-cache/MatchVillains237/AuditTests").resolve()
        self.base.mkdir(parents=True,exist_ok=True)
        self.temp=tempfile.TemporaryDirectory(prefix="wgc_contract_",dir=self.base)
        self.root=Path(self.temp.name).resolve()
        self.assertTrue(self.root.is_relative_to(self.base))
        (self.root/"Windows").mkdir()
        self.movie=self.root/"Windows/synthetic.mkv";self.movie.write_bytes(b"not encoded video")
        self.timing=self.root/"Windows/synthetic.csv";self.timing.write_text("synthetic timing fixture")
        self.native_path=self.root/"Windows/native.json";self.ready_path=self.root/"Windows/ready.json"
        self.receipt=dict(recording_backend=audit.WGC_BACKEND,status="stopped",error="",hwnd=1,expected_pid=2,expected_title="Synthetic WGC",
            expected_process_start_utc="2026-11-08T11:00:00Z",client_size=[567,934],
            sampling_started_utc="2026-11-08T12:00:00Z",ended_utc="2026-11-08T12:00:03Z",
            sha256=audit.digest(self.movie),bytes=self.movie.stat().st_size,sampled_frames=1,nominal_fps=15,
            timing_sidecar_sha256=audit.digest(self.timing),helper_assembly_sha256="a"*64,
            crop=dict(X=0,Y=0,Width=567,Height=934,FrameWidth=568,FrameHeight=935))
        self.native=dict(self.receipt,schema_version=1,status="stopped",error="",ffmpeg_exit_code=0,forced_stop=False,
            stop_requested=True,output=str(self.movie),timing_sidecar=str(self.timing),
            timing_sha256=audit.digest(self.timing),width=567,height=934,cursor_capture=False,input_focus_activation_calls=False)
        self.ready={key:copy.deepcopy(self.receipt[key]) for key in (
            "recording_backend","hwnd","expected_pid","expected_title","expected_process_start_utc",
            "client_size","sampling_started_utc","crop","helper_assembly_sha256")}
        self.ready.update(status="recording",sampled_frames=1,output=str(self.movie),timing_sidecar=str(self.timing),
                          receipt=str(self.native_path),ready_utc="2026-11-08T12:00:01Z")
        self.rows=[dict(wgc_qpc_seconds="100",wgc_age_seconds="-.01",capture_end_utc="2026-11-08T12:00:02Z")]

    def tearDown(self):
        self.assertTrue(self.root.resolve().is_relative_to(self.base));self.temp.cleanup()

    def save(self):
        self.native_path.write_text(json.dumps(self.native));self.ready_path.write_text(json.dumps(self.ready))
        return dict(native_path=str(self.native_path),ready_path=str(self.ready_path),
                    native_sha256=audit.digest(self.native_path),ready_sha256=audit.digest(self.ready_path))

    def check(self):
        return audit.validate_wgc_native(self.root,self.receipt,self.movie,self.timing,self.rows,**self.save())

    def test_valid_contract_keeps_host_timestamp_qualification(self):
        result=self.check();self.assertEqual(result["qpc_rows"],1)
        self.assertIn("not Android presentation",result["qualification"])

    def test_native_and_ready_link_hashes_checked(self):
        for path in [self.native_path,self.ready_path]:
            with self.subTest(path=path.name):
                arguments=self.save();path.write_text("corrupt")
                with self.assertRaisesRegex(ValueError,"linkage hash"):
                    audit.validate_wgc_native(self.root,self.receipt,self.movie,self.timing,self.rows,**arguments)

    def test_identity_stop_crop_and_helper_mismatches_rejected(self):
        cases=[("native","recording_backend","Unreviewed backend"),("native","forced_stop",True),
               ("native","ffmpeg_exit_code",1),("native","stop_requested","false"),
               ("ready","expected_pid",99),("ready","expected_process_start_utc","2026-11-08T11:01:00Z"),
               ("ready","helper_assembly_sha256","b"*64),
               ("native","crop",dict(X=10,Y=0,Width=567,Height=934,FrameWidth=568,FrameHeight=935)),
               ("native","timing_sha256","c"*64),("ready","receipt",str(self.movie))]
        initial_native,initial_ready=copy.deepcopy(self.native),copy.deepcopy(self.ready)
        for source,key,value in cases:
            with self.subTest(source=source,key=key):
                self.native,self.ready=copy.deepcopy(initial_native),copy.deepcopy(initial_ready)
                getattr(self,source)[key]=value
                with self.assertRaises(ValueError):self.check()

    def test_qpc_duplicates_regression_and_invalid_ages_rejected(self):
        for qpcs,ages in [("100,100","0,0"),("100,99","0,0"),("nan,101","0,0"),
                          ("100,101","0,2.1"),("100,101","0,-.11"),("100,101","0,nan")]:
            with self.subTest(qpc=qpcs,age=ages):
                self.receipt["sampled_frames"]=self.native["sampled_frames"]=2
                self.rows=[dict(wgc_qpc_seconds=q,wgc_age_seconds=a,capture_end_utc=f"2026-11-08T12:00:0{i+1}Z")
                           for i,(q,a) in enumerate(zip(qpcs.split(','),ages.split(',')))]
                with self.assertRaises(ValueError):self.check()

    def test_host_sample_outside_final_interval_rejected(self):
        self.rows[0]["capture_end_utc"]="2026-11-08T12:00:04Z"
        with self.assertRaisesRegex(ValueError,"host UTC"):self.check()

    def test_normal_bounded_stop_without_stopfile_keeps_flag(self):
        self.native["stop_requested"]=False
        result=self.check()
        self.assertEqual(result["native_status"],"stopped")
        self.assertIs(result["stop_requested"],False)

    def test_adapter_error_cannot_hide_normal_native_status(self):
        self.receipt["status"]="error"
        self.receipt["error"]="System.InvalidOperationException: Client geometry changed; capture stopped"
        with self.assertRaises(ValueError):self.check()

    def test_output_path_identity_cannot_escape_evidence(self):
        self.ready["output"]=str(self.root.parent/"outside.mkv")
        with self.assertRaises(ValueError):self.check()

    def adapter_fixture(self,error=False):
        sid="20261108T120001_000000001"
        self.movie=self.movie.rename(self.root/"Windows"/(sid+".mkv"))
        self.timing=self.timing.rename(self.root/"Windows"/(sid+"_frames.csv"))
        self.native_path=self.root/"Windows"/("WGCNativeSession_"+sid+".json")
        self.ready_path=self.root/"Windows"/("WGCReady_"+sid+".json")
        for source in (self.native,self.ready):source.update(output=str(self.movie),timing_sidecar=str(self.timing))
        self.ready["receipt"]=str(self.native_path)
        row=dict(sample_index="0",capture_start_monotonic="99.9",capture_end_monotonic="100.1",
            capture_end_utc="2026-11-08T12:00:02Z",capture_start_elapsed_seconds="0",
            capture_end_elapsed_seconds=".2",pipe_written_elapsed_seconds=".21",encoded_time_seconds="0",
            wgc_qpc_seconds="100",wgc_age_seconds=".01")
        with self.timing.open("w",newline="") as stream:
            writer=csv.DictWriter(stream,fieldnames=list(row));writer.writeheader();writer.writerow(row)
        self.native["timing_sha256"]=self.receipt["timing_sidecar_sha256"]=audit.digest(self.timing)
        if error:
            self.native.update(status="failed",error="System.InvalidOperationException: Client geometry changed; capture stopped\n   at Synthetic.Main()",stop_requested=False)
        links=self.save()
        self.receipt.update(session=sid,status="error" if error else self.native["status"],error=self.native["error"],ffmpeg_exit_code=0,
            frames_reported=True,file=self.movie.name,timing_sidecar=self.timing.name,timing_sidecar_rows=1,
            capture_backend="wgc",verified_client_crop=self.receipt["crop"],forced_owned_process_stop=False,
            native_ready_receipt=self.ready_path.name,native_ready_sha256=links["ready_sha256"],
            native_final_receipt=self.native_path.name,native_final_receipt_sha256=links["native_sha256"])
        (self.root/"Windows"/("VideoSession_"+sid+".json")).write_text(json.dumps(self.receipt))
        (self.root/"opening.png").write_bytes(b"synthetic opening");(self.root/"win.png").write_bytes(b"synthetic result")
        identity={key:self.receipt[key] for key in ("hwnd","expected_pid","expected_title")}
        journal=[dict(utc="2026-11-08T12:00:01Z",phase=phase,action_id="wgc action",**identity) for phase in ("before","dispatch_result")]
        for stamp,name in [("00","opening.png"),("02","win.png")]:
            journal.append(dict(utc=f"2026-11-08T12:00:{stamp}Z",phase="capture",sha256=audit.digest(self.root/name),**identity))
        projection=dict(level="24",status="completed",session=sid,opening_capture="opening.png",
                        completion_evidence="win.png",video_links="Windows/"+self.movie.name)
        return projection,journal

    def test_explicit_wgc_adapter_branch_accepts_linked_contract(self):
        row,journal=self.adapter_fixture()
        result=audit.inspect_level(self.root,row,journal)
        self.assertTrue(result["artifact_checks_pass"],result["errors"])
        self.assertEqual(result["recording"]["recording_backend"],audit.WGC_BACKEND)
        self.assertIn("not Android presentation",result["recording"]["wgc_native"]["qualification"])

    def qpc_age_fixture(self):
        """Reusable fake-file fixture, not real media/native capture evidence."""
        row,journal=self.adapter_fixture()
        error=("System.InvalidOperationException: Capture frame QPC regressed, predates session or is too old: "
               "current=100.200000000, previous=100.100000000, start=99.000000000, age=5.000000000\n   at Synthetic.Main()")
        self.native.update(status="failed",error=error,stop_requested=False)
        links=self.save()
        self.receipt.update(status="error",error=error,native_final_receipt_sha256=links["native_sha256"])
        self.wrapper_path=self.root/"Windows"/("VideoSession_"+row["session"]+".json")
        self.wrapper_path.write_text(json.dumps(self.receipt))
        setup=self.root/"Setup";setup.mkdir(exist_ok=True)
        self.guard_snapshot=setup/"guard-source.txt";self.guard_snapshot.write_bytes(b"synthetic reviewed source; not capture code")
        self.qpc_review_path=setup/"review.json"
        self.qpc_review=dict(schema_version=1,status="ROOT_REVIEWED_INTERRUPTED_SOURCE_NOT_STOPPED",session=row["session"],
            wrapper_status_preserved="error",native_status_preserved="failed",runtime_input_or_capture_guard_changed=False,
            guard_source=dict(file="Verification/Tools/MatchVillains237/WindowCapture/Program.cs",sha256=audit.digest(self.guard_snapshot),maximum_age_seconds=2,minimum_age_seconds=-.1),
            error_values=dict(current_qpc=100.2,previous_qpc=100.1,session_start_qpc=99,rejected_age_seconds=5),
            retained_rows=dict(count=1,minimum_age_seconds=.01,maximum_age_seconds=.01,last_qpc=100,
                all_ages_inside_original_gate=True,qpcs_strictly_advance=True,rejected_qpc_not_in_csv=True))
        self.qpc_review["proofs"]=[dict(file=str(path.relative_to(self.root)),sha256=audit.digest(path))
            for path in [self.movie,self.timing,self.native_path,self.ready_path,self.wrapper_path]]
        return row,journal,self.save_qpc_review()

    def save_qpc_review(self):
        self.qpc_review_path.write_text(json.dumps(self.qpc_review))
        return dict(file=str(self.qpc_review_path.relative_to(self.root)),sha256=audit.digest(self.qpc_review_path),
            guard_source_snapshot=dict(file=str(self.guard_snapshot.relative_to(self.root)),sha256=self.qpc_review["guard_source"]["sha256"]))

    def test_reviewed_qpc_age_error_keeps_failed_status_and_unsampled_previous(self):
        row,journal,review=self.qpc_age_fixture()
        result=audit.inspect_level(self.root,row,journal,qpc_age_review=review)
        self.assertTrue(result["artifact_checks_pass"],result["errors"])
        self.assertEqual(result["recording"]["status"],"error")
        native=result["recording"]["wgc_native"]
        self.assertEqual(native["native_status"],"failed")
        self.assertGreater(native["qpc_age_interruption"]["parsed_error"]["previous_qpc"],100)
        self.assertFalse(audit.inspect_level(self.root,row,journal)["artifact_checks_pass"])

    def test_qpc_age_parser_rejects_other_guard_causes_and_extra_failure(self):
        base="System.InvalidOperationException: Capture frame QPC regressed, predates session or is too old: current={}, previous={}, start={}, age={}"
        for values in [(99,100,90,5),(101,100,102,5),(101,100,90,2),(101,100,90,-.2),
                       ('nan',100,90,5),('inf',100,90,5),(-1,-2,-3,5)]:
            with self.subTest(values=values):self.assertIsNone(audit.parse_wgc_qpc_age_error(base.format(*values)))
        self.assertIsNone(audit.parse_wgc_qpc_age_error(base.format(101,100,90,5)+"\nAnother failure"))

    def test_qpc_age_review_and_source_snapshot_corruption_rejected(self):
        row,journal,review=self.qpc_age_fixture()
        for path in [self.qpc_review_path,self.guard_snapshot]:
            with self.subTest(path=path.name):
                old=path.read_bytes();path.write_bytes(b"corrupt")
                self.assertFalse(audit.inspect_level(self.root,row,journal,qpc_age_review=review)["artifact_checks_pass"])
                path.write_bytes(old)

    def test_qpc_age_exact_review_values_and_proof_membership_required(self):
        row,journal,_=self.qpc_age_fixture();original=copy.deepcopy(self.qpc_review)
        mutations=[("session","other"),("wrapper_status_preserved","stopped"),
                   ("native_status_preserved","stopped"),("runtime_input_or_capture_guard_changed",True)]
        for key,value in mutations:
            with self.subTest(key=key):
                self.qpc_review=copy.deepcopy(original);self.qpc_review[key]=value
                self.assertFalse(audit.inspect_level(self.root,row,journal,qpc_age_review=self.save_qpc_review())["artifact_checks_pass"])
        for mutate in [lambda d:d['error_values'].update(previous_qpc=100.09),
                       lambda d:d['retained_rows'].update(count=2),
                       lambda d:d['retained_rows'].update(maximum_age_seconds=.02),
                       lambda d:d['proofs'].pop(),
                       lambda d:d['proofs'].__setitem__(0,copy.deepcopy(d['proofs'][1])),
                       lambda d:d['guard_source'].update(maximum_age_seconds=6)]:
            self.qpc_review=copy.deepcopy(original);mutate(self.qpc_review)
            self.assertFalse(audit.inspect_level(self.root,row,journal,qpc_age_review=self.save_qpc_review())["artifact_checks_pass"])

    def test_qpc_age_review_cannot_relax_retained_age_gate(self):
        row,journal,_=self.qpc_age_fixture()
        with self.timing.open(newline='') as stream:
            data=list(csv.DictReader(stream))
        data[0]['wgc_age_seconds']='2.1'
        with self.timing.open('w',newline='') as f:
            w=csv.DictWriter(f,fieldnames=list(data[0]));w.writeheader();w.writerows(data)
        self.native['timing_sha256']=self.receipt['timing_sidecar_sha256']=audit.digest(self.timing)
        links=self.save();self.receipt['native_final_receipt_sha256']=links['native_sha256'];self.wrapper_path.write_text(json.dumps(self.receipt))
        self.qpc_review['retained_rows'].update(minimum_age_seconds=2.1,maximum_age_seconds=2.1)
        self.qpc_review['proofs']=[dict(file=str(p.relative_to(self.root)),sha256=audit.digest(p))for p in [self.movie,self.timing,self.native_path,self.ready_path,self.wrapper_path]]
        result=audit.inspect_level(self.root,row,journal,qpc_age_review=self.save_qpc_review())
        self.assertFalse(result['artifact_checks_pass']);self.assertTrue(any('frame age' in e for e in result['errors']))

    def test_multipart_passes_only_explicit_part_age_review(self):
        row,journal,review=self.qpc_age_fixture();row['attempts']='2'
        part=dict(self.receipt,file=row['video_links'],qpc_age_review=review)
        attempt=dict(attempt=2,recording=copy.deepcopy(part),recording_parts=[part],recording_gaps=[])
        result=audit.inspect_level(self.root,row,journal,attempt=attempt)
        self.assertTrue(result['artifact_checks_pass'],result['errors'])
        del part['qpc_age_review']
        self.assertFalse(audit.inspect_level(self.root,row,journal,attempt=attempt)['artifact_checks_pass'])

    def test_retained_wgc_resize_error_keeps_error_status(self):
        row,journal=self.adapter_fixture(error=True)
        result=audit.inspect_level(self.root,row,journal,allow_resize_error=True)
        self.assertTrue(result["artifact_checks_pass"],result["errors"])
        self.assertEqual(result["recording"]["status"],"error")
        self.assertTrue(result["recording"]["wgc_native"]["retained_resize_error"])
        self.assertFalse(audit.inspect_level(self.root,row,journal)["artifact_checks_pass"])

    def test_explicit_dwm_geometry_mismatch_error_is_retained(self):
        row,journal=self.adapter_fixture(error=True)
        self.native["error"]="System.InvalidOperationException: WGC frame/DWM/client geometry mismatch; no guessed crop\n   at Synthetic.Geometry()"
        links=self.save();self.receipt.update(error=self.native["error"],native_final_receipt_sha256=links["native_sha256"])
        (self.root/"Windows"/("VideoSession_"+row["session"]+".json")).write_text(json.dumps(self.receipt))
        result=audit.inspect_level(self.root,row,journal,allow_resize_error=True)
        self.assertTrue(result["artifact_checks_pass"],result["errors"])
        self.assertEqual(result["recording"]["status"],"error")

    def test_wgc_branch_requires_native_link_hash(self):
        row,journal=self.adapter_fixture()
        path=self.root/"Windows"/("VideoSession_"+row["session"]+".json")
        wrapper=json.loads(path.read_text());wrapper["native_final_receipt_sha256"]="0"*64
        path.write_text(json.dumps(wrapper))
        result=audit.inspect_level(self.root,row,journal)
        self.assertFalse(result["artifact_checks_pass"])
        self.assertIn("linkage hash"," ".join(result["errors"]))

    def test_mixed_printwindow_and_wgc_parts_share_identity_and_proofs(self):
        row,journal=self.adapter_fixture();row["attempts"]="1"
        sid="20261108T115955_000000002"
        movie=self.root/"Windows"/(sid+".mkv");movie.write_bytes(b"synthetic earlier PrintWindow")
        timing=self.root/"Windows"/(sid+"_frames.csv");timing.write_text("sample_index,capture_end_monotonic\n0,90\n")
        identity={key:self.receipt[key] for key in ("hwnd","expected_pid","expected_title")}
        prior=dict(session=sid,status="stopped",ffmpeg_exit_code=0,frames_reported=True,
            recording_backend=audit.PRINTWINDOW_BACKEND,file=movie.name,sha256=audit.digest(movie),bytes=movie.stat().st_size,
            sampled_frames=1,timing_sidecar=timing.name,timing_sidecar_sha256=audit.digest(timing),timing_sidecar_rows=1,
            sampling_started_utc="2026-11-08T11:59:55Z",ended_utc="2026-11-08T11:59:58Z",**identity)
        (self.root/"Windows"/("VideoSession_"+sid+".json")).write_text(json.dumps(prior))
        first=dict(prior,file="Windows/"+movie.name,timing_sidecar="Windows/"+timing.name)
        last=dict(self.receipt,file=row["video_links"],timing_sidecar="Windows/"+self.timing.name)
        attempt=dict(attempt=1,recording=last.copy(),recording_parts=[first,last],recording_gaps=[dict(
            start_utc=prior["ended_utc"],end_utc=self.receipt["sampling_started_utc"],seconds=2,logged_game_inputs=0)])
        for phase in ("before","dispatch_result"):
            journal.append(dict(phase=phase,utc="2026-11-08T11:59:56Z",action_id="earlier action",**identity))
        opening_hash=audit.digest(self.root/"opening.png")
        for entry in journal:
            if entry.get("sha256")==opening_hash:entry["utc"]="2026-11-08T11:59:55Z"
        result=audit.inspect_level(self.root,row,journal,attempt)
        self.assertTrue(result["artifact_checks_pass"],result["errors"])
        self.assertEqual([part["recording"]["recording_backend"] for part in result["recording_parts"]],
                         [audit.PRINTWINDOW_BACKEND,audit.WGC_BACKEND])
        self.assertEqual(result["journal"]["input_requests"],2)
        self.assertFalse(any("PNG has no identical" in text for text in result["uncertainties"]))

    def publication_fixture(self):
        row,journal=self.adapter_fixture()
        old=copy.deepcopy(self.receipt);old.update(status="recording")
        self.old_path=self.root/"original_wrapper.json";self.old_path.write_text(json.dumps(old))
        self.proof_path=self.root/"publication_error.txt"
        error="WGC wrapper startup/error stop: [WinError 5] Access is denied: 'VideoState_1_2.tmp' -> 'VideoState_1_2.json'"
        self.proof_path.write_text(error)
        def proof(path):return dict(path=str(path),sha256=audit.digest(path),bytes=path.stat().st_size)
        original,failure=proof(self.old_path),proof(self.proof_path)
        self.receipt.update(status="error",error=error,wrapper_failure_kind="state_publication",
            wrapper_publication_error=error,native_finalization_status="stopped",
            original_wrapper_snapshot=original,publication_failure_proof=failure,
            state_publication_repair=dict(status="repaired_wrapper_after_publication_failure",repaired_utc="2026-11-08T12:00:04Z",
                stop_request_file_modified_utc="2026-11-08T12:00:02.5Z",original_wrapper_snapshot=original,publication_failure_proof=failure))
        self.wrapper_path=self.root/"Windows"/("VideoSession_"+row["session"]+".json")
        self.wrapper_path.write_text(json.dumps(self.receipt))
        return row,journal

    def test_publication_error_retains_wrapper_error_and_native_stopped(self):
        row,journal=self.publication_fixture()
        result=audit.inspect_level(self.root,row,journal,allow_publication_error=True)
        self.assertTrue(result["artifact_checks_pass"],result["errors"])
        self.assertEqual(result["recording"]["status"],"error")
        state=result["recording"]["wgc_native"]["state_publication_error"]
        self.assertEqual(state["native_finalization_status"],"stopped")
        self.assertIn("does not erase",state["qualification"])
        self.assertFalse(audit.inspect_level(self.root,row,journal)["artifact_checks_pass"])

    def test_publication_proof_corruption_rejected(self):
        row,journal=self.publication_fixture();self.proof_path.write_text("corrupt")
        result=audit.inspect_level(self.root,row,journal,allow_publication_error=True)
        self.assertFalse(result["artifact_checks_pass"])
        self.assertIn("proof hash"," ".join(result["errors"]))

    def test_publication_old_snapshot_identity_rejected_even_with_updated_hash(self):
        row,journal=self.publication_fixture();old=json.loads(self.old_path.read_text());old["expected_pid"]=99
        self.old_path.write_text(json.dumps(old));reference=dict(path=str(self.old_path),sha256=audit.digest(self.old_path),bytes=self.old_path.stat().st_size)
        self.receipt["original_wrapper_snapshot"]=reference;self.receipt["state_publication_repair"]["original_wrapper_snapshot"]=reference
        self.wrapper_path.write_text(json.dumps(self.receipt))
        result=audit.inspect_level(self.root,row,journal,allow_publication_error=True)
        self.assertFalse(result["artifact_checks_pass"])
        self.assertIn("original wrapper identity"," ".join(result["errors"]))

    def test_publication_exception_cannot_mask_native_failure(self):
        row,journal=self.publication_fixture();self.native.update(status="failed",error="Unrelated native failure")
        links=self.save();self.receipt["native_final_receipt_sha256"]=links["native_sha256"]
        self.wrapper_path.write_text(json.dumps(self.receipt))
        result=audit.inspect_level(self.root,row,journal,allow_publication_error=True)
        self.assertFalse(result["artifact_checks_pass"])
        self.assertIn("genuinely stopped"," ".join(result["errors"]))

    def nested_publication_loss(self):
        _,journal=self.publication_fixture()
        first=dict(self.receipt,file="Windows/"+self.movie.name,timing_sidecar="Windows/"+self.timing.name)
        identity={key:self.receipt[key] for key in ("hwnd","expected_pid","expected_title")}
        parts=[first]
        for number,start,end in [(2,6,9),(3,12,15)]:
            sid=f"20261108T1200{start:02d}_00000000{number}"
            movie=self.root/"Windows"/(sid+".mkv");movie.write_bytes(f"synthetic prior piece{number}".encode())
            timing=self.root/"Windows"/(sid+"_frames.csv");timing.write_text("sample_index,capture_end_monotonic\n0,110\n")
            receipt=dict(session=sid,status="stopped",ffmpeg_exit_code=0,frames_reported=True,
                recording_backend=audit.PRINTWINDOW_BACKEND,file=movie.name,sha256=audit.digest(movie),bytes=movie.stat().st_size,
                sampled_frames=1,timing_sidecar=timing.name,timing_sidecar_sha256=audit.digest(timing),timing_sidecar_rows=1,
                sampling_started_utc=f"2026-11-08T12:00:{start:02d}Z",ended_utc=f"2026-11-08T12:00:{end:02d}Z",**identity)
            (self.root/"Windows"/("VideoSession_"+sid+".json")).write_text(json.dumps(receipt))
            parts.append(dict(receipt,file="Windows/"+movie.name,timing_sidecar="Windows/"+timing.name))
        result_path=(self.root/"win.png").rename(self.root/"loss.png")
        proof_hash=audit.digest(result_path)
        for entry in journal:
            if entry.get("sha256")==proof_hash:entry["utc"]="2026-11-08T12:00:14Z"
        journal.extend([dict(utc="2026-11-08T12:00:13Z",phase=phase,action_id="loss action",**identity)
                        for phase in ("before","dispatch_result")])
        journal.extend([dict(utc="2026-11-08T12:00:04Z",phase=phase,action_id="preflight",**extra,**identity)
                        for phase,extra in [("before",{}),("error",dict(error="Selected WGC recording has stopped/finalized"))]])
        prior=dict(level=25,attempt=1,status="failed",opening=dict(evidence="opening.png"),
            outcome=dict(result="loss",evidence=["loss.png"]),recording=parts[-1].copy(),recording_parts=parts,
            recording_gaps=[dict(start_utc="2026-11-08T12:00:03Z",end_utc="2026-11-08T12:00:06Z",seconds=3,
                                 logged_input_requests=1,logged_game_inputs=0),
                            dict(start_utc="2026-11-08T12:00:09Z",end_utc="2026-11-08T12:00:12Z",seconds=3,logged_game_inputs=0)],
            pre_dispatch_rejections=[dict(action_id="preflight",error="Selected WGC recording has stopped/finalized",
                zero_game_inputs=True,primary_agent_confirmed=True,rejection_stage="before first transport call",
                review_basis="Synthetic primary-agent review of pre-transport point.verify traceback")])
        final_sid="20261108T120020_000000020"
        self.nested=dict(levels=[dict(level=25,attempt=2,recording=dict(session=final_sid),prior_attempts=[prior])])
        self.nested_row=dict(level="25",status="completed",attempts="2",session=final_sid)
        self.nested_journal=journal
        return prior

    def check_nested(self):
        (self.root/"ObservedLevels.json").write_text(json.dumps(self.nested))
        return audit.inspect_prior_attempts(self.root,[self.nested_row],self.nested_journal)

    def test_prior_loss_checks_publication_part_gap_rejection_and_split_proofs(self):
        self.nested_publication_loss();checks,issues,_=self.check_nested()
        self.assertEqual(issues,[]);self.assertEqual(len(checks),1)
        checked=checks[0];self.assertTrue(checked["artifact_checks_pass"],checked["errors"])
        self.assertEqual(len(checked["recording_parts"]),3)
        self.assertEqual(checked["recording_parts"][0]["recording"]["status"],"error")
        self.assertIsNotNone(checked["recording_parts"][0]["recording"]["wgc_native"]["state_publication_error"])
        self.assertEqual(checked["recording_gaps"][0]["actual_logged_input_requests"],1)
        self.assertEqual(checked["recording_gaps"][0]["actual_logged_game_inputs"],0)
        self.assertEqual(checked["outcome_label"],"loss")
        self.assertFalse(any("PNG has no identical" in text for text in checked["uncertainties"]))

    def test_prior_loss_cannot_ignore_corrupt_publication_proof_in_first_part(self):
        self.nested_publication_loss();self.proof_path.write_text("corrupt first-part proof")
        checks,issues,_=self.check_nested();self.assertEqual(issues,[])
        self.assertFalse(checks[0]["artifact_checks_pass"])
        self.assertIn("proof hash"," ".join(checks[0]["errors"]))

    def test_prior_loss_cannot_ignore_undeclared_gap_preflight_request(self):
        prior=self.nested_publication_loss();prior["pre_dispatch_rejections"]=[]
        checks,issues,_=self.check_nested();self.assertEqual(issues,[])
        self.assertFalse(checks[0]["artifact_checks_pass"])
        self.assertIn("outside all recording parts"," ".join(checks[0]["errors"]))


if __name__=="__main__":
    unittest.main()
