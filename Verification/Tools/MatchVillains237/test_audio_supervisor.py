"""Isolated file-integrity and handover-order regressions; no live APIs."""
import copy
import importlib.util
import json
from pathlib import Path
import shutil
import tempfile
import unittest
import wave
from unittest.mock import patch

SPEC = importlib.util.spec_from_file_location("audio_supervisor", Path(__file__).with_name("audio_supervisor.py"))
M = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(M)


class AudioIntegrity(unittest.TestCase):
    def setUp(self):
        cache = M.ROOT / ".verification-cache/MatchVillains237/AudioSupervisorTests"
        cache.mkdir(parents=True, exist_ok=True)
        self.cache = cache.resolve()
        self.temp = Path(tempfile.mkdtemp(dir=cache)).resolve()
        self.patch = patch.multiple(M, AUDIO=self.temp, EVIDENCE=self.temp)
        self.patch.start()
        self.wav = self.temp / "sample.wav"
        with wave.open(str(self.wav), "wb") as wav:
            wav.setparams((2, 2, 44100, 0, "NONE", "not compressed"))
            wav.writeframes(b"\x01\x00\x02\x00" * 8)
        self.csv = Path(str(self.wav) + ".packets.csv")
        self.csv.write_text("packet_index,frame_offset,frames,flags,device_position,qpc_position_100ns,host_elapsed_seconds,host_utc\n"
                            "0,0,3,0,0,1,0.1,2026-11-08T20:00:00+00:00\n"
                            "1,3,5,0,3,2,0.2,2026-11-08T20:00:00.1+00:00\n")
        self.receipt = Path(str(self.wav) + ".json")
        self.row = dict(status="completed_capture", error="", hwnd=M.HWND, pid=M.GAME_PID,
                        title=M.TITLE, process_start_utc="2026-11-08T14:38:22.1918593Z",
                        output=str(self.wav), packet_timing_csv=str(self.csv), frames=8, packets=2,
                        bytes=self.wav.stat().st_size, silent_frames=0, discontinuities=0,
                        timestamp_errors=0, nonzero_samples=16, stop_requested=True,
                        started_utc="2026-11-08T20:00:00Z", ended_utc="2026-11-08T20:00:01Z")
        self.save()

    def save(self):
        self.row.update(sha256=M.digest(self.wav), packet_timing_sha256=M.digest(self.csv))
        self.receipt.write_text(json.dumps(self.row))

    def tearDown(self):
        self.patch.stop()
        assert self.temp.is_relative_to(self.cache) and self.temp != self.cache
        shutil.rmtree(self.temp)

    def test_valid_wav_packet_totals(self):
        result = M.validate_audio(self.receipt, self.row["process_start_utc"])
        self.assertEqual((result["frames"], result["packets"]), (8, 2))

    def test_corrupt_pcm_hash_rejected(self):
        with self.wav.open("ab") as stream:
            stream.write(b"1234")
        with self.assertRaises(ValueError):
            M.validate_audio(self.receipt)

    def test_csv_offset_gap_rejected_even_with_updated_hash(self):
        self.csv.write_text(self.csv.read_text().replace("1,3,5,", "1,4,5,"))
        self.save()
        with self.assertRaises(ValueError):
            M.validate_audio(self.receipt)

    def test_packet_frame_total_rejected(self):
        self.csv.write_text(self.csv.read_text().replace("1,3,5,", "1,3,4,"))
        self.save()
        with self.assertRaises(ValueError):
            M.validate_audio(self.receipt)

    def test_failed_api_receipt_rejected(self):
        self.row.update(status="error", error="Stop failed")
        self.save()
        with self.assertRaises(ValueError):
            M.validate_audio(self.receipt)

    def test_receipt_target_and_process_start_binding(self):
        self.row["title"] = "Other app"
        self.save()
        with self.assertRaises(ValueError):
            M.validate_audio(self.receipt)
        self.row["title"] = M.TITLE
        self.save()
        with self.assertRaises(ValueError):
            M.validate_audio(self.receipt, "2026-11-08T00:00:00Z")

    def test_ready_output_binding(self):
        worker = M.paths(self.temp / "new")
        good = dict(status="recording", pid=M.GAME_PID, hwnd=M.HWND, title=M.TITLE,
                    maximum_seconds=3600, output=worker["output"], stop_file=worker["stop"],
                    started_utc="2026-11-08T20:00:00Z")
        M.check_ready(worker, good)
        bad = copy.deepcopy(good)
        bad["output"] = str(self.temp / "different.wav")
        with self.assertRaises(ValueError):
            M.check_ready(worker, bad)

    def test_path_escape_rejected(self):
        with self.assertRaises(ValueError):
            M.scoped(self.temp.parent / "outside.wav")

    def test_restart_reloads_all_retained_segments_and_deduplicates_legacy(self):
        supervisor=M.Supervisor.__new__(M.Supervisor)
        supervisor.report={"supervised_final_segments":[{"receipt":"sample.wav.json"},{"receipt":"later.wav.json"}],
                           "campaign_companion":{"final_receipt":"sample.wav.json"}}
        supervisor.expected_start=self.row["process_start_utc"];supervisor.segments={}
        with patch.object(M,"validate_audio",side_effect=lambda path,start:dict(receipt=Path(path).name)) as validate, \
             patch.object(M,"event"),patch.object(supervisor,"report_update") as publish:
            supervisor.history()
        self.assertEqual(validate.call_count,2)
        self.assertEqual(set(supervisor.segments),{"sample.wav.json","later.wav.json"})
        publish.assert_called_once()

    def test_failed_restart_history_is_not_published_as_validated(self):
        supervisor=M.Supervisor.__new__(M.Supervisor)
        supervisor.report={"supervised_final_segments":[{"receipt":"later.wav.json"}]}
        supervisor.expected_start=self.row["process_start_utc"];supervisor.segments={}
        with patch.object(M,"validate_audio",side_effect=ValueError("retained hash mismatch")), \
             patch.object(supervisor,"report_update") as publish:
            with self.assertRaises(ValueError):supervisor.history()
        publish.assert_not_called()

    def test_atomic_state_publication_retries_transient_sharing_denial(self):
        destination=self.temp/"state.json";replace=M.os.replace;calls=[]
        def transient(source,target):
            calls.append(source)
            if len(calls)<3:raise PermissionError("transient sharing denial")
            replace(source,target)
        with patch.object(M.os,"replace",side_effect=transient):M.write(destination,{"complete":True})
        self.assertEqual(json.loads(destination.read_text()),{"complete":True})
        self.assertEqual(len(calls),3)
        self.assertEqual(len(set(calls)),1)


class HandoverOrder(unittest.TestCase):
    def test_next_ready_then_two_second_overlap_then_prior_stop(self):
        calls = []
        result = M.handover("old", lambda: calls.append("start") or "new",
            lambda x: calls.append(("ready", x)),
            lambda x, seconds: calls.append(("overlap", x, seconds)),
            lambda x, why: calls.append(("stop", x)),
            lambda x: calls.append(("finalize", x)), lambda: False)
        self.assertEqual(result, "new")
        self.assertEqual(calls, ["start", ("ready", "new"), ("overlap", "new", 2),
                                 ("stop", "old"), ("finalize", "old")])

    def test_ready_failure_does_not_issue_rollover_stop(self):
        calls = []
        def fail(_):
            raise RuntimeError("API failed")
        with self.assertRaises(RuntimeError):
            M.handover("old", lambda: "new", fail, lambda *x: calls.append("overlap"),
                       lambda *x: calls.append("stop"), lambda *x: calls.append("finalize"), lambda: False)
        self.assertEqual(calls, [])

    def test_global_stop_prevents_new_worker(self):
        with self.assertRaises(M.StopRequested):
            M.handover("old", lambda: self.fail("launch after stop"), None, None, None, None, lambda: True)

    def test_global_stop_during_overlap_prevents_handover_stop(self):
        stopping, calls = [False], []
        with self.assertRaises(M.StopRequested):
            M.handover("old", lambda: "new", lambda _: None,
                lambda *x: stopping.__setitem__(0, True),
                lambda *x: calls.append("stop"), lambda *x: calls.append("finalize"),
                lambda: stopping[0])
        self.assertEqual(calls, [])


if __name__ == "__main__":
    unittest.main()
