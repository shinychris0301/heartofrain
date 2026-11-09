"""Filesystem-only regression checks for state publication; no window/device/input calls."""
import ctypes as ct
from ctypes import wintypes as wt
import importlib.util
import json
import os
from pathlib import Path
import tempfile
import threading
import time
import types
import unittest
from unittest import mock

spec=importlib.util.spec_from_file_location("state_publication_under_test",Path(__file__).with_name("windows_observe.py"))
m=importlib.util.module_from_spec(spec)
spec.loader.exec_module(m)
A="20261108T232034_463112100"
B="20261108T233034_463112100"


class PublicationChecks(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory(dir=m.ROOT/".verification-cache/MatchVillains237")
        self.previous_out=m.OUT
        m.OUT=Path(self.temp.name)
        self.target=types.SimpleNamespace(hwnd=1,pid=2,title="isolated")
    def tearDown(self):
        m.OUT=self.previous_out
        self.temp.cleanup()
    def state(self,sid,status):
        return dict(session=sid,status=status,sampled_frames=3)

    def test_unique_complete_temporary_files(self):
        destination=m.OUT/"test.json";sources=[];replace=m.os.replace
        def tracked(source,target):
            sources.append(str(source));self.assertEqual(json.loads(Path(source).read_text())["value"],len(sources))
            replace(source,target)
        with mock.patch.object(m.os,"replace",side_effect=tracked):
            m.atomic_state_json(destination,{"value":1});m.atomic_state_json(destination,{"value":2})
        self.assertEqual(len(set(sources)),2)
        self.assertEqual(json.loads(destination.read_text()),{"value":2})
        self.assertFalse(list(m.OUT.glob("*.tmp")))

    def test_permission_retry_recovers(self):
        destination=m.OUT/"retry.json";replace=m.os.replace;calls=0
        def transient(source,target):
            nonlocal calls
            calls+=1
            if calls<=2:raise PermissionError("injected sharing violation")
            replace(source,target)
        with mock.patch.object(m.os,"replace",side_effect=transient):
            self.assertEqual(m.atomic_state_json(destination,{"complete":True}),2)
        self.assertTrue(json.loads(destination.read_text())["complete"])

    def test_exhausted_retry_keeps_previous_complete_state(self):
        destination=m.OUT/"bounded.json";destination.write_text('{"old":true}')
        with mock.patch.object(m.os,"replace",side_effect=PermissionError("permanent")):
            with self.assertRaises(PermissionError):
                m.atomic_state_json(destination,{"new":True},retry_seconds=0)
        self.assertEqual(json.loads(destination.read_text()),{"old":True})
        self.assertFalse(list(m.OUT.glob("*.tmp")))

    def test_new_session_cannot_claim_active_owner(self):
        m.save_state(self.target,self.state(A,"recording"))
        with self.assertRaises(m.SessionOwnershipError):
            m.save_state(self.target,self.state(B,"starting"),claim=True)
        self.assertEqual(json.loads(m.state_path(self.target).read_text())["session"],A)

    def test_late_old_final_receipt_cannot_overwrite_new_owner(self):
        m.save_state(self.target,self.state(A,"stopped"))
        m.save_state(self.target,self.state(B,"starting"),claim=True)
        self.assertFalse(m.save_state(self.target,self.state(A,"error")))
        self.assertEqual(json.loads(m.state_path(self.target).read_text())["session"],B)
        self.assertEqual(json.loads((m.OUT/("VideoSession_"+A+".json")).read_text())["status"],"error")

    def test_finalized_session_cannot_regress_to_recording(self):
        m.save_state(self.target,self.state(A,"stopped"))
        with self.assertRaises(m.SessionOwnershipError):
            m.save_state(self.target,self.state(A,"recording"))

    def test_simultaneous_old_final_and_new_claim_remain_fenced(self):
        m.save_state(self.target,self.state(A,"stopped"))
        barrier=threading.Barrier(2);errors=[]
        def old():
            try:
                barrier.wait()
                for _ in range(4):m.save_state(self.target,self.state(A,"error"))
            except Exception as e:errors.append(e)
        def new():
            try:barrier.wait();m.save_state(self.target,self.state(B,"starting"),claim=True)
            except Exception as e:errors.append(e)
        threads=[threading.Thread(target=old),threading.Thread(target=new)]
        for t in threads:t.start()
        for t in threads:t.join(5)
        self.assertFalse(errors)
        self.assertFalse(any(t.is_alive() for t in threads))
        self.assertEqual(json.loads(m.state_path(self.target).read_text())["session"],B)

    def test_immutable_failure_receipt_when_shared_publish_stays_denied(self):
        with mock.patch.object(m,"save_state",side_effect=PermissionError("shared publication denied")):
            m.publish_failure_state(self.target,self.state(A,"recording"),PermissionError("original rename denied"))
        paths=list(m.OUT.glob("PublicationFailure_*.json"));self.assertEqual(len(paths),1)
        failure=json.loads(paths[0].read_text())
        self.assertEqual(failure["status"],"error")
        self.assertEqual(failure["wrapper_failure_kind"],"state_publication")
        self.assertTrue(failure["shared_state_not_updated"])

    @unittest.skipUnless(os.name=="nt","Windows file-sharing regression")
    def test_real_windows_reader_temporarily_denies_atomic_rename(self):
        destination=m.OUT/"native-share.json";destination.write_text('{"old":true}')
        kernel=ct.WinDLL("kernel32",use_last_error=True)
        kernel.CreateFileW.argtypes=[wt.LPCWSTR,wt.DWORD,wt.DWORD,ct.c_void_p,wt.DWORD,wt.DWORD,wt.HANDLE]
        kernel.CreateFileW.restype=wt.HANDLE
        kernel.CloseHandle.argtypes=[wt.HANDLE];kernel.CloseHandle.restype=wt.BOOL
        handle=kernel.CreateFileW(str(destination),0x80000000,3,None,3,0,None)
        self.assertNotIn(handle,(None,ct.c_void_p(-1).value))
        result=[];errors=[]
        def writer():
            try:result.append(m.atomic_state_json(destination,{"new":True}))
            except Exception as e:errors.append(e)
        thread=threading.Thread(target=writer);thread.start()
        try:time.sleep(.15)
        finally:kernel.CloseHandle(handle)
        thread.join(4)
        self.assertFalse(thread.is_alive());self.assertFalse(errors)
        self.assertGreater(result[0],0)
        self.assertEqual(json.loads(destination.read_text()),{"new":True})


if __name__=="__main__":
    unittest.main()

