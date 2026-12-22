"""Export recorded command pacing from completed automatic research batches.

No emulator input. These intervals include capture, validation and animation;
they do not measure display FPS or minimum possible clear time.
"""
from collections import Counter
from datetime import datetime, timezone
from pathlib import Path
import argparse
import csv
import hashlib
import json
import re
import statistics

ROOT = Path(__file__).resolve().parents[3]
BASE = ROOT / 'Verification/Evidence/MatchVillains237'
from campaign_range import span_for_target
LABEL = re.compile(r'Continuous_L(\d+)_A(\d+)_G(\d+)')


def read(path):
    raw = path.read_bytes()
    raw = raw[:raw.rfind(b"\n") + 1]
    return [json.loads(line) for line in raw.decode('utf-8').splitlines()], {
        'file': path.relative_to(ROOT).as_posix(),
        'bytes': len(raw),
        'sha256': hashlib.sha256(raw).hexdigest(),
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--from-level', type=int)
    parser.add_argument('--through', type=int, required=True)
    args = parser.parse_args()
    span = span_for_target(args.through)
    first, last = map(int, span.split('_'))
    args.from_level = args.from_level if args.from_level is not None else first
    assert 601 <= first <= args.from_level <= args.through <= last
    campaign = BASE / f'Derived/Campaign{span}'
    continuation = ROOT / '.verification-cache/MatchVillains237/Proposals/CurrentContinuation.json'
    current_boot = json.loads(continuation.read_bytes())['emulator']['boot'] if continuation.is_file() else None
    sources, sequences = {}, []
    for level in range(args.from_level, args.through + 1):
        for path in sorted((BASE / 'ADBBlueStacks').glob(f'Boot_*/Fullscreen{level}Decisions.jsonl')):
            states = list(path.parent.glob('VideoState_bluestacks_*_adb5047.json'))
            if len(states) != 1:
                continue
            state = json.loads(states[0].read_bytes())
            historical_error = (current_boot and state.get('status') == 'error' and state.get('ended_utc')
                                and not state.get('native_ready') and path.parent.name != f'Boot_{current_boot}')
            healthy_or_stopped = state.get('status') == 'stopped' or (
                state.get('status') == 'recording' and state.get('native_ready'))
            if not healthy_or_stopped and not historical_error:
                continue
            events, source = read(path)
            actions, action_source = read(path.parent / 'Actions.jsonl')
            dispatches = {r['action_id']: r['utc'] for r in actions
                          if r.get('phase') == 'dispatch_result' and r.get('dispatch_status') == 'adb_completed'}
            active = None
            for line, event in enumerate(events, 1):
                if event.get('phase') == 'batch_start':
                    match = LABEL.fullmatch(event.get('label', ''))
                    active = None if not match else dict(
                        level=int(match[1]), attempt=int(match[2]), group=int(match[3]),
                        batch_line=line, journal=source['file'], expected_start=event['expected'],
                        completed_inputs=[])
                if active is None:
                    continue
                if event.get('phase') == 'transport_completed':
                    receipt = event['receipt']
                    action_id = receipt['action_id']
                    assert action_id in dispatches, 'Transport lacks an original completed ADB dispatch'
                    active['completed_inputs'].append(dict(
                        action_id=action_id, utc=dispatches[action_id], after=receipt['file']))
                if event.get('phase') != 'batch_end':
                    continue
                items = active['completed_inputs']
                if items:
                    assert len({r['action_id'] for r in items}) == len(items)
                    times = [datetime.fromisoformat(r['utc']) for r in items]
                    gaps = [(right-left).total_seconds() for left, right in zip(times, times[1:])]
                    assert all(gap >= 0 for gap in gaps)
                    active.update(transports=len(items), exact_debits_in_original_batch=event['accepted'],
                                  batch_status=event['status'], original_unresolved=event['acceptance_unresolved'],
                                  first_utc=items[0]['utc'], last_utc=items[-1]['utc'],
                                  first_to_last_seconds=round((times[-1]-times[0]).total_seconds(), 3),
                                  median_interval_seconds=round(statistics.median(gaps), 3) if gaps else None)
                    assert active['exact_debits_in_original_batch'] <= len(items)
                    sequences.append(active)
                    for row in (source, action_source):
                        sources[row['file']] = row
                active = None
    sequences.sort(key=lambda r: (r['level'], r['attempt'], r['first_utc']))
    totals = Counter()
    for row in sequences:
        totals.update(batches=1, transports=row['transports'],
                      original_exact_debits=row['exact_debits_in_original_batch'])
    qualification = ('Each row describes a closed automatic batch. An active guest contributes only completed batches from its journal snapshot. '
                     'The transport counts, exact debit counts and unresolved flags come from the '
                     'original journals. Resumed batches retain their original boundaries. The byte '
                     'count identifies the journal prefix used for each source hash. The measured '
                     'interval starts at the first dispatch and ends at the last. It includes the '
                     'capture, validation and native animation between those dispatches.')
    out = campaign / f'InputTiming{args.from_level}_{args.through}'
    out.mkdir(exist_ok=True)
    value = dict(updated_utc=datetime.now(timezone.utc).isoformat(), totals=dict(totals),
                 sources=list(sources.values()), sequences=sequences, qualification=qualification)
    (out / 'Timing.json').write_text(json.dumps(value, indent=2)+'\n', encoding='utf-8')
    fields = ['level', 'attempt', 'group', 'batch_line', 'journal', 'expected_start', 'transports',
              'exact_debits_in_original_batch', 'batch_status', 'original_unresolved',
              'first_utc', 'last_utc', 'first_to_last_seconds', 'median_interval_seconds']
    with (out / 'Timing.csv').open('w', encoding='utf-8', newline='') as stream:
        writer = csv.DictWriter(stream, fieldnames=fields, extrasaction='ignore')
        writer.writeheader()
        writer.writerows(sequences)
    text = [f'# Recorded automatic input pacing, levels {args.from_level}–{args.through}', '',
            '[Measurements and source hashes](Timing.json) | [CSV](Timing.csv)', '', qualification, '',
            '| Level | Attempt | Group | Transports | Original exact debits | Span seconds | Median interval seconds |',
            '|---:|---:|---:|---:|---:|---:|---:|']
    text += [f"| {r['level']} | {r['attempt']} | {r['group']} | {r['transports']} | "
             f"{r['exact_debits_in_original_batch']} | {r['first_to_last_seconds']} | "
             f"{r['median_interval_seconds']} |" for r in sequences]
    (out / 'README.md').write_text('\n'.join(text)+'\n', encoding='utf-8')
    print(json.dumps(dict(output=out.relative_to(ROOT).as_posix(), **totals)))


if __name__ == '__main__':
    main()
