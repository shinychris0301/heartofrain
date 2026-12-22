"""Find conservative visible refill examples in retained native decision journals.

Read-only: no emulator, input or private game-state access. This describes a
selected screenshot cohort, not the game's random generator or spawn weights.
"""
from collections import Counter
import argparse
import datetime as dt
import hashlib
import html
import json
import os
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / '.verification-cache/MatchVillains237/Proposals'))
from rank_next_power_pair400 import after_swap
from campaign_range import span_for_target

BASE = ROOT / 'Verification/Evidence/MatchVillains237'
COLORS = {'R', 'G', 'B', 'Y', 'V'}


def records(path):
    return [json.loads(line) for line in path.read_text(encoding='utf-8').splitlines()]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--through', type=int, required=True)
    args = parser.parse_args()
    span = span_for_target(args.through)
    first = int(span.split('_')[0])
    assert first >= 601
    campaign = BASE / f'Derived/Campaign{span}'
    layouts = {v['level']: v for p in (campaign / 'Layouts').glob('Level*.json')
               if first <= (v := json.loads(p.read_bytes()))['level'] <= args.through}
    boots = set()
    for path in (BASE / f'Derived/ContinuousCampaign{span}').glob('*/Level*_ProvisionalLayout.json'):
        value = json.loads(path.read_bytes())
        if value['level'] in layouts:
            boots.add((ROOT / value['reviewed_source']['file']).parents[1])
    accepted, reasons = [], Counter()
    for boot in sorted(boots):
        actions = records(boot / 'Actions.jsonl')
        completed = {r['action_id'] for r in actions
                     if r.get('phase') == 'dispatch_result' and r.get('dispatch_status') == 'adb_completed'}
        captures = {Path(r['file']).name: r['sha256'] for r in actions
                    if r.get('phase') == 'capture' and r.get('file') and r.get('sha256')}
        for journal in boot.glob('Fullscreen*Decisions.jsonl'):
            match = re.fullmatch(r'Fullscreen(\d+)Decisions.jsonl', journal.name)
            if not match or int(match[1]) not in layouts:
                continue
            level = int(match[1])
            playable = {(r, c) for r, row in enumerate(layouts[level]['playable_rows']) for c in row}
            previous, transports, debit = None, [], False
            for row in records(journal):
                phase = row.get('phase')
                if phase == 'decision':
                    if previous is not None:
                        move = previous['move']
                        simple = (move['action'] == 'ordinary_swap'
                                  and move.get('shapes') in (['H3'], ['V3'])
                                  and len(move.get('matched_cells', [])) == 3)
                        if simple:
                            reason = None
                            if row['label'] != previous['label'] or row['expected'] != previous['expected'] - 1:
                                reason = 'not_same_batch_single_counter_step'
                            elif len(transports) != 1 or transports[0]['action_id'] not in completed or not debit:
                                reason = 'missing_unique_completed_transport_or_exact_debit'
                            else:
                                projected = after_swap(previous['matrix'], move, playable)
                                entries = sorted((r, c) for r, c in playable if projected[r][c] is None)
                                observed = row['matrix']
                                if len(entries) != 3:
                                    reason = 'not_exactly_three_projected_entry_slots'
                                elif any(projected[r][c] != observed[r][c] for r, c in playable if (r, c) not in entries):
                                    reason = 'other_visible_cells_changed_or_unrecognized'
                                elif any(observed[r][c] not in COLORS for r, c in entries):
                                    reason = 'entry_color_not_confidently_classified'
                                else:
                                    sources = []
                                    for decision in (previous, row):
                                        source = Path(decision['frame'])
                                        assert source.parent == boot / 'Screens'
                                        digest = hashlib.sha256(source.read_bytes()).hexdigest()
                                        assert captures.get(source.name) == digest, 'Native capture missing or changed'
                                        sources.append(dict(file=source.relative_to(ROOT).as_posix(), sha256=digest))
                                    accepted.append(dict(level=level, label=previous['label'], utc=previous['utc'],
                                        moves_before=previous['expected'], action_id=transports[0]['action_id'],
                                        move={k: move[k] for k in ('action', 'from_cell', 'to_cell', 'shapes', 'matched_cells')},
                                        entries=[dict(cell=[r, c], color=observed[r][c]) for r, c in entries],
                                        before=sources[0], after=sources[1],
                                        journal=journal.relative_to(ROOT).as_posix()))
                            if reason:
                                reasons[reason] += 1
                    previous, transports, debit = row, [], False
                elif phase == 'transport_completed' and previous is not None:
                    transports.append(row['receipt'])
                elif phase == 'exact_debit_observed' and previous is not None:
                    debit = True
                elif phase == 'batch_end':
                    previous, transports, debit = None, [], False
    accepted.sort(key=lambda r: r['utc'])
    assert len({r['action_id'] for r in accepted}) == len(accepted)
    counts = Counter(e['color'] for r in accepted for e in r['entries'])
    dest = campaign / 'VisibleRefillStudy'
    dest.mkdir(exist_ok=True)
    qualification = ('Selected, correlated screenshot observations after a simple three-tile match. '
        'Each example has one completed native transport, an exact one-move debit, three classified entry cells, '
        'and agreement between the projected and subsequent recognized board at every other physical cell. '
        'Unknown cells can conceal obstacle damage or actor movement. The gravity projection is a research model; visual agreement '
        'does not prove an internal spawning path. Excludes wins without another decision, cascades, powers, '
        'changed or unrecognized cells and manual inputs. Counts are not independent samples, spawn weights, '
        'fairness tests, random seeds or predictions of future tiles.')
    summary = dict(updated_utc=dt.datetime.now(dt.timezone.utc).isoformat(), through=args.through,
        accepted_transitions=len(accepted), observed_entry_tiles=sum(counts.values()), color_counts=dict(counts),
        levels=sorted({r['level'] for r in accepted}), rejected_simple_transition_counts=dict(reasons),
        qualification=qualification)
    (dest / 'Summary.json').write_text(json.dumps(summary, indent=2) + '\n', encoding='utf-8')
    (dest / 'Examples.json').write_text(json.dumps(accepted, indent=2) + '\n', encoding='utf-8')
    text = ['# Visible refill observations', '',
        f"Through level {args.through}: **{len(accepted)} selected transitions, {sum(counts.values())} observed entry tiles**.", '',
        qualification, '', '| Classified color | Observed entry tiles |', '| --- | ---: |']
    text += [f'| {color} | {count} |' for color, count in sorted(counts.items())]
    text += ['', '[All sources and coordinates](Examples.json) | [Selection counts](Summary.json) | [Frame gallery](Gallery.html)', '']
    (dest / 'README.md').write_text('\n'.join(text), encoding='utf-8')
    gallery = ['<!doctype html><meta charset="utf-8"><title>Visible refill examples</title>',
        '<style>body{font:16px system-ui;margin:25px}article{display:inline-block;vertical-align:top;'
        'width:560px;margin:12px}img{width:265px}small{overflow-wrap:anywhere}</style>',
        '<h1>Visible refill examples</h1><p>' + html.escape(qualification) + '</p>']
    for sample in accepted:
        images = []
        for key in ('before', 'after'):
            href = os.path.relpath(ROOT / sample[key]['file'], dest).replace('\\', '/')
            images.append(f'<a href="{html.escape(href)}"><img loading="lazy" src="{html.escape(href)}"></a>')
        gallery.append(f'<article><h2>Level {sample["level"]}, {sample["moves_before"]} moves</h2>'
            f'<p>{html.escape(str(sample["entries"]))}</p>' + ''.join(images)
            + f'<small>Native action: {html.escape(sample["action_id"])}</small></article>')
    (dest / 'Gallery.html').write_text('\n'.join(gallery), encoding='utf-8')
    print(json.dumps(summary))


if __name__ == '__main__':
    main()
