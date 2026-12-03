"""Publish compact gameplay screenshots and link their source-bound reference frames."""
import hashlib
import html
import json
import os
from pathlib import Path
import sys
from PIL import Image

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
raw=Path(sys.argv[1])
dest=HERE/'Openings'
dest.mkdir(exist_ok=True)
sources=json.loads((HERE/'Sources.json').read_text())
manifest=[]
cards=[]
goals=dict(volt='Volts',launcher='Seed Launchers',sculpture='kingfishers',lockergem='locker jewels',crate='crates',
    ghost='spirits',rainlight='lamps',emerald='Emeralds',ironseal='Knights',egg='eggs',sword='swords',floor='floor tiles',
    pumpkin='pumpkins',syrupbottle='bottles',millcart='Armadillos',violet='flowers',camera='vacuums',laser='magnets',coin='coins')
for source in sources:
    n=source['level']
    original=raw/f'Level{n}.png'
    encoded=dest/f'Level{n}.webp'
    definition=ROOT/f'Unity/Assets/HeartOfTheRain/M47/Data/Levels/C03_L{n}.json'
    data=json.loads(definition.read_bytes())
    with Image.open(original) as im:
        assert im.size==(720,1600)
        if not encoded.exists() or encoded.stat().st_mtime<original.stat().st_mtime:
            im.convert('RGB').save(encoded,quality=90,method=5)
    route=HERE/'Replays'/f'Level{n}.json'
    replay=json.loads(route.read_bytes()) if route.is_file() else None
    moves=len(replay['actions']) if replay else None
    goal_text=', '.join(f"{g['count']} {goals[g['family']]}" for g in data['goals'])
    proof=f'<p><a href="Replays/{route.name}">Verified clear in {moves} moves</a></p>' if replay else ''
    manifest.append(dict(level=n,seed=data['tileSeed'],moves=data['movesProposal'],cells=len(data['activeCells']),
        verifiedClearMoves=moves,verifiedClearSeed=replay['seed'] if replay else None,definitionSHA256=hashlib.sha256(definition.read_bytes()).hexdigest(),
        captureSHA256=hashlib.sha256(original.read_bytes()).hexdigest(),webpSHA256=hashlib.sha256(encoded.read_bytes()).hexdigest()))
    ref=html.escape(os.path.relpath(ROOT/source['reference'],HERE).replace(os.sep,'/'),quote=True)
    src='Openings/'+encoded.name
    cards.append(f'''<article id="level{n}"><h2>Level {n}</h2><p>{len(data["activeCells"])} playable cells · {data["movesProposal"]} moves</p>
<p>{goal_text}</p><div><figure><a href="{src}"><img loading="lazy" src="{src}" alt="Level {n} in Heart of the Rain"></a><figcaption>Heart of the Rain</figcaption></figure>
<figure><a href="{ref}"><img loading="lazy" src="{ref}" alt="Recorded reference for level {n}"></a><figcaption>Match Villains reference</figcaption></figure></div>{proof}</article>''')
nav=' '.join(f'<a href="#level{n}">{n}</a>' for n in range(101,151))
(HERE/'Gallery.html').write_text('''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Heart of the Rain · Chapter 3 board review</title><style>
:root{color-scheme:dark}body{margin:2rem auto;padding:0 1rem;max-width:84rem;background:#142522;color:#f4eee2;font:1rem/1.5 system-ui}
h1,h2{font-family:Georgia,serif}a{color:#e8cb92}nav{display:flex;gap:.45rem;flex-wrap:wrap;max-width:52rem;margin-bottom:2rem}
nav a{padding:0 .3rem}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,24rem),1fr));gap:2.5rem 1.4rem}
article{border-top:1px solid #65736a}h2{margin:.75rem 0 0}article p{margin:0 0 .7rem;color:#d2dad0}
article div{display:grid;grid-template-columns:1fr 1fr;gap:.65rem}figure{margin:0}img{display:block;width:100%;height:clamp(14rem,30vw,26rem);object-fit:contain;background:#101b19}
figcaption{padding-top:.35rem;font-size:.85rem} </style><h1>Chapter 3 board review</h1>
<p>Open a frame to inspect the full image. Each Heart of the Rain opening was captured from the live Unity GameplayScreen.</p><nav>'''
    +nav+'</nav><main>'+''.join(cards)+'</main></html>',encoding='utf8')
(HERE/'CaptureManifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf8')
