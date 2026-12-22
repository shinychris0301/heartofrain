"""Reconcile saved read-only storage inventories; never edit original media."""
from pathlib import Path
from collections import Counter
import datetime
import hashlib
import json

ROOT=Path(__file__).resolve().parents[3]
BASE=ROOT/'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/StorageTrace20261213'
def read(path):return json.loads(path.read_bytes())
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def write(path,value):
    with path.open('x',encoding='utf-8') as f:json.dump(value,f,indent=2);f.write('\n')

copies={r['remote']:r for r in read(BASE/'RecoveredAdditional/CopyManifest.json')}
boot=ROOT/'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_389e9b97-b270-4d66-ba0d-f76030491851'
video=read(boot/'VideoState_bluestacks_389e9b97-b270-4d66-ba0d-f76030491851_adb5047.json')
assert video['status']=='stopped' and video['pending'] is None
resolved=[]
for row in read(BASE/'GuestToProjectHashMap.json'):
    matches=[c for c in row['host_candidates'] if c['matches_guest']]
    if matches:
        candidate=matches[0]['file']; expected=row['sha256'];kind='existing_same_name_and_hash'
    elif row['remote'] in copies:
        c=copies[row['remote']];candidate=c['file'];expected=row['sha256'];kind='new_preserved_guest_copy'
    elif Path(row['remote']).name=='MV237_20261213T132102_076254300_0001.mp4':
        candidate='Verification/Evidence/MatchVillains237/Setup/UnexpectedExit548Home/PendingOriginal.mp4'
        expected=row['sha256'];kind='existing_alias_identical_bytes'
    else:
        assert Path(row['remote']).name=='MV237_20261213T143549_744784000_0003.mp4',row
        segment=next(s for s in video['segments'] if Path(s['file']).name==Path(row['remote']).name)
        candidate=(boot/segment['file']).relative_to(ROOT).as_posix()
        expected=segment['sha256'];kind='active_at_inventory_then_finalized'
    actual=sha(ROOT/candidate)
    assert actual==expected,(candidate,expected,actual)
    resolved.append(dict(remote=row['remote'],inventory_sha256=row['sha256'],file=candidate,
        verified_project_sha256=actual,resolution=kind,
        identical_to_guest_inventory_snapshot=actual==row['sha256']))
write(BASE/'GuestToProjectResolution.json',resolved)

manifest=read(BASE/'MarkerScan/Manifest.json')
rows=[json.loads(line) for line in (BASE/'MarkerScan/LevelMarkerOCRRobust.jsonl').read_text(encoding='utf-8').splitlines()]
assert len(rows)==sum(len(s['frames']) for s in manifest['sources'])==983
for source in manifest['sources']:assert sha(ROOT/source['file'])==source['sha256']
hits=[r for r in rows if r['candidates']]
groups=[]
for source in manifest['sources']:
    name=source['file']; group=[r for r in hits if r['source']==name]
    if not group:continue
    counts=Counter(c['level'] for r in group for c in r['candidates'])
    groups.append(dict(source=name,candidate_frames=len(group),ocr_candidate_counts=dict(counts),
        reviewed_identity=507 if '173124Z' in name else 508,
        qualification='Candidate501 in174424Z frames24-26 is a false read of visible Home508; not evidence for501.' if '174424Z' in name else 'Literal Level507 failed/retry panel.'))
review=dict(frames=len(rows),sources=len(manifest['sources']),candidate_frames=len(hits),groups=groups,
    positive_controls='RobustOCRPositiveControls.json',
    manually_reviewed_frames=['MV600_20261211T173124Z/000032.png','MV600_20261211T174424Z/000024.png','MV600_20261211T174424Z/000025.png','MV600_20261211T174424Z/000026.png','MV600_20261211T174424Z/000052.png','MV501ActualBoard/000040.png'],
    method='Full-frame and two focused crops; 1fps for readable MP4s, every decoded frame for untimed repaired H264.',
    limitation='OCR is a candidate index, not exhaustive semantic review. Sampling can miss transitions under1second; unlabelled boards remain unassigned. No complete per-level reference set is inferred.')
write(BASE/'MarkerScan/ReviewedResults.json',review)

recovered=ROOT/'Verification/Evidence/MatchVillains237/RecoveredFromBlueStacks_20261212'
pngs=list(recovered.rglob('*.png'))
write(BASE/'RecoveredScreenshotFolderInventory.json',dict(folder=recovered.relative_to(ROOT).as_posix(),
    png_files=len(pngs),bytes=sum(p.stat().st_size for p in pngs),
    december11_or12_filename_matches=[p.relative_to(ROOT).as_posix() for p in pngs if '20261211' in p.name or '20261212' in p.name],
    qualification='Historical recovery folder date is not the capture date. Mostly195-200; later files include221,252,285,297,355,414,487. No identified501-530 capture. No original copy/deletion receipt located for this folder.'))
summary=dict(checked_utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),
    complete_prepared_levels_501_530=0,partial_or_lobby_levels=[501,507,508],
    without_identified_level_specific_material=[n for n in range(501,531) if n not in (501,507,508)],
    guest_research_media_at_inventory=len(resolved),resolution_counts=dict(Counter(r['resolution'] for r in resolved)),
    identical_guest_inventory_and_project_hashes=sum(r['identical_to_guest_inventory_snapshot'] for r in resolved),
    copied_four_guest_files_preserving_originals=True,
    shared_reference_copy=read(BASE/'SharedReferenceCopy.json'),marker_review='MarkerScan/ReviewedResults.json',
    research_guest_normal_close='Verification/Evidence/MatchVillains237/Setup/MaintenanceHome548Close_389e9b97-b270-4d66-ba0d-f76030491851_30868_134416461046365534.result.json',
    no_gameplay_inputs=True,cleared_through=547,next_level=548,next_unplayed_attempt=7,
    limitation='Present readable files were audited. This does not prove missing materials never existed, recover deleted bytes, or assign unlabelled/corrupt footage to levels.')
write(BASE/'Summary.json',summary)
print(json.dumps({k:summary[k] for k in ('complete_prepared_levels_501_530','guest_research_media_at_inventory','resolution_counts','identical_guest_inventory_and_project_hashes')}))
