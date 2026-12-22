"""Compare ordered, unchanged command sequences across the two managed builds."""
import csv
import json
from pathlib import Path

here = Path(__file__).resolve().parent
cache = here.parents[3] / ".verification-cache/SeekerReview/Routes"

def load(path):
    return json.loads(path.read_bytes())

def require(condition, detail):
    if not condition:
        raise RuntimeError(detail)

def indexed(data):
    rows = {(item['level'], item['source'], item['seed']): item for item in data['rows']}
    require(len(rows) == len(data['rows']), 'Duplicate replay identities')
    return rows

old = load(cache / "Baseline/Routes.json")
new = load(cache / "Current/Routes.json")
require(old["runtime"] != new["runtime"], 'Comparison requires different builds')
require(old["probe"] == new["probe"], 'Probe changed across runs')
require(old["normalized"] == new["normalized"], "Replay inputs changed")
def definitions(data):
    return {k:v for k,v in data['inputHashes'].items() if '/M47/Data/Levels/' in k}
require(definitions(old) == definitions(new), 'Level inputs changed')
before, after = indexed(old), indexed(new)
require(before.keys() == after.keys(), "Route list differs")
rows = []
for key, first in before.items():
    now = after[key]
    require(first['opening'] == now['opening'], f'Changed opening {key}')
    require(not first['error'] and not now['error'], f'Exception on {key}')
    i = next((idx for idx, (a, b) in enumerate(zip(first["observed"], now["observed"]), 1) if a != b), None)
    if i is None:
        require({**first, 'plans':now['plans']} == now, f'Results changed without a fingerprint mismatch {key}')
    rows.append(dict(level=key[0], source=key[1], seed=key[2],
        firstChangedAction=i, seekerAtChange=(i in first["seekerTurns"] or i in now["seekerTurns"]) if i else None,
        planChangeOnly=(i is None and first["plans"] != now["plans"]),
        firstStaleActionBefore=first["firstDrift"], firstStaleActionAfter=now["firstDrift"],
        beforeWon=first["won"], afterWon=now["won"], beforePlayed=first["played"], afterPlayed=now["played"],
        beforeLeft=first["remaining"], afterLeft=now["remaining"], afterStop=now["stop"] or now["status"]))

def stats(group):
    return dict(runs=len(group), levels=len({x['level'] for x in group}),
        beforeWon=sum(x['beforeWon'] for x in group), afterWon=sum(x['afterWon'] for x in group),
        beforeLevelsWon=len({x['level'] for x in group if x['beforeWon']}),
        afterLevelsWon=len({x['level'] for x in group if x['afterWon']}),
        changes=sum(x['firstChangedAction'] is not None for x in group),
        planChangesOnly=sum(x["planChangeOnly"] for x in group),
        changesOutsideSeekerTurns=sum(x["seekerAtChange"] is False for x in group),
        changedWins=sum(x["beforeWon"] and not x["afterWon"] for x in group),
        staleBefore=sum(x['firstStaleActionBefore'] is not None for x in group),
        staleAfter=sum(x['firstStaleActionAfter'] is not None for x in group),
        checkedActions=sum(x["afterPlayed"] for x in group))

summary = dict(before=old['runtime'], after=new['runtime'], qaError=new['activeError'], commands=new['normalized'], total=stats(rows),
    bySource={s: stats([x for x in rows if x['source'] == s]) for s in dict.fromkeys(x['source'] for x in rows)})
with (here / 'Comparisons.csv').open('w', newline='', encoding='utf-8') as stream:
    writer = csv.DictWriter(stream, fieldnames=rows[0].keys())
    writer.writeheader()
    writer.writerows(rows)
(here / 'Summary.json').write_text(json.dumps(summary, indent=2) + '\n', encoding='utf-8')
print(summary['total'])
for row in rows:
    if row["source"] in ("connected-50", "playtest-resource") or row["level"] == 455:
        print(row["source"], row["level"], row["seed"], row["firstChangedAction"], row["afterStop"], row["afterLeft"])
require(summary['total']['changesOutsideSeekerTurns'] == 0, 'Inspect unexpected first divergence')
