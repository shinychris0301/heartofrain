"""Build the local review from source ledgers and actual Unity capture evidence."""
from __future__ import annotations
import argparse
import hashlib
import html
import json
import os
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
DRAFT = HERE.parent / 'Chapter2Draft'


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def rendering_files():
    base = ROOT / 'Unity/Assets/HeartOfTheRain'
    relative = [
        'M46/Runtime/BoardPresentation.cs', 'M46/Runtime/EmeraldColumns417.cs',
        'M46/Runtime/M46AtlasBank.cs', 'M47/Runtime/GameplayScreen.cs',
        'M47/Runtime/ConnectedGrassBed413.cs', 'M47/Runtime/EmeraldColumnVisual417.cs',
        'M47/Runtime/SafePresentation416.cs', 'M47/Runtime/SafeCounter280.cs',
        'M48/Runtime/AdvancedObstaclePresentationPure.cs',
        'M48/Runtime/ChapterTwoReferencePresentation.cs',
        'M48/M48GameplayUIAssets.asset', 'M48/M48Chapter01Boards.asset',
        'App/PreLevel/Runtime/ObstacleIntroductionRules.cs',
    ]
    paths = {base / name for name in relative}
    for asset in json.loads((HERE / 'CurrentGameplayArtAudit.json').read_text('utf-8'))['assets']:
        paths.add(ROOT / asset['path'])
        paths.add(ROOT / (asset['path'] + '.meta'))
    for asset in json.loads((HERE / 'ArtManifest.json').read_text('utf-8')):
        paths.add(ROOT / asset['file'])
        paths.add(ROOT / (asset['file'] + '.meta'))
    return [{'path': path.relative_to(ROOT).as_posix(), 'sha256': digest(path)} for path in sorted(paths)]


def refresh_late_cards():
    review = DRAFT / 'ReferenceReview073_100'
    progress = json.loads((DRAFT / 'ReviewProgress.json').read_bytes())
    capture = json.loads((review / 'CaptureManifest.json').read_bytes())
    source_audit = json.loads((review / 'SourceAudit.json').read_bytes())
    model = json.loads((HERE / 'LateModelReview/NativeModel.json').read_bytes())
    assert capture['exitCode'] == 0 and model['status'] == 'PASS'
    assert digest(ROOT / capture['report']) == capture['reportSHA256']
    assert all(digest(ROOT / row['path']) == row['sha256'] for row in capture['renderingFiles'])
    pictures = {row['level']: row for row in capture['levels']}
    audited = {row['level']: row for row in source_audit['levels']}
    routes = {(row['level'], row['seed']): row for row in model['routes']}
    asset_review = DRAFT / 'AssetReview074_100'
    visual_file = asset_review / 'VisualAudit.json'
    result_file = asset_review / 'GameplayResults.json'
    reviewed = {}
    retry_routes = {}
    if visual_file.is_file() and result_file.is_file():
        reviewed = {row['level']: row for row in json.loads(visual_file.read_bytes())['levels']}
        latest = json.loads(result_file.read_bytes())
        assert latest['status'] == 'PASS' and sorted(reviewed) == list(range(74, 101))
        retry_routes = {(row['level'], row['seed']): row for row in latest['routes']}
    cards = []
    for number in range(73, 101):
        name = f'C02_L{number:03d}.json'
        definition = json.loads((DRAFT / name).read_bytes())
        ledger_path = HERE / 'Layouts' / f'Level{number:03d}.json'
        source = json.loads(ledger_path.read_bytes())
        image = pictures[number]
        audit = audited[number]
        route = routes[number, definition['tileSeed']]
        assert route['won'] and route['openingPassed'] and route['checkpointsPassed']
        assert digest(DRAFT / name) == route['definitionSHA256'] == image['definitionSHA256'] == audit['definitionSHA256']
        assert digest(ROOT / image['definition']) == image['definitionSHA256']
        assert digest(ROOT / image['image']) == image['imageSHA256'] and digest(ledger_path) == audit['ledgerSHA256']
        photo = next(binding for binding in source['sources'] if binding['path'].endswith('.png'))
        assert digest(ROOT / photo['path']) == photo['sha256']
        src = html.escape('../../../' + photo['path'], quote=True)
        pic = f'Screenshots/Level{number}.png'
        owner_review = ''
        if number <= progress['lastApprovedLevel']:
            owner_review = ' The owner approved this level.'
        elif number == progress['currentReviewLevel']:
            owner_review = ' This level is under owner review.'
        extra = ''
        if number in reviewed:
            ui = reviewed[number]
            assert ui['openingImageSHA256'] == image['imageSHA256'] and ui['openingFingerprint'] == route['openingFingerprint']
            attempts = [retry_routes[number, seed] for seed in [definition['tileSeed'], *definition['retryOpeningSeeds']]]
            assert all(r['won'] and r['definitionSHA256'] == image['definitionSHA256'] for r in attempts)
            evidence = ['<a href="AssetReview074_100/Levels.md">Per-level results</a>']
            for key, title in [('prelevel', 'Prelevel objectives'), ('introduction', 'Obstacle introduction')]:
                if ui.get(key):
                    evidence.append(f'<a href="AssetReview074_100/{html.escape(ui[key], quote=True)}">{title}</a>')
            if number == 91:
                evidence += ['<a href="ReferenceReview073_100/SwordShelf91.png">Open rack</a>',
                             '<a href="ReferenceReview073_100/SwordLaunch91.png">Sword in flight</a>']
            extra = (f'<p>All {len(ui["goals"])} objectives were verified on the HUD and prelevel screen. '
                     f'The two retries cleared in {attempts[1]["moves"]} and {attempts[2]["moves"]} moves. '
                     + ' · '.join(evidence) + '</p>')
        cards.append(f'''<article id="level{number}" data-level="{number}">
<h2>Level {number} · {html.escape(definition['name'])}</h2>
<p>{definition['columns']} × {definition['rows']} · {audit['cells']} playable cells · {audit['moves']} moves</p>
<p>Unity cleared all goals in {route['movesUsed']} moves on the opening seed.{owner_review}</p>
{extra}
<div class="pair"><figure><figcaption>Match Villains opening</figcaption><a href="{src}"><img src="{src}" alt="Recorded Match Villains board for level {number}"></a></figure>
<figure><figcaption>Heart of the Rain · Unity GameplayScreen</figcaption><a href="{pic}"><img src="{pic}" alt="Playable Heart of the Rain opening for level {number}"></a></figure></div>
<p><a href="{name}">Level data and goals</a> · <a href="../Chapter2Reference/Layouts/Level{number:03d}.json">Reference placements and uncertainties</a> · <a href="ReferenceReview073_100/README.md">Verification</a></p>
</article>''')
    page = DRAFT / 'Comparison.html'
    existing = page.read_text('utf8')
    start = existing.index('<article id="level73"')
    end = existing.index('</main>', start)
    review_level = progress['currentReviewLevel'] or progress['lastApprovedLevel']
    footer = re.sub(r"(show\(Number\(location\.hash\.replace\('#level',''\)\)\|\|)\d+(\);)",
                    lambda match: match[1] + str(review_level) + match[2], existing[end:])
    page.write_text(existing[:start] + ''.join(cards) + footer, 'utf8')
    print(f'Updated {len(cards)} levels in {page.name}')


def build_approved_review():
    review = DRAFT / 'Review051_072'
    master = DRAFT / 'Comparison.html'
    master_html = master.read_text('utf8')

    def require(ok, message):
        if not ok:
            raise ValueError(message)

    def read(path):
        return json.loads(path.read_bytes())

    def checked(path, sha):
        path = ROOT / path
        require(digest(path) == sha, f'Unexpected file digest: {path}')
        return path

    def href(path):
        return html.escape(os.path.relpath(path, review).replace(os.sep, '/'), quote=True)

    def records(data):
        rows = data['levels']
        require([row['level'] for row in rows] == list(range(51, 73)), 'Expected one record per level, 51–72.')
        return {row['level']: row for row in rows}

    capture = read(review / 'CaptureManifest.json')
    frames = read(checked(capture['report'], capture['reportSHA256']))
    checked(capture['log'], capture['logSHA256'])
    renderer = read(checked(capture['renderingManifest'], capture['renderingManifestSHA256']))
    for source in renderer['renderingFiles']:
        checked(source['path'], source['sha256'])
    pictures, openings = records(capture), records(frames)
    audited = records(read(review / 'SourceAudit.json'))
    model = read(review / 'ApprovedNativeModel.json')
    approved = records(read(checked(review / 'ApprovedReplayInputs.json', model['approvedInputsSHA256'])))
    require(model['status'] == frames['status'] == capture['status'] == 'PASS' and capture['exitCode'] == 0,
            'Approved replay and graphics runs must pass.')
    routes = {(row['level'], row['seed']): row for row in model['routes']}
    require(len(routes) == len(model['routes']) == 66, 'Expected the approved opening and two retries per board.')

    summaries = {
        57: 'The approved board has 66 playable cells and 23 moves. The reference has 78 cells and 19 moves. '
            'The approved formation groups three cabinets, eight Spirit Boxes and sixteen eggs. '
            'The reference has six cabinets, fourteen Spirit Boxes and twenty eggs.',
        61: 'The Pumpkin banks, playable cells, objectives and move budget match. The ordinary tile colors differ.',
        71: 'The approved layout groups the three bottles and rearranges nearby crates. The mask, goals and obstacle counts match.',
        72: 'The approved layout groups four bottles and moves nearby crates. The mask, goals and obstacle counts match.',
    }
    cards = []
    for number in range(51, 73):
        image, frame = pictures[number], openings[number]
        audit, approval = audited[number], approved[number]
        definition_path = checked(image['definition'], image['definitionSHA256'])
        definition = read(definition_path)
        sha = image['definitionSHA256']
        checked(DRAFT / definition_path.name, sha)
        require(sha == audit['definitionSHA256'] == frame['definitionSHA256'] == approval['definitionSHA256'],
                f'Level {number} source, approval and captured definitions differ.')
        picture = checked(image['image'], image['imageSHA256'])
        require(frame['imageSHA256'] == image['imageSHA256'] and frame['artworkCheck'] == 'PASS',
                f'Level {number} opening evidence differs.')
        ledger = checked(audit['referenceLedger'], audit['ledgerSHA256'])
        refs = audit['referenceSources']
        for source in refs + audit['supplementalEvidence']:
            checked(source['path'], source['sha256'])
        before = [q for q in audit['supplementalEvidence'] if q.get('role') == 'beforeStarterFrame'
                  or q['path'].endswith('ReferenceBeforeStarters.png')]
        require(len(before) <= 1, f'Multiple preferred source openings for level {number}.')
        photo = ROOT / (before or [next(q for q in refs if q['path'].lower().endswith('.png'))])[0]['path']
        owner = checked(approval['approval'], approval['approvalSHA256'])
        for key in ('receipt', 'definitionWitness', 'routeWitness', 'replays'):
            checked(approval[key], approval[key + 'SHA256'])
        archived = read(ROOT / approval['replays'])
        seed = definition['tileSeed']
        moves = []
        for route_seed in [seed, *definition['retryOpeningSeeds']]:
            route = routes[number, route_seed]
            retained = [run for run in archived['runs'] if (run['level'], run['seed']) == (number, route_seed)]
            require(len(retained) == 1, f'Missing or duplicate archived route for level {number}, seed {route_seed}.')
            actions = retained[0]['actions']
            require(route['won'] and not route['error'] and route['definitionSHA256'] == sha and
                    route['approvedBuild'] == approval['build'] and route['budget'] == definition['movesProposal'] and
                    route['moves'] == len(actions) and route['openingFingerprint'] == actions[0]['before'],
                    f'Approved replay mismatch at level {number}, seed {route_seed}.')
            moves.append(route['moves'])
        require(frame['seed'] == seed and frame['openingFingerprint'] == routes[number, seed]['openingFingerprint'],
                f'Unity screenshot and approved replay start from different boards at level {number}.')
        require(audit['structureMatches'] or number in summaries, f'Missing description of the approved changes on level {number}.')
        match = summaries.get(number, 'The playable mask, move budget, obstacle counts and obstacle placements match the recorded reference.')
        measured = audit['sourceColorsMeasured']
        colors = (f"{audit['matchedSourceColors']} of {measured} measured reference positions have the same ordinary tile color at that coordinate."
                  if measured else 'The reference has no measured ordinary colors.')
        if audit['sourceOrdinaryColorsUnverified']:
            count = audit['sourceOrdinaryColorsUnverified']
            colors += f" The recording leaves {count} ordinary tile color{'s' if count != 1 else ''} unresolved."
        caption = 'Match Villains · before starting boosters' if before else 'Match Villains · recorded opening'
        cards.append(f'''<article id="level{number}" data-level="{number}">
<h2>Level {number} · {html.escape(definition['name'])}</h2>
<p>{definition['columns']} × {definition['rows']} · {len(definition['activeCells'])} playable cells · {definition['movesProposal']} moves · {html.escape(approval['build'])}</p>
<p>{match} {colors}</p>
<div class="pair"><figure><figcaption>{caption}</figcaption><a href="{href(photo)}"><img loading="lazy" src="{href(photo)}" alt="Recorded Match Villains level {number}"></a></figure>
<figure><figcaption>Heart of the Rain · approved Unity opening</figcaption><a href="{href(picture)}"><img loading="lazy" src="{href(picture)}" alt="Unity GameplayScreen for approved level {number}"></a></figure></div>
<p>Native Unity cleared the authored opening in {moves[0]} moves and the two retry seeds in {moves[1]} and {moves[2]} moves.</p>
<p><a href="{href(owner)}">Owner approval</a> · <a href="{href(definition_path)}">Playable level</a> · <a href="{href(ledger)}">Reference layout</a></p>
</article>''')

    style = master_html.split('<style>', 1)[1].split('</style>', 1)[0]
    options = ''.join(f'<option value="{n}">{n}</option>' for n in range(51, 73))
    navigation = '''const select = document.querySelector('#level');
function show(value) {
  const level = Math.max(51, Math.min(72, Number.isInteger(value) ? value : 51));
  select.value = String(level);
  for (const card of document.querySelectorAll('article')) card.hidden = Number(card.dataset.level) !== level;
  history.replaceState(null, '', '#level' + level);
  document.querySelector('#previous').disabled = level === 51;
  document.querySelector('#next').disabled = level === 72;
}
select.onchange = () => show(Number(select.value));
document.querySelector('#previous').onclick = () => show(Number(select.value) - 1);
document.querySelector('#next').onclick = () => show(Number(select.value) + 1);
document.addEventListener('keydown', event => {
  if (event.target.tagName === 'SELECT') return;
  if (event.key === 'ArrowLeft') show(Number(select.value) - 1);
  if (event.key === 'ArrowRight') show(Number(select.value) + 1);
});
show(Number(location.hash.slice(6)) || 51);'''
    page = f'''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Approved Chapter 2 levels 51–72</title><style>{style}nav{{flex-wrap:wrap}}</style>
<header><h1>Approved levels 51–72</h1><nav><button id="previous">← Previous</button><label>Level <select id="level">{options}</select></label><button id="next">Next →</button><a href="README.md">Review findings</a><a href="../Comparison.html#level73">Levels 73–100</a></nav></header>
<main>{''.join(cards)}</main><script>{navigation}</script></html>
'''
    (review / 'Comparison.html').write_bytes(page.encode('utf8'))
    link = '<a href="Review051_072/Comparison.html">Approved levels 51–72</a>'
    header, remainder = master.read_bytes().split(b'</header>', 1)
    if link.encode('utf8') not in header:
        require(header.count(b'</nav>') == 1, 'Missing master gallery navigation.')
        header = header.replace(b'</nav>', link.encode('utf8') + b'</nav>')
        master.write_bytes(header + b'</header>' + remainder)
    print(f'Updated {len(cards)} approved levels in {review.name}/Comparison.html')


def main():
    parser = argparse.ArgumentParser()
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument('--capture-log', type=Path)
    mode.add_argument('--late-review', action='store_true', help='Refresh reviewed levels 73–100 in the existing gallery.')
    mode.add_argument('--approved-review', action='store_true', help='Build the current comparison of approved levels 51?72.')
    args = parser.parse_args()
    if args.approved_review:
        build_approved_review()
        return
    if args.late_review:
        refresh_late_cards()
        return
    if args.capture_log:
        log = args.capture_log.read_text(encoding='utf-8-sig', errors='replace')
        captured = sorted(set(map(int, re.findall(r'Captured C02_L(\d{3}) at', log))))
        manifest = {'engine': 'Unity 2022.3.62f3', 'scope': 'Actual GameplayScreen in Unity Play Mode, 720 × 1600. Opening model fingerprints checked by the capture runner.',
                    'log': args.capture_log.resolve().relative_to(ROOT).as_posix(), 'logSHA256': digest(args.capture_log),
                    'renderingFiles': rendering_files(), 'levels': []}
        for number in captured:
            definition = DRAFT / f'C02_L{number:03d}.json'
            picture = DRAFT / 'Screenshots' / f'Level{number}.png'
            assert picture.is_file(), picture
            manifest['levels'].append({'level': number, 'definitionSHA256': digest(definition), 'imageSHA256': digest(picture)})
        manifest['stageCaptures'] = []
        for number, suffixes, marker in (
            (55, ('SafeOpening', 'SafePayload'), 'PASS_LEVEL55_PLAY_MODE_UPDATED_SAFE_OPENING'),
            (62, ('PumpkinFall', 'AfterFirstSwap'), 'PASS_LEVEL62_PLAY_MODE_PUMPKIN_GRAVITY'),
            (95, ('SafeOpening', 'SafePayload'), 'PASS_LEVEL95_PLAY_MODE_UPDATED_SAFE_OPENING'),
        ):
            if marker not in log:
                continue
            for suffix in suffixes:
                picture = DRAFT / 'Screenshots' / f'Level{number}{suffix}.png'
                manifest['stageCaptures'].append({'level': number, 'file': picture.name, 'imageSHA256': digest(picture)})
        finished = 'Captured and checked both retries for C02_L100.' in log and len(manifest['stageCaptures']) == 6
        manifest['status'] = 'PASS_50_NATIVE_OPENINGS' if captured == list(range(51, 101)) and finished else 'PARTIAL_NATIVE_OPENINGS'
        (HERE / 'CaptureManifest.json').write_text(json.dumps(manifest, indent=2, ensure_ascii=False)+'\n', encoding='utf-8')
    manifest_path = HERE / 'CaptureManifest.json'
    manifest = json.loads(manifest_path.read_text('utf-8')) if manifest_path.exists() else {'levels': []}
    captures = {entry['level']: entry for entry in manifest['levels']}
    rendering_current = bool(manifest.get('renderingFiles')) and all(
        (ROOT / entry['path']).is_file() and digest(ROOT / entry['path']) == entry['sha256']
        for entry in manifest.get('renderingFiles', []))
    results_path = DRAFT / 'ReferenceParity/ArchiveFinal.json'
    if not results_path.exists():
        results_path = DRAFT / 'ReferenceParity/ArchiveAfterAxisAndCasings.json'
    results = json.loads(results_path.read_text('utf-8')) if results_path.exists() else {'levels': []}
    models = {entry['level']: entry for entry in results['levels']}
    cards = []
    for number in range(51, 101):
        level_file = DRAFT / f'C02_L{number:03d}.json'
        level = json.loads(level_file.read_text('utf-8'))
        source = json.loads((HERE / 'Layouts' / f'Level{number:03d}.json').read_text('utf-8'))
        reference_image = next(entry['path'] for entry in source['sources'] if entry['path'].endswith('.png'))
        capture = captures.get(number)
        picture = DRAFT / 'Screenshots' / f'Level{number}.png'
        current = rendering_current and capture and capture['definitionSHA256'] == digest(level_file) and capture['imageSHA256'] == digest(picture)
        unity = f'<img src="Screenshots/Level{number}.png" alt="Actual Unity opening for Level {number}">' if current else '<p class="pending">Current Unity capture pending</p>'
        model = models.get(number, {})
        route_current = model.get('verified') and model.get('definitionSha256') == digest(level_file)
        route = f"Unaided model clear: {model['moves']} / {level['movesProposal']} moves" if route_current else 'Unaided route remains to be verified'
        goals = ' · '.join(f"{goal['count']} {goal['family']}" for goal in level['goals'])
        gaps = ''.join('<li>'+html.escape(note)+'</li>' for note in source.get('uncertainties', []))
        if number == 95:
            gaps += '<li>Green 15 is the observed initial lock. Later red 12 and yellow 8 are observed working counters; their full initial phase quotas remain unverified.</li>'
        if any(obstacle['family'] == 'camera' for obstacle in level['obstacles']):
            gaps += '<li>Four-hit Camera clearing is implemented. Native power capture and cage targeting remain unverified.</li>'
        stages = ''
        if current and number in (55, 95):
            stages = f'<p>Updated Safe: <a href="Screenshots/Level{number}SafeOpening.png">folding doors</a> · <a href="Screenshots/Level{number}SafePayload.png">revealed model contents</a></p>'
        if current and number == 62:
            stages = '<p>Pumpkin gravity: <a href="Screenshots/Level62PumpkinFall.png">during the fall</a> · <a href="Screenshots/Level62AfterFirstSwap.png">settled first move</a></p>'
        cards.append(f'''<article id="level{number}" data-level="{number}">
<h2>Level {number} · {html.escape(level['name'])}</h2>
<p>{level['columns']} × {level['rows']} · {len(level['activeCells'])} cells · {html.escape(goals)} · {level['movesProposal']} moves</p>
<p>{html.escape(route)}. Human difficulty and Android verification are separate.</p>
<div class="pair"><figure><figcaption>Match Villains · archived opening</figcaption><a href="../../../{reference_image}"><img src="../../../{reference_image}" alt="Reference opening for Level {number}"></a></figure>
<figure><figcaption>Golden Heart · Unity GameplayScreen</figcaption>{unity}</figure></div>
<p><a href="C02_L{number:03d}.json">Runtime definition</a> · <a href="../Chapter2Reference/Layouts/Level{number:03d}.json">Hashed source ledger</a></p>
{stages}
<details><summary>Evidence and remaining limits</summary><ul>{gaps}</ul></details></article>''')
    page = '''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Chapter 2 reference review · Levels 51–100</title><style>
*{box-sizing:border-box}body{margin:0;background:#f5f1e7;color:#203044;font:16px/1.5 system-ui}header,main{max-width:1180px;margin:auto;padding:22px}header{position:sticky;top:0;background:#f5f1efed;border-bottom:1px solid #c7cece;z-index:2}h1{font-size:24px;margin:0 0 10px}h2{font-size:22px}button,select{font:inherit;padding:7px 14px;border:1px solid #5c7480;border-radius:6px;background:white;color:#203044}nav{display:flex;gap:12px;align-items:center}article{padding:8px 0 28px}.pair{display:grid;grid-template-columns:1fr 1fr;gap:20px}figure{margin:0;text-align:center;background:white;border:1px solid #ccd3d2;border-radius:10px;padding:12px}figcaption{margin-bottom:10px;font-weight:600}img{max-width:100%;height:700px;object-fit:contain}.pending{min-height:700px;display:grid;place-items:center}a{color:#126085}details{margin-top:16px}li{margin:5px 0}article[hidden]{display:none}@media(max-width:700px){.pair{grid-template-columns:1fr}img{height:auto;max-height:700px}header{position:static}}
</style><header><h1>Chapter 2 · reference review</h1><p>Levels 51–100 use the recorded masks and obstacle formations. Approved Chapter 1 artwork is retained where applicable. Review the new obstacle art and each board here.</p><nav><button id="previous">← Previous</button><label>Level <select id="level">'''+''.join(f'<option value="{n}">{n}</option>' for n in range(51,101))+'''</select></label><button id="next">Next →</button><a href="README.md">Evidence and test results</a><a href="Review051_072/Comparison.html">Approved levels 51?72</a></nav></header><main>'''+''.join(cards)+'''</main><script>
const select=document.querySelector('#level');function show(value){value=Math.max(51,Math.min(100,+value));select.value=value;document.querySelectorAll('article').forEach(card=>card.hidden=+card.dataset.level!==value);history.replaceState(null,'','#level'+value);document.querySelector('#previous').disabled=value===51;document.querySelector('#next').disabled=value===100;}select.onchange=()=>show(select.value);document.querySelector('#previous').onclick=()=>show(+select.value-1);document.querySelector('#next').onclick=()=>show(+select.value+1);document.addEventListener('keydown',event=>{if(event.key==='ArrowLeft')show(+select.value-1);if(event.key==='ArrowRight')show(+select.value+1)});show(Number(location.hash.replace('#level',''))||51);
</script></html>'''
    destination = DRAFT / 'Comparison.html'
    backup = ROOT / '.runtime/Chapter2Reference/PreviousDrafts/Comparison.html'
    if destination.exists() and not backup.exists():
        backup.write_bytes(destination.read_bytes())
    destination.write_text(page, encoding='utf-8')
    print(json.dumps({'review': str(destination), 'renderingCurrent': rendering_current,
                     'capturedCurrentDefinitions': sum(rendering_current and captures[entry['level']]['definitionSHA256'] == digest(DRAFT / f"C02_L{entry['level']:03d}.json") and captures[entry['level']]['imageSHA256'] == digest(DRAFT / 'Screenshots' / f"Level{entry['level']}.png") for entry in manifest['levels'])}))


if __name__ == '__main__':
    main()
