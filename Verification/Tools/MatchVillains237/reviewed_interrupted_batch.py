"""Verify the charged move between an interrupted controller and its guarded resume."""
from pathlib import Path
import hashlib
import json

from PIL import Image


def verify(review_path, root, campaign, epoch, actions, decisions, reader, level, attempt, opening):
    assert review_path.is_relative_to(campaign)
    review = json.loads(review_path.read_bytes())
    assert (review['level'], review['attempt'], review['opening_moves']) == (level, attempt, opening)
    move = review['interrupted_action']
    action_id = move['action_id']
    (dispatch,) = [row for row in actions if row.get('action_id') == action_id
                   and row['phase'] == 'dispatch_result']
    assert dispatch['dispatch_status'] == 'adb_completed' and dispatch['utc'] == move['dispatch_utc']
    (before,) = [row for row in actions if row.get('action_id') == action_id and row['phase'] == 'before']
    (transport,) = [row for row in decisions if row['phase'] == 'transport_completed'
                    and row['receipt']['action_id'] == action_id]
    label = transport['label']
    assert label.startswith(f'Continuous_L{level}_A{attempt}_G')
    choice = max((row for row in decisions if row['label'] == label and row['phase'] == 'decision'
                  and row['utc'] < dispatch['utc']), key=lambda row: row['utc'])
    remaining = review['fresh_exact_moves']
    assert choice['expected'] == remaining + 1
    driver_pin = review['interrupted_driver']
    driver = (root / driver_pin['file']).resolve()
    assert driver.is_relative_to(campaign.parent) and driver.name == 'Decisions.jsonl'
    driver_bytes = driver.read_bytes()
    assert hashlib.sha256(driver_bytes).hexdigest() == driver_pin['sha256']
    events = [json.loads(line) for line in driver_bytes.splitlines()]
    (batch,) = [row for row in events if row['phase'] == 'batch_finished' and row['level'] == level
                and label == f'Continuous_L{level}_A{attempt}_G{row["group"]}']
    outcome = batch['outcome']
    assert outcome['acceptance_unresolved'] and outcome['dispatched'] == outcome['accepted'] + 1
    assert outcome['unresolved_gameplay_gesture'] == [choice['move']['from_cell'], choice['move']['to_cell']]
    assert events[-1]['phase'] == 'driver_stopped_for_review'

    captures = {}
    for name, pin, expected in (
        ('before', move['before'], remaining + 1),
        ('original_after', move['original_after'], remaining),
        ('second_original_after', move['second_original_after'], remaining),
        ('witness', review['witness'], remaining),
        ('second_witness', review['second_witness'], remaining),
        ('resume', review['resume_frame'], remaining),
    ):
        source = (root / pin['file']).resolve()
        assert source.is_relative_to(epoch / 'Screens')
        (capture,) = [row for row in actions if row['phase'] == 'capture'
                      and (epoch / row['file']).resolve() == source]
        assert hashlib.sha256(source.read_bytes()).hexdigest() == capture['sha256'] == pin['sha256']
        with Image.open(source) as picture:
            assert reader.read(picture.convert('RGB'))['moves'] == expected
        captures[name] = capture
    assert (epoch / captures['before']['file']).resolve() == Path(before['before']).resolve()
    assert captures['original_after']['action_id'] == action_id
    assert (captures['before']['utc'] < dispatch['utc'] < captures['original_after']['utc']
            < captures['second_original_after']['utc'] < batch['utc'] < captures['witness']['utc']
            < captures['second_witness']['utc'] < captures['resume']['utc'])
    assert not any(row['phase'] == 'dispatch_result' and row.get('dispatch_status') == 'adb_completed'
                   and dispatch['utc'] < row['utc'] < captures['resume']['utc'] for row in actions)
    next_choice = min((row for row in decisions if row['label'].startswith(f'Continuous_L{level}_A{attempt}_G')
                       and row['phase'] == 'decision' and row['utc'] > captures['resume']['utc']),
                      key=lambda row: row['utc'])
    assert next_choice['expected'] == remaining
    return dict(**review['witness'], remaining_moves=remaining, action_id=action_id,
                interrupted_batch_review=dict(file=review_path.relative_to(root).as_posix(),
                    sha256=hashlib.sha256(review_path.read_bytes()).hexdigest()))
