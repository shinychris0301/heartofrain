"""Build a source-linked index of actual seventh-hundred reference evidence."""
from pathlib import Path
from datetime import datetime, timezone
import argparse
import hashlib
import html
import json
import os
import re
from urllib.parse import quote

from campaign_range import span_for_target

ROOT = Path(__file__).resolve().parents[3]
BASE = ROOT / 'Verification/Evidence/MatchVillains237'
OUT = BASE / 'Derived/Campaign601_700'
RUNS = BASE / 'Derived/ContinuousCampaign601_700'
TITLE_RANGE = '601–700'


def rows(path):
    if path.exists():
        for line in path.read_text(encoding='utf-8').splitlines():
            try:
                yield json.loads(line)
            except json.JSONDecodeError:
                continue


def relative(path):
    return Path(path).resolve().relative_to(ROOT).as_posix()


def link(path, label):
    url = quote(os.path.relpath(path, OUT).replace(os.sep, '/'), safe='/')
    return '<a href="'+url+'">'+html.escape(str(label))+'</a>'


def build():
    state = json.loads((OUT/'Progress.json').read_bytes())
    records, errors, boots = [], [], set()
    for path in sorted((OUT/'Layouts').glob('Level*.json')):
        ledger = json.loads(path.read_bytes())
        source = ROOT/ledger['reviewed_source']['file']
        expected = ledger['reviewed_source']['sha256']
        if not source.exists() or hashlib.sha256(source.read_bytes()).hexdigest() != expected:
            errors.append('Opening missing or changed: '+str(path))
        boots.add(source.parents[1])
        records.append(dict(level=ledger['level'], opening_moves=ledger['opening_moves'],
            goals=ledger['goals'], physical_cells=sum(map(len,ledger['playable_rows'])),
            opening=ledger['reviewed_source'], ledger=relative(path), attempts=[]))
    by_level = {r['level']:r for r in records}
    for path in sorted(RUNS.glob('*/*_Native*.json')):
        outcome = json.loads(path.read_bytes())
        if outcome.get('level') not in by_level:
            continue
        record = dict(outcome, receipt=relative(path))
        source = outcome.get('home',outcome.get('terminal',{}))
        if source.get('file'):
            image = ROOT/source['file']
            if not image.exists() or hashlib.sha256(image.read_bytes()).hexdigest() != source['sha256']:
                errors.append('Outcome missing or changed: '+str(path))
            boots.add(image.parents[1])
        by_level[outcome['level']]['attempts'].append(record)
    for path in sorted(OUT.glob('AttemptBudget*_A*.json')):
        budget=json.loads(path.read_bytes())
        item=by_level.get(budget['level'])
        if item is None:
            continue
        budget_sources=budget.get('sources',{})
        for source in (budget_sources.values() if isinstance(budget_sources,dict) else budget_sources):
            image=ROOT/source['file']
            if not image.exists() or hashlib.sha256(image.read_bytes()).hexdigest()!=source['sha256']:
                errors.append('Budget witness missing or changed: '+str(path))
        budget['receipt']=relative(path)
        item.setdefault('budget_reviews',[]).append(budget)
        for attempt in item['attempts']:
            if attempt['attempt']==budget['attempt']:
                attempt['budget_review']=relative(path)
                if attempt.get('result')!='win' and attempt['receipt']==budget.get('base_exhaustion_receipt'):
                    attempt['presentation']='Base budget exhausted; same attempt continued'
    for path in sorted(OUT.glob('Manual*_Review.json')):
        review=json.loads(path.read_bytes())
        item=by_level.get(review['level'])
        if item is None:
            continue
        for step in review.get('steps',[]):
            source=step['source']
            image=ROOT/source['file']
            if not image.exists() or hashlib.sha256(image.read_bytes()).hexdigest()!=source['sha256']:
                errors.append('Manual review witness missing or changed: '+str(path))
            boots.add(image.parents[1])
        item.setdefault('manual_reviews',[]).append(dict(receipt=relative(path),attempt=review['attempt']))
        for attempt in item['attempts']:
            if attempt['attempt']==review['attempt']:
                attempt['original_receipt_transport_commands']=attempt.get('transport_commands')
                attempt['transport_commands']=review['total_transports']
                attempt['confirmed_non_debit_commands']=review['confirmed_non_debit_transports']
                attempt['accounting_review']=relative(path)
    footage = {}
    decisions = {}
    for boot in sorted(boots):
        active, pending, after, saved = None, {}, {}, {}
        for row in rows(boot/'Actions.jsonl'):
            phase = row.get('phase')
            if phase == 'video_segment_begin':
                active = (Path(row['file']).name,datetime.fromisoformat(row['segment_started_utc']))
            elif phase == 'dispatch_result' and row.get('dispatch_status') == 'adb_completed' and active:
                pending[row['action_id']] = (active[0],max(0,(datetime.fromisoformat(row['utc'])-active[1]).total_seconds()))
            elif phase == 'after' and row.get('action_id') in pending:
                after[Path(row['after']).name] = pending.pop(row['action_id'])
            elif phase in ('video_segment_saved', 'video_segment_recovered'):
                clip = boot/row['file']
                if clip.exists() and clip.stat().st_size == row.get('bytes'):
                    saved[clip.name] = clip
                active = None
            elif phase in ('video_gap','video_end'):
                active = None
        footage.update({name:dict(file=relative(saved[clip]),seconds=seconds)
                        for name,(clip,seconds) in after.items() if clip in saved})
        for path in boot.glob('Fullscreen*Decisions.jsonl'):
            match = re.fullmatch(r'Fullscreen(\d+)Decisions.jsonl',path.name)
            if not match or int(match[1]) not in by_level:
                continue
            moves, pending_move = [], None
            for entry in rows(path):
                if entry.get('phase') == 'decision':
                    pending_move = entry
                    moves.append(entry)
                elif entry.get('phase') == 'transport_completed' and pending_move is not None:
                    pending_move['after'] = entry['receipt']['file']
                    pending_move = None
            decisions.setdefault(int(match[1]),[]).extend(moves)
    contents = [f'<!doctype html><meta charset="utf-8"><title>Match Villains {TITLE_RANGE} research</title>',
        '<style>body{font:17px system-ui;max-width:1150px;margin:35px auto;padding:15px;background:#faf8f3;color:#20283a}table{border-collapse:collapse;width:100%}td,th{padding:9px;border-bottom:1px solid #ccc;text-align:left}img{max-width:270px;vertical-align:top}a{color:#254bb0}details{margin:18px 0}</style>',
        f'<h1>Match Villains reference: {TITLE_RANGE}</h1>',
        '<p>Last ledger checkpoint: '+str(state['cleared_through'])+' cleared; current level '+str(state['current_level'])+'.</p>',
        ('<p>'+link(OUT/'PowerPairCatalogue/Gallery.html','Power-pair examples with original screenshots and clips')+' · '+link(OUT/'PowerPairCatalogue/README.md','Pair counts and evidence scope')+'</p>' if (OUT/'PowerPairCatalogue/Gallery.html').exists() else ''),
        ('<p>'+link(OUT/'VisibleRefillStudy/Gallery.html','Visible refill examples')+' · '+link(OUT/'VisibleRefillStudy/README.md','Color observations and selection limits')+'</p>' if (OUT/'VisibleRefillStudy/Gallery.html').exists() else ''),
        '<p>'+link(OUT/'README.md','Study notes')+' · '+link(OUT/'Progress.json','Current checkpoint')+' · '+link(ROOT/'Codex_Handoff/Documentation/237_MATCH_VILLAINS_RESEARCH_METHOD_AND_ARCHIVE.md','First500 method and archive map')+'</p>',
        '<table><tr><th>Level</th><th>Moves</th><th>Cells</th><th>Opening goals</th><th>Recorded outcome</th></tr>']
    for item in records:
        wins = [a for a in item['attempts'] if a.get('result') == 'win']
        status = 'Clear witnessed' if wins else 'In progress / review'
        contents.append('<tr><td><a href="#level-'+str(item['level'])+'">'+str(item['level'])+'</a></td><td>'+str(item['opening_moves'])+'</td><td>'+str(item['physical_cells'])+'</td><td>'+html.escape(str(item['goals']))+'</td><td>'+status+'</td></tr>')
    contents.append('</table>')
    for item in records:
        level = item['level']
        contents.append('<h2 id="level-'+str(level)+'">Level '+str(level)+'</h2><p>'+link(ROOT/item['ledger'],'Coordinates and reviewed layout')+'</p>')
        field_notes = OUT/f'Level{level}_FieldNotes.md'
        if field_notes.is_file():
            contents.append('<p>'+link(field_notes,'Opening, attempt comparison and qualified mechanics findings')+'</p>')
        trace=OUT/f'GoalsByMove/Level{level}.csv'
        if trace.is_file():
            contents.append('<p>'+link(trace,'Source-hashed goal readings beside automatic gestures')+' · '+link(OUT/f'GoalsByMove/Level{level}_Pairs.json','Consecutive one-debit observations')+'</p>')
        supplements = sorted(set(OUT.glob(f'Win{level}_*Review.json')) |
                             set(OUT.glob(f'Entry{level}_*Review.json')) |
                             set(OUT.glob(f'Attempt{level}_*Review.json')) |
                             set(OUT.glob(f'Manual{level}_*ToolReview.json')) |
                             set(OUT.glob(f'Tutorial{level}.json')))
        item['supplemental_reviews'] = [relative(path) for path in supplements]
        for path in supplements:
            contents.append('<p>'+link(path,'Supplemental source review: '+path.stem)+'</p>')
        for path in sorted((OUT/'PowerCombinations').glob(f'L{level}_*/Gallery.html')):
            contents.append('<p>'+link(path,'Native frame gallery: '+path.parent.name)+'</p>')
        for path in sorted((OUT/'ResourceReviews').glob(f'Home{level}*/Gallery.html')):
            contents.append('<p>'+link(path,'Native resource review: '+path.parent.name)+'</p>')
        source = ROOT/item['opening']['file']
        contents.append('<a href="'+quote(os.path.relpath(source,OUT).replace(os.sep,'/'),safe='/')+'"><img src="'+quote(os.path.relpath(source,OUT).replace(os.sep,'/'),safe='/')+'" alt="Native opening"></a>')
        for review in item.get('manual_reviews',[]):
            contents.append('<p>'+link(ROOT/review['receipt'],'Attempt '+str(review['attempt'])+' manual combinations, goal changes and corrected command accounting')+'</p>')
        for budget in item.get('budget_reviews',[]):
            if 'native_opening' in budget:
                contents.append('<p>'+link(ROOT/budget['receipt'],'Attempt '+str(budget['attempt'])+' native opening and resumed budget review')+': '+str(budget['native_opening'])+' native entry moves, including a visible '+str(budget['visible_entry_bonus'])+' bonus; '+str(budget['prefix_charged_moves'])+' charged prefix moves before a resumed '+str(budget['remainder_opening'])+'-move remainder. '+str(budget['total_exact_debits'])+' exact debits; final dispatch unresolved: '+str(budget['last_dispatch_unresolved'])+'. No paid Continue.</p>')
                continue
            contents.append('<p>'+link(ROOT/budget['receipt'],'Attempt '+str(budget['attempt'])+' assisted budget review')+': '+str(budget['original_budget'])+' original moves + '+str(budget['added_moves'])+' added for '+str(budget['continue_cost_earned_coins'])+' earned coins; '+str(budget.get('total_transports',next((a['dispatched'] for a in item['attempts'] if a['attempt']==budget['attempt'] and a.get('result')=='win'),'pending')))+' recorded inputs. Owned starters: '+html.escape(', '.join(budget.get('owned_starters',[])))+'.</p>')
        for attempt in item['attempts']:
            contents.append('<p>'+link(ROOT/attempt['receipt'],'Attempt '+str(attempt['attempt'])+': '+attempt.get('presentation',attempt.get('result','loss')))+'</p>')
            for action in attempt.get('manual_gestures',[]):
                action_label = action.get('label', action.get('action_id', 'Reviewed manual input'))
                timeout = attempt.get('final_capture_timeout')
                if timeout and timeout['action_id'] == action.get('action_id'):
                    frame = attempt['final_hud']
                    after = ROOT / frame['file']
                    clip = {**attempt['final_hud_recording'], 'seconds': frame['pts_seconds']}
                else:
                    after = Path(action['after']) if action.get('after') else ROOT/(action.get('file') or action['source']['file'])
                    clip = footage.get(after.name)
                evidence = link(after,action_label)
                if clip:
                    href = quote(os.path.relpath(ROOT/clip['file'],OUT).replace(os.sep,'/'),safe='/')
                    evidence += ' · <a href="'+href+'#t='+str(max(0,round(clip['seconds']-2,2)))+'">Play gesture</a>'
                label = 'Reviewed manual input (no move spent): ' if action.get('charged_move_observed') is False else 'Reviewed manual input: '
                contents.append('<p>'+label+evidence+'</p>')
        moves = decisions.get(level,[])
        item['recorded_decisions'] = len(moves)
        item['recorded_manual_gestures'] = sum(len(a.get('manual_gestures',[])) for a in item['attempts'])
        item['power_combinations'] = [dict(utc=r['utc'],expected_moves=r.get('expected'),label=r['label'],move=r['move']) for r in moves if r['move'].get('action')=='known_power_combo']
        contents.append('<details><summary>Recorded decisions and combinations ('+str(len(moves))+')</summary><table><tr><th>Moves before</th><th>Action</th><th>Cells</th><th>Power types / match</th><th>Evidence</th></tr>')
        for row in moves:
            move = row['move']
            evidence = ''
            if row.get('after'):
                after = Path(row['after'])
                evidence = link(after,'After frame')
                clip = footage.get(after.name)
                if clip:
                    href = quote(os.path.relpath(ROOT/clip['file'],OUT).replace(os.sep,'/'),safe='/')
                    evidence += ' · <a href="'+href+'#t='+str(max(0,round(clip['seconds']-2,2)))+'">Play gesture</a>'
            contents.append('<tr><td>'+str(row.get('expected'))+'</td><td>'+html.escape(move.get('action',''))+'</td><td>'+html.escape(str(move.get('from_cell'))+' → '+str(move.get('to_cell')))+'</td><td>'+html.escape(str(move.get('power_types') or move.get('shapes') or ''))+'</td><td>'+evidence+'</td></tr>')
        contents.append('</table></details>')
    report = dict(updated_utc=datetime.now(timezone.utc).isoformat(),cleared_through=state['cleared_through'],
        external_progress=state.get('external_progress'),levels=records,source_errors=errors,
        finalized_video_gesture_links=footage,
        qualification='Native reference evidence only. Decision counts are not accepted move counts. Pending video segments are omitted until finalized. No unrecorded level details or minimum-time claims.')
    (OUT/'StudyIndex.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf-8')
    (OUT/'StudyIndex.html').write_text('\n'.join(contents),encoding='utf-8')
    print(json.dumps(dict(levels=len(records),cleared_through=state['cleared_through'],source_errors=errors,finalized_video_gesture_links=len(footage))))
    if errors:
        raise SystemExit(1)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--through', type=int, default=700, help='Select the archived hundred')
    arguments = parser.parse_args()
    span = span_for_target(arguments.through)
    assert int(span.split('_')[0]) >= 601
    OUT = BASE / f'Derived/Campaign{span}'
    RUNS = BASE / f'Derived/ContinuousCampaign{span}'
    TITLE_RANGE = span.replace('_', '–')
    build()
