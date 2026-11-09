"""Focused offline export/receipt/manifest tests; no Unity, device, window or native-video claim."""
import copy,json,sys,unittest
from pathlib import Path
from unittest.mock import patch
import export_review_videos as export
import test_audit_campaign as fixtures


class ExportIntegrity(unittest.TestCase):
    def setUp(self):
        self.fixture=fixtures.WGCNativeContract("test_valid_contract_keeps_host_timestamp_qualification")
        self.fixture.setUp()
        self.root=self.fixture.root
    def tearDown(self):self.fixture.tearDown()
    def setup_source(self,error=False,publication=False):
        row,_=self.fixture.publication_fixture() if publication else self.fixture.adapter_fixture(error=error)
        self.sid=row["session"];self.path=self.root/"Windows"/("VideoSession_"+self.sid+".json")
        return self.fixture.receipt
    def setup_qpc_source(self):
        row,_,review=self.fixture.qpc_age_fixture()
        self.sid=row["session"];self.path=self.root/"Windows"/("VideoSession_"+self.sid+".json")
        return review
    def save(self):self.path.write_text(json.dumps(self.fixture.receipt))

    def test_normal_wgc_chain_reuses_auditor_and_retains_limits(self):
        self.setup_source()
        checked=export.source_integrity(self.root,self.sid)
        self.assertEqual(checked["wgc_native"]["qpc_rows"],1)
        self.assertFalse(checked["interrupted"])
        self.assertIn("not Android presentation",checked["qualifications"][0])

    def test_resize_requires_exact_session_permission_and_retains_error(self):
        self.setup_source(error=True)
        with self.assertRaises(ValueError):export.source_integrity(self.root,self.sid)
        checked=export.source_integrity(self.root,self.sid,True)
        self.assertTrue(checked["interrupted"])
        self.assertEqual(checked["receipt"]["status"],"error")
        self.assertEqual(checked["wgc_native"]["native_status"],"failed")

    def test_publication_error_retains_successful_native_and_error_wrapper(self):
        self.setup_source(publication=True)
        with self.assertRaises(ValueError):export.source_integrity(self.root,self.sid)
        checked=export.source_integrity(self.root,self.sid,True)
        self.assertEqual(checked["receipt"]["status"],"error")
        self.assertEqual(checked["wgc_native"]["native_status"],"stopped")
        self.assertEqual(checked["wgc_native"]["state_publication_error"]["failure_kind"],"state_publication")

    def test_publication_proof_corruption_cannot_be_exported(self):
        self.setup_source(publication=True);self.fixture.proof_path.write_text("corrupt")
        with self.assertRaisesRegex(ValueError,"proof hash"):export.source_integrity(self.root,self.sid,True)

    def test_qpc_age_error_requires_both_permission_and_hash_bound_review(self):
        review=self.setup_qpc_source()
        for permission,metadata in [(False,None),(True,None),(False,review)]:
            with self.subTest(permission=permission,review=metadata is not None),self.assertRaises(ValueError):
                export.source_integrity(self.root,self.sid,permission,qpc_age_review=metadata)
        checked=export.source_integrity(self.root,self.sid,True,qpc_age_review=review)
        self.assertTrue(checked["interrupted"])
        self.assertEqual(checked["receipt"]["status"],"error")
        self.assertEqual(checked["wgc_native"]["native_status"],"failed")
        self.assertEqual(checked["wgc_native"]["qpc_age_interruption"]["retained_rows"],1)

    def test_qpc_age_review_and_guard_snapshot_corruption_rejected(self):
        review=self.setup_qpc_source()
        for path in [self.fixture.qpc_review_path,self.fixture.guard_snapshot]:
            with self.subTest(path=path.name):
                original=path.read_bytes();path.write_bytes(b"corrupt")
                try:
                    with self.assertRaises(ValueError):
                        export.source_integrity(self.root,self.sid,True,qpc_age_review=review)
                finally:path.write_bytes(original)

    def test_qpc_age_review_does_not_authorize_other_failure_causes(self):
        review=self.setup_qpc_source();original=self.fixture.receipt["error"]
        for error in ["Unreviewed failure",original.replace("current=100.200000000","current=99.000000000"),
                      original.replace("age=5.000000000","age=2.000000000"),original+"\nAnother failure"]:
            with self.subTest(error=error):
                self.fixture.receipt["error"]=error;self.save()
                with self.assertRaisesRegex(ValueError,"exact advancing-but-too-old"):
                    export.source_integrity(self.root,self.sid,True,qpc_age_review=review)

    def test_qpc_age_review_cannot_relax_retained_frame_age(self):
        self.setup_qpc_source()
        import csv
        with self.fixture.timing.open(newline="") as stream:rows=list(csv.DictReader(stream))
        rows[0]["wgc_age_seconds"]="2.1"
        with self.fixture.timing.open("w",newline="") as stream:
            writer=csv.DictWriter(stream,fieldnames=list(rows[0]));writer.writeheader();writer.writerows(rows)
        self.fixture.native["timing_sha256"]=self.fixture.receipt["timing_sidecar_sha256"]=export.digest(self.fixture.timing)
        links=self.fixture.save();self.fixture.receipt["native_final_receipt_sha256"]=links["native_sha256"];self.save()
        self.fixture.qpc_review["retained_rows"].update(minimum_age_seconds=2.1,maximum_age_seconds=2.1)
        self.fixture.qpc_review["proofs"]=[dict(file=str(p.relative_to(self.root)),sha256=export.digest(p))
            for p in [self.fixture.movie,self.fixture.timing,self.fixture.native_path,self.fixture.ready_path,self.path]]
        with self.assertRaisesRegex(ValueError,"frame age"):
            export.source_integrity(self.root,self.sid,True,qpc_age_review=self.fixture.save_qpc_review())

    def test_normal_source_cannot_silently_ignore_age_review_metadata(self):
        self.setup_source()
        with self.assertRaisesRegex(ValueError,"exact advancing-but-too-old"):
            export.source_integrity(self.root,self.sid,True,qpc_age_review={"file":"irrelevant.json"})

    def test_export_uses_only_selected_parts_age_review(self):
        review=self.setup_qpc_source()
        level=dict(level=25,attempt=3,status="completed",completion_confirmed=True,
            recording_parts=[dict(session="other",qpc_age_review={"wrong":"part"}),
                             dict(session=self.sid,qpc_age_review=review)])
        (self.root/"ObservedLevels.json").write_text(json.dumps(dict(levels=[level])))
        with patch.object(export,"source_integrity",side_effect=RuntimeError("stop before media work")) as check:
            with self.assertRaisesRegex(RuntimeError,"stop before media"):
                export.export(self.root,self.sid,25,allow_interrupted=True)
        self.assertEqual(check.call_args.kwargs["qpc_age_review"],review)
        self.assertEqual(export.campaign_context(self.root,25,self.sid)["recording_part"],2)

    def test_unreviewed_error_is_not_whitelisted_by_permission(self):
        row=self.setup_source(error=True);row["error"]="Unreviewed failure";self.save()
        with self.assertRaises(ValueError):export.source_integrity(self.root,self.sid,True)

    def test_native_ready_hash_corruption_rejected(self):
        self.setup_source();self.fixture.ready_path.write_text("changed")
        with self.assertRaisesRegex(ValueError,"linkage hash"):export.source_integrity(self.root,self.sid)

    def test_crop_mismatch_rejected_even_if_ready_link_hash_is_updated(self):
        row=self.setup_source();self.fixture.ready["crop"]["X"]=2
        links=self.fixture.save();row["native_ready_sha256"]=links["ready_sha256"];self.save()
        with self.assertRaisesRegex(ValueError,"crop"):export.source_integrity(self.root,self.sid)

    def test_frame_timing_corruption_rejected(self):
        self.setup_source();self.fixture.timing.write_text("changed")
        with self.assertRaisesRegex(ValueError,"timing CSV hash"):export.source_integrity(self.root,self.sid)

    def test_auditor_qpc_age_gate_is_not_bypassed(self):
        row=self.setup_source()
        self.fixture.timing.write_text(self.fixture.timing.read_text().replace("0.01","2.1").replace(".01","2.1"))
        # Set the exact age field, independent of CSV serialization details.
        import csv
        with self.fixture.timing.open(newline="") as f:rows=list(csv.DictReader(f))
        rows[0]["wgc_age_seconds"]="2.1"
        with self.fixture.timing.open("w",newline="") as f:
            w=csv.DictWriter(f,fieldnames=list(rows[0]));w.writeheader();w.writerows(rows)
        digest=export.digest(self.fixture.timing)
        row["timing_sidecar_sha256"]=self.fixture.native["timing_sha256"]=digest
        links=self.fixture.save();row["native_final_receipt_sha256"]=links["native_sha256"];self.save()
        with self.assertRaisesRegex(ValueError,"frame age"):export.source_integrity(self.root,self.sid)

    def test_printwindow_geometry_part_supported_only_with_permission(self):
        row=self.setup_source();row.update(recording_backend=export.PRINTWINDOW_BACKEND,status="error",error=export.RESIZE_ERROR)
        self.save()
        with self.assertRaises(ValueError):export.source_integrity(self.root,self.sid)
        checked=export.source_integrity(self.root,self.sid,True)
        self.assertTrue(checked["interrupted"]);self.assertIsNone(checked["wgc_native"])

    def test_legacy_black_gdigrab_backend_rejected(self):
        row=self.setup_source();row["recording_backend"]="gdigrab window title";self.save()
        with self.assertRaises(ValueError):export.source_integrity(self.root,self.sid,True)

    def test_forced_stop_rejected(self):
        row=self.setup_source();row["forced_owned_process_stop"]=True;self.save()
        with self.assertRaises(ValueError):export.source_integrity(self.root,self.sid)

    def test_event_cannot_be_labeled_campaign_completion(self):
        self.setup_source()
        with self.assertRaisesRegex(ValueError,"distinct"):export.export(self.root,self.sid,24,event="VillainEscape03")

    def test_ongoing_campaign_level_is_excluded(self):
        self.setup_source()
        (self.root/"ObservedLevels.json").write_text(json.dumps(dict(levels=[dict(level=25,status="ongoing",completion_confirmed=False,recording=dict(session=self.sid))])))
        with self.assertRaisesRegex(ValueError,"completed"):export.campaign_context(self.root,25,self.sid)

    def test_failed_prior_attempt_association_is_not_another_clear(self):
        self.setup_source()
        row=dict(level=24,attempt=2,status="completed",completion_confirmed=True,recording=dict(session="other"),
                 prior_attempts=[dict(attempt=1,status="failed",recording=dict(session=self.sid))])
        (self.root/"ObservedLevels.json").write_text(json.dumps(dict(levels=[row])))
        association=export.campaign_context(self.root,24,self.sid)
        self.assertEqual(association["role"],"prior_attempt")
        self.assertEqual(association["attempt_status"],"failed")
        self.assertFalse(association["continuous_coverage_claimed"])

    def test_explicit_prior_loss_can_be_exported_while_level_is_ongoing(self):
        self.setup_source()
        prior=dict(attempt=1,status="failed",completion_confirmed=False,recording=dict(session=self.sid),
                   outcome=dict(result="loss",primary_agent_confirmed=True))
        row=dict(level=25,attempt=2,status="ongoing",completion_confirmed=False,recording=dict(session="active_retry"),prior_attempts=[prior])
        (self.root/"ObservedLevels.json").write_text(json.dumps(dict(levels=[row])))
        association=export.campaign_context(self.root,25,self.sid,1)
        self.assertEqual(association["role"],"prior_failed_attempt")
        self.assertEqual(association["level_registry_status"],"ongoing")
        with self.assertRaises(ValueError):export.campaign_context(self.root,25,"active_retry",1)
        with self.assertRaises(ValueError):export.campaign_context(self.root,25,self.sid)

    def test_unconfirmed_prior_loss_is_not_a_failed_attempt_export(self):
        self.setup_source()
        row=dict(level=25,status="ongoing",prior_attempts=[dict(attempt=1,status="failed",completion_confirmed=False,
                 recording=dict(session=self.sid),outcome=dict(result="loss",primary_agent_confirmed=False))])
        (self.root/"ObservedLevels.json").write_text(json.dumps(dict(levels=[row])))
        with self.assertRaisesRegex(ValueError,"confirmed retained prior loss"):export.campaign_context(self.root,25,self.sid,1)


class ManifestMerge(unittest.TestCase):
    setUp=ExportIntegrity.setUp
    tearDown=ExportIntegrity.tearDown
    setup_source=ExportIntegrity.setup_source
    def test_existing_entries_remain_exact_and_event_is_separate(self):
        self.setup_source()
        setup=self.root/"Setup";setup.mkdir()
        path=setup/"VideoReviewExports.json"
        old=[dict(session=f"20261108T100000_{i:09d}",preserved_payload=dict(number=i)) for i in range(1,16)]
        path.write_text(json.dumps(dict(exports=old)))
        new=dict(session=self.sid,observed_level_session=None,event_label="VillainEscape03",video_frame_count=1,
                 output="Windows/Review/event.mp4",source_final_status="stopped")
        with patch.object(sys,"argv",["export_review_videos.py","--evidence",str(self.root),"--event","VillainEscape03:"+self.sid]),\
             patch.object(export,"export",return_value=new) as create,patch("builtins.print"):
            export.main()
        actual=json.loads(path.read_text())["exports"]
        self.assertEqual(actual[:15],old)
        self.assertEqual(actual[-1]["event_label"],"VillainEscape03")
        self.assertIsNone(actual[-1]["observed_level_session"])
        self.assertEqual(create.call_args.kwargs["event"],"VillainEscape03")


if __name__=="__main__":unittest.main()

