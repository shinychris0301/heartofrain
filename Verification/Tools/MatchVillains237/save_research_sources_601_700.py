"""Preserve current research tooling beside source hashes; never edits originals."""

from pathlib import Path

import datetime as dt

import hashlib

import json



ROOT=Path(__file__).resolve().parents[3]

P=ROOT/'.verification-cache/MatchVillains237/Proposals'

OUT=ROOT/'Verification/Evidence/MatchVillains237/Derived/Campaign601_700/SourceSnapshots'

OUT.mkdir(exist_ok=True)

files=[P/name for name in ('accelerated_campaign_v151.py','continuous_campaign_301_400.py',

    'short_session_301_400.py','stalled_opening400.py','native_home_level400.py','start_confirmed_home.py','Native7354ReviewedOrbs.json',

    'owned_starters.py','owned_starters7354.py','OwnedStarter7354Pins.json','chicken_coops500.py',

    'coil_charge400.py','coil_opportunities400.py','strong_settling_choice400.py','blueprint_pins500.py','soil_stage277.py',

    'play_icy_conveyor400.py','icy_conveyor400.py','icy_line_choices400.py',
    'stopped_continuous_controller400.py','manual_menu_step201.py','manual_recorded_capture.py','return_home_after_native_loss_301_400.py','finish_loss_restart700.py','close_reviewed_home700.py','settle_earned_pinata601.py')]

files+=list(Path(__file__).parent.glob('*601_700.py'))

files+=[Path(__file__).parent/name for name in ('write_reviewed_opening.py','audit_native7354_orbs.py',

    'campaign_range.py','inspect_reference_frame.py','audit_native7354_starters.py','index_recovered_android_media.py','close_capture_stall_home537.py','prepare_recovery_home537.py',

    'record_reviewed_manual_win.py','record_reviewed_manual_loss.py','reviewed_automatic_finish.py','opening_counter_settlement.py','team_duel_earned_spins.py')]

records=[]

for source in files:

    raw=source.read_bytes()

    digest=hashlib.sha256(raw).hexdigest()

    dest=OUT/f'Current_{digest[:12]}_{source.name}'

    if dest.exists():assert dest.read_bytes()==raw

    else:dest.write_bytes(raw)

    records.append(dict(source=source.relative_to(ROOT).as_posix(),sha256=digest,snapshot=dest.relative_to(ROOT).as_posix()))

stamp=dt.datetime.now(dt.timezone.utc).strftime('%Y%m%dT%H%M%S_%f')

(OUT/f'Phase_{stamp}.json').write_text(json.dumps(records,indent=2)+'\n',encoding='utf-8')

print(json.dumps(dict(sources=len(records),phase=stamp)))

