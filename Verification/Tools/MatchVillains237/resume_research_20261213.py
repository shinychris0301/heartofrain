"""Bind the owner's advanced Play profile to a fresh recorded research epoch.

No Android input, package change, private save read, or historical clear receipt
is created here. The visually inspected Home 531 is the reconciliation source.
"""
from pathlib import Path
import datetime as dt
import hashlib
import json
import sys

ROOT = Path(__file__).resolve().parents[3]
PROPOSALS = ROOT / '.verification-cache/MatchVillains237/Proposals'
sys.path[:0] = [str(PROPOSALS / 'MaintenanceToolkit'), str(Path(__file__).parent)]
from maintenance_common import (StudyPaths, Target, WindowsBackend, coordinator,
    exact_host, unique_main_window, write_immutable, encode_json, digest, require)
from maintenance_revalidate import package_lines
from bluestacks_target import listener_owners

IMAGE = r'C:\Program Files\BlueStacks_polar\HD-Player.exe'
IMAGE_SHA = 'bdca1c9a8441a01bf0896cd05b7eddf7924fe9881ebd73eadb2c6226911ee493'
NEW = Target('127.0.0.1:6610', 10520, IMAGE, 134416210132707655,
             '15070400-3eb6-4f8a-b1ba-3379fb753357')
paths, backend = StudyPaths(ROOT), WindowsBackend()
resume = ROOT / 'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/Resume20261213'
current_path = PROPOSALS / 'CurrentContinuation.json'
source = resume / 'SettledScreen.png'

with coordinator(paths, 'owner_advanced_profile_resume_20261213'):
    require(digest(source.read_bytes()) == 'fa17bb02c259195fe4f723c8a73eb48e96bffd38409bbc19712dc71f40652816',
            'Reviewed Home 531 source changed')
    state_raw = current_path.read_bytes()
    state = json.loads(state_raw)
    require(state['current_level'] == 501 and state['active_exec_session'] is None,
            'Historical checkpoint differs')
    require(listener_owners(6610) == [NEW.host_pid], 'Exact research listener differs')
    exact_host(backend, NEW, IMAGE_SHA)
    window = unique_main_window(backend, NEW)
    require(backend.metadata(paths.adb, NEW, 'boot-id').strip() == NEW.boot_id, 'Guest boot differs')
    lines = package_lines(backend.metadata(paths.adb, NEW, 'package'), 7354, 'com.android.vending')
    old_hold = paths.hold.read_bytes()
    write_immutable(resume / 'PriorContinuation.json', state)
    write_immutable(resume / 'PriorHold.json', json.loads(old_hold))
    epoch = paths.epoch(NEW)
    epoch.mkdir(exist_ok=False)
    write_immutable(epoch / 'InstalledPackage.json', dict(target=NEW.record(), package='com.goodjobgames.matchvillains', metadata_lines=lines))
    receipt = resume / 'Reconciliation.json'
    hold = dict(schema_version=1, state='RELEASED', target_serial=NEW.serial,
        host_pid=NEW.host_pid, boot_id=NEW.boot_id, guest_capture_allowed=True,
        guest_input_allowed=True, released_utc=dt.datetime.now(dt.timezone.utc).isoformat(),
        authorization='Owner requests normal recorded gameplay through level 600 on existing BlueStacks profile.',
        prior_hold_sha256=digest(old_hold), prior_hold_archive=str((resume/'PriorHold.json').relative_to(paths.base)),
        revalidation=str(receipt.relative_to(paths.base)),
        scope='Exact research host and boot, Play-installed version7354; ordinary UI capture and input only.')
    hold_raw = encode_json(hold)
    temp = paths.hold.with_suffix('.resume.tmp')
    temp.write_bytes(hold_raw)
    temp.replace(paths.hold)
    adapter = PROPOSALS / 'root_live_home531_10520.py'
    previous = ROOT / state['adapter']
    text = previous.read_text(encoding='utf-8')
    old = state['emulator']
    text = text.replace('"127.0.0.1:6610", '+str(old['pid'])+',', '"127.0.0.1:6610", '+str(NEW.host_pid)+',')
    text = text.replace(str(old['filetime']),str(NEW.host_creation_filetime)).replace(old['boot'],NEW.boot_id)
    with adapter.open('x',encoding='utf-8') as stream: stream.write(text)
    state.update(current_level=531, cleared_through=530, current_attempt=1,
        adapter=adapter.relative_to(ROOT).as_posix(), active_exec_session=None,
        emulator=dict(pid=NEW.host_pid,filetime=NEW.host_creation_filetime,boot=NEW.boot_id,
                      serial=NEW.serial,adb_server_port=5047,hold_sha256=digest(hold_raw)),
        reference_version_code=7354, reference_version_observation=receipt.relative_to(ROOT).as_posix(),
        external_progress=dict(from_level=501,through_level=530,
            source=source.relative_to(ROOT).as_posix(),sha256=digest(source.read_bytes()),
            qualification='Home531 visually observed. No attempt-level media or own-agent clear receipts for501–530 are asserted.'),
        updated_utc=dt.datetime.now(dt.timezone.utc).isoformat(),
        notes='Resume at visually verified Home531 on Play7354. Record all subsequent inputs; historical501–530 details remain unverified.')
    for key in ('resume_checkpoint','resume_expected_moves','continuous_driver'):
        state.pop(key,None)
    for target in (current_path, resume.parent/'Progress.json'):
        target.write_text(json.dumps(state,indent=2)+'\n',encoding='utf-8')
    outcome=dict(status='RELEASED',target=NEW.record(),native_home_level=531,
        verified_version_code=7354,installed_package_lines=lines,window=window,
        original_continuation_sha256=digest(state_raw),prior_hold_sha256=digest(old_hold),
        hold_sha256=digest(hold_raw),home_source=state['external_progress'],
        qualification='Owner-advanced profile reconciled from visible UI. No historical per-level wins inferred.')
    write_immutable(receipt,outcome)
    print(json.dumps(outcome))
