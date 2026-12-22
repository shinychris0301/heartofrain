"""Catalogue transported power pairs from retained native decision journals.

No device calls. Manual gestures are separate; an unresolved debit is not a miss.
"""
from pathlib import Path
import argparse
from collections import Counter
import csv
import datetime as dt
import hashlib
import html
import json
import os
import re

from campaign_range import span_for_target

ROOT = Path(__file__).resolve().parents[3]
BASE = ROOT / 'Verification/Evidence/MatchVillains237'
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--through', type=int, required=True)
args = parser.parse_args()
span = span_for_target(args.through)
first = int(span.split('_')[0])
assert first >= 601
OUT = BASE / f'Derived/Campaign{span}'
boots = set()
for path in (BASE / f'Derived/ContinuousCampaign{span}').glob('*/Level*_ProvisionalLayout.json'):
    value = json.loads(path.read_bytes())
    if first <= value['level'] <= args.through:
        boots.add((ROOT / value['reviewed_source']['file']).parents[1])
items = []
for boot in sorted(boots):
    actions = [json.loads(line) for line in (boot / 'Actions.jsonl').read_text(encoding='utf-8').splitlines()]
    completed = {row['action_id'] for row in actions
                 if row.get('phase') == 'dispatch_result' and row.get('dispatch_status') == 'adb_completed'}
    captures = {Path(row['file']).name: row['sha256'] for row in actions
                if row.get('phase') == 'capture' and row.get('file') and row.get('sha256')}
    for journal in boot.glob('Fullscreen*Decisions.jsonl'):
        match = re.fullmatch(r'Fullscreen(\d+)Decisions.jsonl', journal.name)
        if not match or not first <= int(match[1]) <= args.through:
            continue
        pending, last = None, None
        for line in journal.read_text(encoding='utf-8').splitlines():
            row = json.loads(line)
            phase = row.get('phase')
            if phase == 'decision':
                pending = row
                last = None
            elif phase == 'transport_completed' and pending:
                move = pending['move']
                action_id = row['receipt']['action_id']
                assert action_id in completed
                if move['action'] in ('known_power_combo', 'known_reference_orb_orb'):
                    source = Path(pending['frame'])
                    assert source.parent == boot / 'Screens'
                    digest = hashlib.sha256(source.read_bytes()).hexdigest()
                    assert captures.get(source.name) == digest, 'Native witness missing or changed'
                    after = Path(row['receipt']['file'])
                    assert after.parent == boot / 'Screens'
                    after_digest = hashlib.sha256(after.read_bytes()).hexdigest()
                    assert captures.get(after.name) == after_digest, 'Native after-frame missing or changed'
                    powers = move.get('power_types', ['Orb', 'Orb'])
                    last = dict(level=int(match[1]), label=pending['label'],
                                utc=pending['utc'], moves_before=pending['expected'],
                                pair=' + '.join(sorted(powers)),
                                from_cell=move['from_cell'], to_cell=move.get('to_cell'),
                                action_id=action_id, exact_debit_in_this_batch=False,
                                source=source.relative_to(ROOT).as_posix(), sha256=digest,
                                after_source=after.relative_to(ROOT).as_posix(), after_sha256=after_digest,
                                journal=journal.relative_to(ROOT).as_posix())
                    items.append(last)
                pending = None
            elif phase == 'exact_debit_observed' and last:
                last['exact_debit_in_this_batch'] = True
                last = None
            elif phase == 'batch_end':
                pending, last = None, None
items.sort(key=lambda row: row['utc'])
assert len({row['action_id'] for row in items}) == len(items)
dest = OUT / 'PowerPairCatalogue'
dest.mkdir(exist_ok=True)
if items:
    with (dest / 'TransportedPairs.csv').open('w', encoding='utf-8', newline='') as stream:
        writer = csv.DictWriter(stream, fieldnames=list(items[0]))
        writer.writeheader()
        writer.writerows(items)
counts = Counter(row['pair'] for row in items)
value = dict(updated_utc=dt.datetime.now(dt.timezone.utc).isoformat(),
             requested_through=args.through, transported_pairs=len(items),
             levels_with_pairs=sorted({row['level'] for row in items}),
             pair_counts=dict(sorted(counts.items())),
             exact_debits_in_original_batch=sum(row['exact_debit_in_this_batch'] for row in items),
             qualification='Transported automatic and standalone qualified pair inputs only; manual pairs are in per-attempt reviews. '
             'Every input is matched to its native dispatch ID and source screenshot hash. '
             'An absent exact debit in this batch can be resolved later by the controller or native outcome; it is not a confirmed non-debit. '
             'Pairs are screenshot classifications; these counts do not measure damage, projectile counts, win contribution or optimal play.')
(dest / 'Summary.json').write_text(json.dumps(value, indent=2) + '\n', encoding='utf-8')
lines = ['# Recorded power-pair catalogue', '',
         f"Through the saved level {args.through} material: {len(items)} transported qualified pair inputs. "
         'Manual pairs and their outcomes are documented separately in the study index.', '',
         '| Classified pair | Transported inputs |', '| --- | --- |']
lines.extend(f'| {pair} | {count} |' for pair, count in sorted(counts.items()))
lines.extend(['', value['qualification'], '',
              '[Every input and source hash](TransportedPairs.csv) | [Machine-readable counts](Summary.json) | '
              '[Per-level and manual reviews](../StudyIndex.html)', ''])
(dest / 'README.md').write_text('\n'.join(lines), encoding='utf-8')
footage = json.loads((OUT / 'StudyIndex.json').read_bytes())['finalized_video_gesture_links']
gallery = ['<!doctype html><meta charset="utf-8"><title>Recorded power-pair examples</title>',
           '<style>body{font:16px system-ui;margin:25px}article{display:inline-block;vertical-align:top;'
           'width:560px;margin:12px}img{width:265px}small{overflow-wrap:anywhere}</style>',
           '<h1>Recorded power-pair examples</h1><p>One transported example for each classified pair. '
           'Before/after frames are original captures; an after-frame may still contain animation. '
           'These examples do not assert isolated damage or completion.</p>']
for pair in sorted(counts):
    pair_inputs = [row for row in items if row['pair'] == pair]
    sample = next((row for row in pair_inputs if row['exact_debit_in_this_batch']), pair_inputs[0])
    debit_note = '' if sample['exact_debit_in_this_batch'] else '<p>Debit was unresolved in the original batch.</p>'
    images = []
    for key in ('source', 'after_source'):
        href = os.path.relpath(ROOT / sample[key], dest).replace('\\', '/')
        images.append(f'<a href="{html.escape(href)}"><img src="{html.escape(href)}" loading="lazy"></a>')
    clip = footage.get(Path(sample['after_source']).name)
    link = ''
    if clip:
        href = os.path.relpath(ROOT / clip['file'], dest).replace('\\', '/')
        link = f'<p><a href="{html.escape(href)}#t={max(0, round(clip["seconds"]-2, 2))}">Play original segment</a></p>'
    gallery.append(f'<article><h2>{html.escape(pair)}</h2><p>Level {sample["level"]}; '
                   f'{html.escape(sample["label"])}; {sample["moves_before"]} moves before input.</p>'
                   + debit_note + ''.join(images) + link + f'<small>Native action ID: {sample["action_id"]}</small></article>')
(dest / 'Gallery.html').write_text('\n'.join(gallery), encoding='utf-8')
print(json.dumps(dict(transported_pairs=len(items), pair_types=len(counts),
                      exact_debits_in_original_batch=value['exact_debits_in_original_batch'])))
