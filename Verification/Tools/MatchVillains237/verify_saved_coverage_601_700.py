"""Audit retained reference files without launching or changing BlueStacks."""
from pathlib import Path
import argparse
import csv
import datetime as dt
import hashlib
import json

from campaign_range import span_for_target

ROOT = Path(__file__).resolve().parents[3]
BASE = ROOT / 'Verification/Evidence/MatchVillains237'
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--from-level', type=int)
parser.add_argument('--through', type=int, required=True)
args = parser.parse_args()
span = span_for_target(args.through)
first, last = map(int, span.split('_'))
args.from_level = args.from_level if args.from_level is not None else first
assert 601 <= first <= args.from_level <= args.through <= last
OUT = BASE / f'Derived/Campaign{span}'
RUNS = BASE / f'Derived/ContinuousCampaign{span}'
prior = f'Campaign{first - 100}_{first - 1}'
progress = json.loads((OUT / 'Progress.json').read_bytes())
assert args.through <= progress['cleared_through'], 'Requested range is not cleared'
checked, errors, boots, levels = {}, [], set(), []


def sha(path):
    digest = hashlib.sha256()
    with path.open('rb') as stream:
        for chunk in iter(lambda: stream.read(8 * 1024 * 1024), b''):
            digest.update(chunk)
    return digest.hexdigest()


def verify(source):
    path = (ROOT / source['file']).resolve()
    assert path.is_relative_to(ROOT)
    key = path.relative_to(ROOT).as_posix()
    if key not in checked:
        checked[key] = sha(path) if path.is_file() else None
    good = checked[key] == source['sha256']
    if not good:
        errors.append(dict(file=key, expected=source['sha256'], actual=checked[key]))
    return good


expanded_json=set()
def inspect_pins(value):
    if isinstance(value,list):
        for item in value:inspect_pins(item)
    elif isinstance(value,dict):
        if isinstance(value.get('file'),str) and isinstance(value.get('sha256'),str):
            good=verify(value);path=(ROOT/value['file']).resolve()
            if path.is_relative_to(BASE/'ADBBlueStacks'):
                relative=path.relative_to(BASE/'ADBBlueStacks')
                if relative.parts[0].startswith('Boot_'):boots.add(BASE/'ADBBlueStacks'/relative.parts[0])
            if good and path.suffix=='.json' and path not in expanded_json:
                expanded_json.add(path);inspect_pins(json.loads(path.read_bytes()))
        for item in value.values():inspect_pins(item)

for number in range(args.from_level, args.through + 1):
    ledger_path = OUT / f'Layouts/Level{number}.json'
    ledger = json.loads(ledger_path.read_bytes())
    assert ledger['level'] == number and ledger.get('mask_review_complete', True)
    assert sum(map(len, ledger['playable_rows'])) == ledger['physical_cells']
    opening_ok = verify(ledger['reviewed_source'])
    boots.add((ROOT / ledger['reviewed_source']['file']).parents[1])
    wins = sorted(RUNS.glob(f'*/L{number}_A*_NativeHomeWin.json'))
    assert wins, f'No saved native win for {number}'
    for path in wins:
        win = json.loads(path.read_bytes())
        assert win['level'] == number and win['result'] == 'win'
        assert win['home']['reading']['level'] == number + 1
        inspect_pins(win)
        boots.add((ROOT / win['home']['file']).parents[1])
    for path in sorted(RUNS.glob(f'*/L{number}_A*_NativeLoss.json')):
        inspect_pins(json.loads(path.read_bytes()))
    for path in sorted((OUT/'PowerCombinations').glob(f'L{number}_*/Sources.json')):
        inspect_pins(json.loads(path.read_bytes()))
    trace = OUT / f'GoalsByMove/Level{number}.csv'
    rows = list(csv.DictReader(trace.open(encoding='utf-8', newline='')))
    assert rows, f'No saved automatic trace for {number}'
    for row in rows:
        verify(dict(file=row['screenshot'], sha256=row['sha256']))
        boots.add((ROOT / row['screenshot']).parents[1])
    levels.append(dict(level=number, ledger=ledger_path.relative_to(ROOT).as_posix(),
                       opening_verified=opening_ok,
                       native_wins=[p.relative_to(ROOT).as_posix() for p in wins],
                       automatic_trace_rows=len(rows),
                       complete_goal_readings=sum(r['reading'] == 'observed' for r in rows)))

videos, journals = [], []
for boot in sorted(boots):
    journal = boot / 'Actions.jsonl'
    assert journal.is_file()
    journals.append(dict(file=journal.relative_to(ROOT).as_posix(), sha256=sha(journal)))
    for line in journal.read_text(encoding='utf-8').splitlines():
        entry = json.loads(line)
        if entry.get('phase')=='capture':
            capture=boot/entry['file']
            verify(dict(file=capture.relative_to(ROOT).as_posix(),sha256=entry['sha256']))
        if entry.get('phase') not in ('video_segment_saved', 'video_segment_recovered'):
            continue
        path = boot / entry['file']
        source = dict(file=path.relative_to(ROOT).as_posix(), sha256=entry['sha256'])
        verify(source)
        if path.is_file() and path.stat().st_size != entry['bytes']:
            errors.append(dict(file=source['file'], reason='Video byte count differs'))
        videos.append(source)
manifest=[]
result = dict(checked_utc=dt.datetime.now(dt.timezone.utc).isoformat(),
              requested_through=args.through, progress_saved_through=progress['cleared_through'],
              detailed_range=[args.from_level, args.through], prior_archive=f'../{prior}',
              levels=levels, finalized_recordings_in_relevant_boots=videos,
              action_journal_snapshots=journals, recovered_original_media_count=len(manifest),
              checked_unique_file_hashes=len(checked), errors=errors,
              qualification='Filesystem integrity audit of native reference sources; not a new game or Unity test. '
              'Reviewed openings, native next-Home wins and source-hashed automatic goal traces exist for the detailed range. '
              'All journaled capture hashes and finalized recordings in relevant boots are checked, including recursively pinned tool, entry and Continue reviews and source galleries. '
              'This does not prove uninterrupted footage, every mechanic, or optimal play. '
              'No emulator launch, input, purchase, or progress mutation.')
folder = OUT / 'CoverageChecks'
folder.mkdir(exist_ok=True)
stamp = dt.datetime.now(dt.timezone.utc).strftime('%Y%m%dT%H%M%S_%f')
report = folder / f'Coverage{args.from_level}_{args.through}_{stamp}.json'
report.write_text(json.dumps(result, indent=2) + '\n', encoding='utf-8')
report.with_suffix('.md').write_text(
    f'# Saved reference coverage for levels {args.from_level} to {args.through}\n\n'
    f'Checked {result["checked_utc"]}. Detailed sources are saved for levels {args.from_level} to {args.through}. '
    f'Earlier evidence is described in {prior}.\n\n'
    f'{len(levels)} reviewed layouts and native next-Home win records; '
    f'{sum(v["automatic_trace_rows"] for v in levels)} automatic gesture trace rows; '
    f'{len(checked)} unique file hashes checked; {len(errors)} missing or changed files. '
    f'{len(videos)} finalized recordings and {len(manifest)} recovered originals checked. '
    'These counts do not establish perfect footage coverage or a complete mechanic model.\n\n'
    f'[Machine-readable audit]({report.name}) | [Study index](../StudyIndex.html) | '
    f'[Earlier archive](../../{prior}/README.md)\n', encoding='utf-8')
print(json.dumps(dict(report=report.relative_to(ROOT).as_posix(), detailed_levels=len(levels),
                      checked_hashes=len(checked), finalized_recordings=len(videos), errors=errors)))
assert not errors, errors
