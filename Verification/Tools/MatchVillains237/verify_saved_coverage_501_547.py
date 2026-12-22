"""Verify saved reference coverage without launching or changing the game."""
from pathlib import Path
import datetime as dt
import hashlib
import json

ROOT=Path(__file__).resolve().parents[3]
BASE=ROOT/'Verification/Evidence/MatchVillains237'
OUT=BASE/'Derived/Campaign501_600'
RUNS=BASE/'Derived/ContinuousCampaign501_600'
errors=[]
checked={}

def sha(path):
    h=hashlib.sha256()
    with path.open('rb') as stream:
        for chunk in iter(lambda:stream.read(8*1024*1024),b''):
            h.update(chunk)
    return h.hexdigest()

def verify(source):
    path=(ROOT/source['file']).resolve()
    assert path.is_relative_to(ROOT)
    key=path.relative_to(ROOT).as_posix()
    if key not in checked:
        checked[key]=sha(path) if path.is_file() else None
    good=checked[key]==source['sha256']
    if not good:errors.append(dict(file=key,expected=source['sha256'],actual=checked[key]))
    return good

index=json.loads((OUT/'StudyIndex.json').read_bytes())
levels=[]
boots=set()
for number in range(501,548):
    ledger_path=OUT/f'Layouts/Level{number}.json'
    wins=sorted(RUNS.glob(f'*/L{number}_A*_NativeHomeWin.json'))
    row=dict(level=number,reviewed_layout=ledger_path.is_file(),win_receipts=[],
             goal_trace=(OUT/f'GoalsByMove/Level{number}.csv').is_file(),
             status='partial_historical_coverage' if number<=530 else 'detailed_saved_reference')
    if ledger_path.is_file():
        ledger=json.loads(ledger_path.read_bytes())
        row['layout']=ledger_path.relative_to(ROOT).as_posix()
        row['opening_source_verified']=verify(ledger['reviewed_source'])
        boots.add((ROOT/ledger['reviewed_source']['file']).parents[1])
    for path in wins:
        win=json.loads(path.read_bytes())
        row['win_receipts'].append(path.relative_to(ROOT).as_posix())
        verify(win['home'])
        assert win['home']['reading']['level']==number+1
        boots.add((ROOT/win['home']['file']).parents[1])
    if number>=531:
        assert row['reviewed_layout'] and wins and row['goal_trace'],row
    levels.append(row)

videos=[]
for boot in sorted(boots):
    journal=boot/'Actions.jsonl'
    assert journal.is_file()
    for line in journal.read_text(encoding='utf-8').splitlines():
        entry=json.loads(line)
        if entry.get('phase')!='video_segment_saved':continue
        path=boot/entry['file']
        source=dict(file=path.relative_to(ROOT).as_posix(),sha256=entry['sha256'])
        verify(source)
        if path.is_file() and path.stat().st_size!=entry['bytes']:
            errors.append(dict(file=source['file'],reason='Video byte count differs'))
        videos.append(source)

manifest=json.loads((OUT/'RecoverySearch/MediaManifest.json').read_bytes())
for source in manifest:verify(source)
progress=json.loads((OUT/'Progress.json').read_bytes())
verify(dict(file=progress['external_progress']['source'],sha256=progress['external_progress']['sha256']))
scope_traces=json.loads((OUT/'GoalsByMove/Coverage.json').read_bytes())['levels']
scope_traces=[r for r in scope_traces if 531<=r['level']<=547]
result=dict(checked_utc=dt.datetime.now(dt.timezone.utc).isoformat(),range=[501,547],
    progress_saved_through=progress['cleared_through'],detailed_levels=list(range(531,548)),
    incomplete_historical_range=[501,530],levels=levels,
    finalized_recordings_in_relevant_boots=videos,recovered_original_media_count=len(manifest),
    checked_unique_file_hashes=len(checked),errors=errors,
    automatic_gesture_trace_rows=sum(r['transported_gestures'] for r in scope_traces),
    complete_automatic_goal_readings=sum(r['complete_goal_readings'] for r in scope_traces),
    qualification='Read-only audit of existing evidence. Native Home548 supports completion through547. Detailed531-547 layouts, opening screenshots, next-Home win proofs and goal trace files exist. All finalized video segments in their relevant boots and all18recovered originals were hash-checked. Videos include other levels/menus; this is not proof of uninterrupted footage for every move. Historical501-530 has partial recovered references, including identifiedLevel507 andHome508, but no complete per-level ledger. No emulator launch, gameplay, purchase, or progress mutation.')
folder=OUT/'CoverageChecks'
folder.mkdir(exist_ok=True)
stamp=dt.datetime.now(dt.timezone.utc).strftime('%Y%m%dT%H%M%S_%f')
report=folder/f'Coverage501_547_{stamp}.json'
report.write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
readme=report.with_suffix('.md')
readme.write_text('# Saved reference coverage: levels 501–547\n\n'
    f"Checked {result['checked_utc']}. Completion through547 is saved; detailed coverage is incomplete for501–530.\n\n"
    '| Range | Saved material | Status |\n| --- | --- | --- |\n'
    '| 501–530 | Home531 completion evidence; recovered Level507/Home508 and other unassigned clips | Partial: complete level-by-level layouts and attempt records were not found |\n'
    '| 531–547 | 17 reviewed layouts, opening screenshots, 17 native next-Home win receipts, original action journals, recordings and goal trace files | Detailed reference saved for every level |\n\n'
    f"Integrity check: {len(checked)} unique file hashes checked; {len(errors)} missing/changed files. "
    f"{len(videos)} finalized video segments from relevant emulator boots and {len(manifest)} recovered media originals checked. "
    f"Levels531–547 have {result['automatic_gesture_trace_rows']} automatic gesture trace rows; {result['complete_automatic_goal_readings']} have complete goal readings. "
    'These counts do not claim perfect footage coverage or a complete mechanic model.\n\n'
    f'[Machine-readable audit]({report.name}) · [Study index](../StudyIndex.html) · [Recovered Android media](../RecoverySearch/README.md)\n',encoding='utf-8')
print(json.dumps(dict(report=readme.relative_to(ROOT).as_posix(),detailed_levels=17,
    historical_range_partial=[501,530],checked_hashes=len(checked),videos=len(videos),errors=errors)))
assert not errors,errors
