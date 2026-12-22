"""Publish the Chapter 7 touchscreen and fresh-seed attempt evidence."""
import csv
import hashlib
import io
import json
from collections import Counter
from pathlib import Path
from statistics import median
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
WORK = ROOT / '.verification-cache/Chapter7/PlayerPass'
REFERENCE = ROOT / 'Verification/Evidence/MatchVillains237/Derived/Campaign301_400/StudyIndex.csv'
LEVELS = range(301, 351)
GOALS = {
    'crownlion': 'Guardians', 'diamondcase': 'Rose Jewels', 'mummy': 'Linen Sprouts',
    'riverfish': 'River Fish', 'lockergem': 'Locker Jewels', 'rainlight': 'Rainlights', 'ghost': 'Spirits',
    'blossomreel': 'Blossom Reels', 'bloom': 'Snap Blooms', 'volt': 'Volt', 'millcart': 'Carts',
    'frosttrellis': 'Frost Trellis', 'ironseal': 'Iron Seals', 'laser': 'Laser Seals', 'sword': 'Swords',
}


def load(path):
    return json.loads(path.read_bytes())


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def difficulty(wins, attempts):
    if not wins:
        return 'No sampled clear'
    fraction = wins / attempts
    if fraction < .10:
        return 'Very tight'
    if fraction < 1 / 3:
        return 'Tight'
    if fraction < 2 / 3:
        return 'Variable'
    return 'Consistent clear'


def archive(path, files):
    with ZipFile(path, 'w', compression=ZIP_DEFLATED, compresslevel=6) as output:
        for name, file in sorted(files.items()):
            output.writestr(ZipInfo(name), file.read_bytes(), compress_type=ZIP_DEFLATED, compresslevel=6)


def main():
    with REFERENCE.open(encoding='utf-8-sig', newline='') as source:
        reference = {int(row['level']): row for row in csv.DictReader(source)}
    device = WORK / 'Device'
    receipt = load(device / 'Device.json')
    assert receipt['slot'] == 1 and receipt['apkSHA256'] == (WORK/'Android/SHA256.txt').read_text().strip()
    complete = []
    native_attempts = {}
    device_records = {'Device.json': device/'Device.json'}
    for level in LEVELS:
        path = device / f'L{level}.json'
        board = load(path)
        assert board['status'] in {'Won', 'Out of moves'} and board['settlement']['attemptState'] in {'Won', 'Lost'}
        assert board['level'] == level and len(board['inputs']) + board['movesLeft'] == board['moveBudget']
        assert all(not item['guided'] for item in board['inputs']) or level == 305
        assert board['before']['starting'] == board['settlement']['starting'] == [0]*4
        assert board['before']['tools'] == board['settlement']['tools'] == [0]*4
        device_records[path.name] = path
        for key in ('opening', 'terminal', 'introductionScreen'):
            if board.get(key):
                screenshot = device / board[key]
                device_records[screenshot.name] = screenshot
        for step in board.get('lesson', []):
            if step.get('screen'):
                device_records[step['screen']] = device / step['screen']

        file = WORK/'Difficulty'/f'Level{level}.json'
        native_attempts['Initial/' + file.name] = file
        initial = load(file)['attempts']
        assert len(initial) == 30
        follow = WORK/'DifficultyFollowup'/file.name
        extra = load(follow)['attempts'] if follow.exists() else []
        if extra:
            native_attempts['Followup/' + file.name] = follow
            assert len(extra) == 120 and all(a['status'] != 'Won' for a in initial)
        all_trials = initial + extra
        assert all(a['status'] in {'Won', 'Out of moves'} for a in all_trials)
        win_moves = [a['movesLeft'] for a in all_trials if a['status'] == 'Won']
        remaining = Counter(goal['family'] for t in all_trials for goal in t['remaining'] if goal['count'] > 0)
        primary = sum(a['status'] == 'Won' for a in initial)
        leftover = board['remaining'] or []
        original = reference[level]
        surveyed_goals = json.loads(original['goals'])
        goal_names = dict(GOALS, floor='Syrup coverage' if 'Syrup' in surveyed_goals else 'Soil')
        row = dict(level=level, moves=board['moveBudget'], androidResult=board['status'],
                   androidMovesUsed=len(board['inputs']), androidMovesLeft=board['movesLeft'],
                   androidRemaining=', '.join(f"{goal_names.get(g['family'],g['family'])} {g['count']}" for g in leftover if g['count']>0),
                   initialWins=primary, initialAttempts=len(initial), followupWins=len(win_moves)-primary,
                   followupAttempts=len(extra), medianUnusedMoves=median(win_moves) if win_moves else None,
                   difficulty=difficulty(len(win_moves),len(all_trials)),
                   referenceLabel=original['home_difficulty'], referenceAttempt=int(original['winning_attempt_index']),
                   referenceMovesUsed=int(original['used_moves']), referenceExtraMoves=original['extra_moves'],
                   frequentUnfinished=', '.join(f'{goal_names.get(family,family)} ({count})' for family,count in remaining.most_common(3)))
        complete.append(row)

    csv_file = HERE/'Difficulty.csv'
    with csv_file.open('w',encoding='utf-8',newline='') as output:
        writer=csv.DictWriter(output,fieldnames=complete[0]); writer.writeheader(); writer.writerows(complete)
    archive(HERE/'AndroidAttempts.zip',device_records)
    archive(HERE/'FreshSeedAttempts.zip',native_attempts)
    counts = dict(levels=len(complete), androidWins=sum(r['androidResult']=='Won' for r in complete),
                  androidLosses=sum(r['androidResult']=='Out of moves' for r in complete),
                  androidInputs=sum(r['androidMovesUsed'] for r in complete),
                  initialWins=sum(r['initialWins'] for r in complete), initialAttempts=sum(r['initialAttempts'] for r in complete),
                  followupWins=sum(r['followupWins'] for r in complete), followupAttempts=sum(r['followupAttempts'] for r in complete),
                  noSampledClear=[r['level'] for r in complete if r['difficulty']=='No sampled clear'])
    summary = dict(**counts, android=receipt, studyUnity='2022.3.62f3',
                   hashes={file:sha(HERE/file) for file in ('Difficulty.csv','AndroidAttempts.zip','FreshSeedAttempts.zip')})
    (HERE/'Results.json').write_text(json.dumps(summary,indent=2)+'\n',encoding='utf-8')
    table = io.StringIO()
    print('# Difficulty and touchscreen results by level', file=table)
    print('\n| Level | Android result · moves used | Fresh-seed wins | Extra wins | Difficulty signal | Reference clear · attempt and moves used | Goals left most often |', file=table)
    print('| ---: | --- | ---: | ---: | --- | --- | --- |', file=table)
    for r in complete:
        extra = f"{r['followupWins']}/{r['followupAttempts']}" if r['followupAttempts'] else '—'
        n = r['level']
        print(f"| [{n}](../Gallery.html#level{n}) | {r['androidResult']} · {r['androidMovesUsed']}/{r['moves']} | "
              f"{r['initialWins']}/{r['initialAttempts']} | {extra} | {r['difficulty']} | "
              f"{r['referenceLabel']} · {r['referenceAttempt']} · {r['referenceMovesUsed']}/{r['moves']} | {r['frequentUnfinished'] or '—'} |",file=table)
    print('\nThe device runs use one fresh attempt per level. Unity difficulty signals use the initial and follow-up attempts, where available. '
          'They reflect an automated player using visible moves and objectives. '
          'Reference outcomes come from the supplied recordings and may include different starting powers. '
          'See the [review summary](README.md) for the difficulty bands and tutorial checks.',file=table)
    (HERE/'Difficulty.md').write_text(table.getvalue(),encoding='utf-8')
    print(json.dumps(counts))


if __name__ == '__main__':
    main()
