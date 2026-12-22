"""Inventory each historical level; preserve the distinction between progress and references."""
from pathlib import Path
import datetime as dt
import hashlib
import json
import re
import subprocess

ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Verification/Evidence/MatchVillains237/Derived/Campaign501_600/CoverageChecks'
excluded=['**/.git/**','**/Library/**','**/Temp/**','**/obj/**','**/node_modules/**',
          '**/venv/**','**/GeneratedGradle/**','**/Gradle/**',
          '**/ReferenceDecodeCache*/**','**/__pycache__/**']
args=['rg','--files','--hidden','--no-ignore']
for pattern in excluded:args+=['-g','!'+pattern]
all_files=subprocess.run(args,cwd=ROOT,capture_output=True,text=True,encoding='utf-8',check=True).stdout.splitlines()

# Search metadata and notes as well as filenames. The result is a candidate
# inventory, not automatic proof that a document describes a particular level.
query=r'(?i)"level"\s*:\s*(?:50[1-9]|51[0-9]|52[0-9]|530)(?!\d)|\b(?:level|home)\s*(?:50[1-9]|51[0-9]|52[0-9]|530)\b|\bL(?:50[1-9]|51[0-9]|52[0-9]|530)_'
args=['rg','-l','--pcre2','--hidden','--no-ignore',query,'.',
      '-g','*.json','-g','*.jsonl','-g','*.md','-g','*.csv',
      '-g','!**/CoverageChecks/**','-g','!**/SourceSnapshots/**']
for pattern in excluded:args+=['-g','!'+pattern]
search=subprocess.run(args,cwd=ROOT,capture_output=True,text=True,encoding='utf-8')
assert search.returncode in (0,1,2),search.stderr
unreadable=[line for line in search.stderr.splitlines() if line.strip()]
assert all('Access is denied.' in line and ('Chapter7\\Effects\\Capture.json' in line or
    'Chapter7\\RepackedEffects\\Capture.json' in line) for line in unreadable),unreadable
content_candidates=search.stdout.splitlines()

def pin(relative):
    path=ROOT/relative
    assert path.is_file(),path
    return dict(file=path.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(path.read_bytes()).hexdigest())

home501=pin('Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_0c4e1289-ee11-4ff4-9bdd-c2abc2fbdc45/Screens/20261211T011146_605719300_Continuous_L501_HomeGuard.png')
recovery='Verification/Evidence/MatchVillains237/Derived/Campaign501_600/RecoverySearch/'
media={Path(r['file']).name:r for r in json.loads((ROOT/recovery/'MediaManifest.json').read_bytes())}
rows=[]
for number in range(501,531):
    tag=re.compile(rf'(?i)(?:^|[_ /-])(?:level|home|l|mv|guest)[ _-]*{number}(?=$|[_ ./-]|[A-Z][a-z])')
    candidates=[f for f in all_files if tag.search(f.replace('\\','/'))]
    layouts=[f for f in candidates if Path(f).name.lower()==f'level{number}.json']
    wins=[f for f in candidates if re.search(rf'(?i)L{number}_A\d+_NativeHomeWin\.json$',Path(f).name)]
    row=dict(level=number,complete_prepared_reference=False,reviewed_layout_files=layouts,
             native_clear_receipts=wins,status='no_identified_level_reference_found',sources=[],
             missing=['reviewed move limit and objectives','reviewed obstacle placement/mask',
                      'level-identified attempt/action record','verified level-specific clear'])
    assert not layouts and not wins,(number,layouts,wins)
    if number==501:
        row.update(status='lobby_and_unverified_filename_candidates',sources=[home501]+
            [pin(media[n]['file']) for n in ('MV501ActualBoard.mp4','Guest501ReinstallPlayTest.mp4')],
            note='Home501 is a lobby checkpoint. Two filenames mention501, but reviewed video samples do not establish that the board is level501. No prepared501layout or clear receipt found.')
    elif number==507:
        row.update(status='partial_identified_retry_and_opening',
            sources=[pin(media['MV600_20261211T173124Z.mp4']['file'])],
            observed_opening=dict(moves=19,figure_targets=22,Ice=24,Armadillos=2,Syrup=72),
            note='Literal Level507 retry identifies this recording. Reviewed opening and HUD provide partial reference; no complete layout ledger, action-by-action analysis or clear receipt found.')
        row['missing']=['reviewed obstacle placement/mask','complete attempt/action record','verified level-specific clear']
    elif number==508:
        row.update(status='lobby_checkpoint_only',
            sources=[pin(media['MV600_20261211T174424Z.mp4']['file'])],
            note='Home508 and Power Cards selection are visible. This proves prior completion through507, but is not a level508board reference or clear receipt.')
    else:
        row['note']='No reviewed level-specific board, layout, attempt record or clear receipt located. Home531 confirms prior campaign progress, not detailed reference preparation.'
    rows.append(row)

result=dict(checked_utc=dt.datetime.now(dt.timezone.utc).isoformat(),range=[501,530],
    enumerated_project_files=len(all_files),metadata_and_note_candidate_files=content_candidates,
    unrelated_effect_metadata_unreadable=unreadable,
    complete_prepared_levels=0,partial_or_lobby_levels=[501,507,508],
    without_identified_level_specific_material=[r['level'] for r in rows if not r['sources']],levels=rows,
    search_scope='Whole project including hidden/ignored files; generated engine/build/dependency caches excluded. Also checked the retained copies and manifest from the previous BlueStacks Android public-media search. Emulator was not launched in this check.',
    qualification='Unassigned raw recordings remain preserved and may contain more historical imagery. No level is assigned solely by filename, recording date, current completed progress or an unreviewed frame. No complete prepared reference set was located for any501-530level. This is a preparation/identification inventory, not a claim that no unidentified raw image can exist.')
report=OUT/'Individual501_530_PreparationCheck.json'
report.write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
lines=['# Reference preparation check: levels 501–530','',f"Checked {result['checked_utc']}.",'',
       '**Complete prepared sets found: 0 of 30.** Progress through these levels is saved, but that does not supply their individual reference material.','',
       '| Level | Existing material | Preparation status |','| --- | --- | --- |']
for row in rows:
    n=row['level']
    text={501:'Home 501 screenshot; two videos named for 501, with board identity unverified',
          507:'Identified Level 507 retry and 19-move opening; HUD goals retained',
          508:'Home 508 and Power Cards selection; no level 508 board identified'}.get(n,'No identified level-specific material found')
    lines.append(f'| {n} | {text} | Incomplete |')
lines+=['','Each complete set still needs a reviewed board/mask, move limit, objectives, obstacle placements/mechanics and source-linked attempt/outcome evidence. Level 507 has part of its opening information; its full prepared set remains incomplete.','',
        'The retained recovered recordings include unassigned footage. Those files are preserved, but their existence does not establish a prepared set for any particular missing level.','',
        '[Detailed inventory and source hashes](Individual501_530_PreparationCheck.json) · [Recovered Android media](../RecoverySearch/README.md) · [Current study index](../StudyIndex.html)','',
        f"Search scope: {len(all_files):,} project files including hidden/ignored files, excluding generated engine/build/dependency caches. Metadata/note candidates are listed in the JSON report. Previously recovered Android copies and their manifest were checked; BlueStacks was not launched.",'']
if unreadable:
    lines+=['Two unrelated Chapter 7 effect-capture metadata files were access-denied during the content search; their names are retained in the JSON scope notes. No permissions were changed.','']
report.with_suffix('.md').write_text('\n'.join(lines),encoding='utf-8')
print(json.dumps(dict(report=report.with_suffix('.md').relative_to(ROOT).as_posix(),complete=0,
    partial_or_lobby=[501,507,508],without_identified_material=27,content_candidates=content_candidates),ensure_ascii=True))
