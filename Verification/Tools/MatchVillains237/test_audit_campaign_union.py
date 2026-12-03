"""Offline synthetic coverage-accounting regressions; no device or pixel claims."""
from pathlib import Path
import hashlib
import json
import tempfile
import unittest

from audit_campaign_union import CoverageUnion, main


class UnionTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.base = Path(self.tmp.name)
        self.registry = b"level,status\n1,completed\n2,completed\n3,pending\n"
        (self.base/"Levels.csv").write_bytes(self.registry)
        (self.base/"ObservedLevels.json").write_text('{"pending":3}')
        self.old = dict(passed=True,requested_levels=100,registry_errors=[],prior_attempt_errors=[],
                        journal_snapshot_issues=[],registry_sha256=self.sha(self.registry),
                        sidecar_sha256="a"*64,registry_completed_count=2,
                        completed_with_passing_artifact_checks=2,
                        levels=[dict(level=n,registry_status="completed",artifact_checks_pass=True,
                                     errors=[],uncertainties=["Retained pixel limitations"]) for n in (1,2)])
        self.native = dict(schema_version=1,audit_kind="offline_native_campaign_bindings",
                           completed_levels=[],completed_level_count=0,level_rows=[])
        self.add_native(1)
        self.audit = CoverageUnion(self.base)

    @staticmethod
    def sha(raw):
        return hashlib.sha256(raw).hexdigest()

    def write(self,name,value):
        raw=json.dumps(value).encode()
        (self.base/name).write_bytes(raw)
        return self.sha(raw)

    def add_native(self,number,study="native_study",eligible=True):
        name=study+"_"+str(number)+".json"
        digest=self.write(name,dict(level=number,study_id=study,status="completed"))
        self.native["level_rows"].append(dict(level=number,study_id=study,asserted_status="completed",
            eligible_completed=eligible,errors=[],ledger=name,ledger_sha256=digest,
            accounting_status="qualified_retained_counter_transition"))
        self.native["completed_levels"]=sorted({r["level"] for r in self.native["level_rows"] if r["eligible_completed"]})
        self.native["completed_level_count"]=len(self.native["completed_levels"])

    def run_union(self):
        old_sha=self.write("original.json",self.old)
        native_sha=self.write("native.json",self.native)
        return self.audit.combine("original.json",old_sha,"native.json",native_sha)

    def test_replays_count_once_and_keep_profile_records(self):
        result=self.run_union()
        self.assertEqual(result["completed_levels"],[1,2])
        self.assertEqual(result["replayed_levels_counted_once"],[1])
        self.assertEqual(len(result["profile_completion_records"]),3)
        self.assertFalse(result["target_complete"])

    def test_new_native_level_adds_once_even_across_two_native_profiles(self):
        self.add_native(3);self.add_native(3,"second_native")
        result=self.run_union()
        self.assertEqual(result["completed_level_count"],3)
        self.assertEqual(result["new_native_levels"],[3])
        self.assertEqual(result["contiguous_completed_through"],3)

    def test_pending_native_row_never_supplies_coverage(self):
        self.add_native(3,eligible=False)
        self.assertEqual(self.run_union()["completed_level_count"],2)

    def test_later_sidecar_bytes_are_qualified_and_never_counted(self):
        (self.base/"ObservedLevels.json").write_text('{"completed":[1,2,3,4,5]}')
        result=self.run_union()
        self.assertEqual(result["completed_level_count"],2)
        self.assertFalse(result["sources"]["original_sidecar_binding"]["matches_frozen_audit"])

    def test_tampered_registry_or_native_ledger_rejected(self):
        for name in ("Levels.csv","native_study_1.json"):
            with self.subTest(name=name):
                saved=(self.base/name).read_bytes();(self.base/name).write_bytes(saved+b" ")
                with self.assertRaises(ValueError):self.run_union()
                (self.base/name).write_bytes(saved)

    def test_native_count_or_list_cannot_override_eligible_rows(self):
        for key,value in (("completed_level_count",3),("completed_levels",[1,3])):
            with self.subTest(key=key):
                saved=self.native[key];self.native[key]=value
                with self.assertRaises(ValueError):self.run_union()
                self.native[key]=saved

    def test_boolean_and_duplicate_levels_rejected(self):
        for value in ([True],[1,1]):
            with self.subTest(value=value):
                self.native["completed_levels"]=value
                with self.assertRaises(ValueError):self.run_union()

    def test_bad_original_or_native_assertion_rejected(self):
        for obj,key,value in ((self.old,"passed",False),
                              (self.old["levels"][0],"artifact_checks_pass",False),
                              (self.native["level_rows"][0],"eligible_completed",1),
                              (self.native["level_rows"][0],"errors",["Unresolved source"]),
                              (self.native["level_rows"][0],"asserted_status","pending")):
            with self.subTest(key=key):
                saved=obj[key];obj[key]=value
                with self.assertRaises(ValueError):self.run_union()
                obj[key]=saved

    def test_missing_hash_bindings_and_path_escape_rejected(self):
        row=self.native["level_rows"][0]
        for key,value in (("ledger_sha256",None),("ledger","../outside.json")):
            with self.subTest(key=key):
                saved=row[key];row[key]=value
                with self.assertRaises(ValueError):self.run_union()
                row[key]=saved

    def test_duplicate_native_profile_identity_rejected(self):
        self.native["level_rows"].append(dict(self.native["level_rows"][0]))
        with self.assertRaises(ValueError):self.run_union()

    def test_missing_level_prevents_target_completion(self):
        for number in range(3,101):
            if number != 99:self.add_native(number)
        result=self.run_union()
        self.assertFalse(result["target_complete"])
        self.assertEqual(result["missing_levels"],[99])
        self.assertEqual(result["contiguous_completed_through"],98)
        self.add_native(99)
        self.assertTrue(self.run_union()["target_complete"])

    def test_audit_bytes_must_match_explicit_pins(self):
        old_sha=self.write("original.json",self.old);native_sha=self.write("native.json",self.native)
        (self.base/"native.json").write_bytes((self.base/"native.json").read_bytes()+b" ")
        with self.assertRaises(ValueError):
            self.audit.combine("original.json",old_sha,"native.json",native_sha)

    def test_changed_ledger_identity_is_rejected_even_if_its_new_hash_is_supplied(self):
        row=self.native["level_rows"][0]
        row["ledger_sha256"]=self.write(row["ledger"],dict(level=2,study_id="native_study",status="completed"))
        with self.assertRaises(ValueError):self.run_union()

    def test_cli_refuses_overwriting_existing_output(self):
        old_sha=self.write("original.json",self.old);native_sha=self.write("native.json",self.native)
        out=self.base/"union.json"
        args=["--evidence",str(self.base),"--original-audit","original.json","--original-sha256",old_sha,
              "--native-audit","native.json","--native-sha256",native_sha,"--output",str(out)]
        self.assertEqual(main(args),0);raw=out.read_bytes()
        with self.assertRaises(FileExistsError):main(args)
        self.assertEqual(out.read_bytes(),raw)


if __name__ == "__main__":
    unittest.main()
