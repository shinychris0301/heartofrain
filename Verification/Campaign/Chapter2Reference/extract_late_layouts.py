"""Audited, top-down transcriptions of retained Match Villains openings 76–100.

This records visible evidence, rather than claiming hidden rules are established.
Coordinates are zero based, with row zero at the top of the reference board.
"""
import argparse
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
OUT = Path(__file__).resolve().parent
SOURCES = {x['level']: x for x in json.loads((OUT / 'LateOpeningSources.json').read_text('utf8'))}

LEGEND = {
    '#': 'outside playable mask', '.': 'ordinary tile; visible color separately recorded where established',
    '?': 'ordinary position occupied by a power/event body in this entry',
    'C': 'crate; exact visual stage specified by actor metadata when established',
    'P': 'pumpkin (staged obstacle)', 'E': 'egg', 'F': 'purple foliage cover; underlying content concealed',
    'K': 'Knight, requires power contact', 'A': 'Armadillo', 'G': 'Ghost housing; individual reservoir unknown',
    'B': 'colored-light cabinet footprint', 'S': 'Sword Rack footprint',
    'R': 'retracting gem bar footprint', 'L': 'Guardian lock footprint',
    'J': 'Camera2?2 footprint', 'V': 'safe/chamber footprint',
    'D': 'bare soil cell, ordinary content concealed/absent at opening',
    'W': 'initial purple coverage source, no ordinary tile visible',
    'b': 'blue regular tile', 'g': 'green regular tile', 'r': 'red regular tile', 'y': 'yellow regular tile',
}


def actor(kind, col, row, width=1, height=1, **extra):
    return dict(type=kind, anchor=[col, row], footprint=[width, height], **extra)


DATA = {}


def add(level, grid, moves, goals, actors=(), uncertainties=(), floor=None):
    assert len(set(map(len, grid))) == 1, (level, list(map(len, grid)))
    cols = len(grid[0]); rows = len(grid)
    source = dict(SOURCES[level])
    if level == 91:
        source['path'] = source['path'].replace('20261121T031253_609290300_L091_OpeningSettled', '20261121T031324_277309400_L091_DismissSwordRackTutorial_after')
    src = ROOT / source['path']
    source['sha256'] = hashlib.sha256(src.read_bytes()).hexdigest()
    source.pop('level', None)
    DATA[level] = dict(
        level=level, columns=cols, rows=rows, gridTopDown=grid, legend=LEGEND,
        moves=moves, goals=goals, actors=list(actors), sources=[source],
        geometry=dict(firstCellCenter=[214.0 if cols == 9 else 243.7, 480.0 if rows == 11 else 510.0 if rows == 10 else 540.0], pitch=[59.4, 59.4], units='reference screenshot pixels', tolerancePixels=3),
        coordinateSystem='zero-based columns left-to-right, rows top-to-bottom',
        uncertainties=list(uncertainties), floor=floor,
        status='VISIBLE_OPENING_TRANSCRIBED; hidden rules not inferred',
    )


add(76, ['#A#####A#', 'GPPgbgPPG', 'GPPgryPPG', 'GPPybrPPG', 'GPPgbgPPG', 'GPPyggPPG', '###yby###'] + ['GPPPPPPPG'] * 3 + ['GGGGGGGGG'], 23,
    dict(ghosts=60, pumpkins=41, armadillos=2),
    [actor('Armadillo',1,0),actor('Armadillo',7,0)],
    ['Ghost total 60 is distributed over 25 visible housings; individual housing contents are not visible.'])
add(77, ['EEEEEEEE']*4 + ['bgbgbgbg','gbgbgbgb','########','BBBBBBBB','BBBBBBBB','DDDDDDDD','DDDDDDDD'], 24,
    dict(lights=16,eggs=32,soil=32), [actor('LightCabinet',c,7,2,2,lights=4) for c in range(0,8,2)],
    ['Lower soil goal includes 16 concealed cells beneath the four cabinets and 16 exposed lower cells.'],
    dict(type='soil',rows=['00000000']*7+['11111111']*4))
add(78, ['?yFFFA###', 'yyFFFRAGG', 'y?FFFRRAG', '?yFFFRRRG', 'ybFFFRRRG', '??FFFRRRG'] + ['FFFFFRRRG'] * 4 + ['#####GGGG'], 17,
    dict(ghosts=36,gems=3,armadillos=3,foliage=38),
    [actor('GemBar',5,1,1,9),actor('GemBar',6,2,1,8),actor('GemBar',7,3,1,7),actor('Armadillo',5,0),actor('Armadillo',6,1),actor('Armadillo',7,2)],
    ['Per-housing ghost contents and per-bar casing/gem hit sequence remain unknown.','Opening left-lane powers are event-affected; their placement is not an ordinary tile-color observation.'])
add(79, ['####P####','#C#PPP#C#','CCPPPPPCC','CCPggbPCC','CCPybgPCC','CCPybyPCC','CCPbygPCC','CCPggyPCC','C#PPPPP#C','R##PPP##C','R###P###C'], 32,
    dict(bottles=1,pumpkins=28,crates=30,purpleFloor=75), [actor('SyrupBottle',0,9,1,2)],
    ['The lower-left green source has a 1×2 visual footprint; exact durability is not established.','Five event Winged powers occupy positions in the narrow ordinary lane.'])
add(80, ['EE?y??EE', 'EEyrgrEE', 'EE??r?EE'] + ['EEEEEEEE'] * 2 + ['BBEEEEBB'] * 2 + ['BBBBBBBB'] * 2 + ['JJJJJJRR', 'JJJJJJ##'],23,
    dict(cameras=3,bottles=1,lights=24,eggs=36,purpleFloor=86),
    [actor('LightCabinet',0,5,2,2,lights=4),actor('LightCabinet',6,5,2,2,lights=4)] + [actor('LightCabinet',c,7,2,2,lights=4) for c in range(0,8,2)] + [actor('Camera',c,9,2,2) for c in range(0,6,2)] + [actor('SyrupBottle',6,9,2,1)],
    ['Three center openings contain event powers and a selected Orb starter.','Purple device hit thresholds are not established by this opening.'])
add(81, ['KKKKKKy?y', 'KKKKKKbyr', 'KKKKKKbyy', 'g?gKKKgbb', 'gybKKKbyr', 'bybKKK???', 'ygyKKKKKK', 'gybKKKKKK', 'ggbKKKKKK'],20,dict(knights=45),
    uncertainties=['Several Winged bodies are present in the open cells; ordinary under-colors cannot be recovered from the entry.'])
add(82, ['bgrCCKKKK', 'g?rCCKKKK', 'rr?CCKKKK', 'ygrCCKKKK', 'ryyCCKKKK', 'r?yCCKKKK', '?ybCCKKKK', '?ggCCKKKK'] + ['CCCCCKKKK'] * 2,20,dict(crates=26,knights=40),
    uncertainties=['Crate sprites show layered banks; exact HP per visual variation requires later contact evidence.','Five entry Winged powers occupy the left workspace.'])
add(83, ['KK?y?bKK', 'KKr?brKK', 'KK??bgKK', 'KKggyrKK', 'KKrrgrKK'] + ['KKBBBBKK'] * 4 + ['KK####KK'],17,dict(knights=40,lights=16),
    [actor('LightCabinet',c,r,2,2,lights=4) for r in (5,7) for c in (2,4)])
add(84, ['PPPPP#KKK']*4+['yygyrKKKK','yrygyKKKK','bbggrKKKK','ggyrrKKKK','grbbgKKKK','ygyyrKKKK'],18,dict(knights=36,pumpkins=20))
add(85, ['##EEEyr##', '#KEEEryK#', 'KKEEEyrKK', 'KKEEE?yKK', 'KKEEEyrKK', 'KKEEEryKK', 'KKEEEEEKK'] + ['JJEEEEEJJ'] * 2 + ['#KKKKKKK#', 'KKKKKKKKK'],21,
    dict(knights=38,cameras=2,eggs=33,purpleFloor=83), [actor('Camera',0,7,2,2),actor('Camera',7,7,2,2)],
    ['Attempt-one timed starter TNT replaces one regular position. Attempt two provides a clean regular opening.','Two Hammer contacts altered the left outer ring without completing it; exact durability remains unknown.'],
    floor=dict(type='purpleCoverage',initial=['000000000']*7+['110000011']*2+['000000000']*2))
add(86, ['FFFFFFFF'] * 4 + ['rrbrbbrr'] + ['PPBBPPBB'] * 2 + ['BBPPBBPP'] * 2 + ['PPBBPPBB'] * 2,22,
    dict(pumpkins=24,lights=24,foliage=32),
    [actor('LightCabinet',c,r,2,2,lights=4) for r,cs in ((5,(2,6)),(7,(0,4)),(9,(2,6))) for c in cs])
add(87, ['#bgbbEEEG', '#gbbEEEEG', '#bbEEEEEG', '#gEEEEEEG', '#EEEEEEEG', 'GGE###EGG'] + ['GEEEEEEE#'] * 5,25,
    dict(ghosts=40,eggs=62,purpleFloor=82),
    uncertainties=['White non-playable barrier occupies center row columns3–5.','Individual ghost reservoir counts are hidden.'],
    floor=dict(type='purpleCoverage',initial=['000000000']*5+['110000011']+['000000000']*5))
add(88, ['A###R####', 'CCCCR?ryg', 'CCCCRyygy', 'CCCCR??gg', 'CCCCR??yr', 'RRRRRRRRR'] + ['CCCCRCCCC'] * 4 + ['CCCC#CCCC'],17,
    dict(crates=56,gems=3,armadillos=1),
    [actor('Armadillo',0,0),actor('GemBar',4,0,1,10),actor('GemBar',0,5,4,1),actor('GemBar',5,5,4,1)],
    ['Central vertical bar has an apparent ten-cell visual footprint including its terminal housing.'])
add(89, ['##FF#FF##','#FFFFFFF#','FFFFFFFFF','FFFFFFFFF','FFFF?FFFF','KFFFFFFFK','KKFFFFFKK','KKKFFFKKK','KKKKFKKKK','#KKK#KKK#','##KK#KK##'],17,
    dict(knights=30,foliage=53,soil=30),
    uncertainties=['Opening TNT at column4,row4 has unisolated provenance.','Topmost flower positions are partly behind the competition strip; mask edges remain visible.'],
    floor=dict(type='soil',where='every Knight footprint, 30 cells'))
add(90, ['yggyrAKKK', 'bbggbLKKK', 'ggrygLKKK', 'grbyrLKKK', 'ygrggLKKK', 'rrybgLKKK', 'yybybLKKK'] + ['RRRRRRRRR'] * 4,21,
    dict(gems=4,locks=3,knights=21,armadillos=1,soil=36),
    [actor('Armadillo',5,0)]+[actor('GuardianLock',5,r,1,2) for r in (1,3,5)]+[actor('GemBar',0,r,9,1) for r in (7,8,9,10)],
    floor=dict(type='soil',rows=['000000000']*7+['111111111']*4))
add(91, ['gbryybgb', 'rrbbgbbg', 'rSSybSSb', 'ySSgrSSy', 'ryybgrry', 'rSSbgSSg', 'bSSyrSSy', 'rbbgbrrb', 'yyggygrg'],20,
    dict(swords=40), [actor('SwordRack',c,r,2,2,swords=10,stage='closed') for r in (2,5) for c in (1,5)],
    ['Tutorial specifically says adjacent matches break Sword Rack. Per-distinct-contact opening/depletion stages are not isolated by the opening alone.'])
add(92, ['##ryrbg##', 'SSrgybySS', 'SSbryyrSS'] + ['SSEEEEESS'] * 6 + ['##EEEEE##'],23,
    dict(eggs=35,swords=80), [actor('SwordRack',c,r,2,2,swords=10,stage='closed') for r in (1,3,5,7) for c in (0,7)])
add(93, ['b?y?rygb', 'gbygyy?g', 'bgbrr?ry', 'rgrryy?y'] + ['SSSSSSSS'] * 2 + ['DDDDDDDD'] * 2 + ['SSSSSSSS'] * 2,21,
    dict(swords=80,soil=48), [actor('SwordRack',c,r,2,2,swords=10,stage='closed') for r in (4,8) for c in (0,2,4,6)],
    ['32 soil cells are concealed beneath the eight racks; 16 exposed cells occupy rows6–7.','Entry powers from Lucky/active timed effects replace ordinary tiles in top workspace.'],
    floor=dict(type='soil',rows=['00000000']*4+['11111111']*6))
add(94, ['##AAbybgb', 'BBBBryybg', 'BBBBgbyyb', 'BBBBrrbgr', 'BBBBrggrb', '#SSSSbbrb'] + ['#SSSSBBBB'] * 4 + ['#SSSS####'],26,
    dict(swords=60,lights=32,armadillos=2),
    [actor('Armadillo',2,0),actor('Armadillo',3,0)] + [actor('LightCabinet',c,r,2,2,lights=4) for r in (1,3) for c in (0,2)] + [actor('LightCabinet',c,r,2,2,lights=4) for r in (6,8) for c in (5,7)] + [actor('SwordRack',c,r,2,2,swords=10,stage='closed') for r in (5,7,9) for c in (1,3)])
add(95, ['yygyygCSS', 'grrbggCSS', 'rygrgyCSS', 'gyCCCCCSS', 'ybCSSSSSS', 'CCCSSSSSS'] + ['##VVVVV##'] * 5,25,
    dict(coins=25,crates=12,swords=50,purpleFloor=78),
    [actor('SwordRack',7,r,2,2,swords=10,stage='closed') for r in (0,2)]+[actor('SwordRack',c,4,2,2,swords=10,stage='closed') for c in (3,5,7)]+[actor('SafeCoinChamber',2,6,5,5,coins=25,initialDial=15)],
    ['Lower5×5 chamber is initially entirely sealed. Green→red→yellow phases are verified in video; exact later phase quotas remain obscured.','The center coin bank seed atcolumn4,row8 is directly visible in the move11 opened bank.'],
    floor=dict(type='purpleCoverage',initial=['000000000']*8+['000010000']+['000000000']*2))
add(96, ['####g?gbg', 'KPPPPgbgb', 'KKPPPPgbg', 'KKKPPPPgb', 'KKKKPPPPg', 'KKKKK####', 'KKKKPPPPG', 'KKKPPPPGG', 'KKPPPPGGG', 'KPPPPGGGG', '####GGGGG'],29,
    dict(ghosts=50,knights=25,pumpkins=32),
    uncertainties=['Selected Bingo Hack TNT replaces one upper regular tile.','Ghost total50 distributed over15 housings; per-housing reserve is unknown.'])
add(97, ['ggygb####', '?rbrgRRRR', 'bbgyyRRRR'] + ['FFFFFRRRR'] * 3 + ['RRRRRFFFF'] * 5,23,
    dict(gems=9,foliage=35,soil=65), [actor('GemBar',c,1,1,5) for c in range(5,9)]+[actor('GemBar',0,r,5,1) for r in range(6,11)],
    ['65 soil targets include45 cells beneath bars and20 under lower-right foliage.','Selected/free TNT in first opening has no clean under-color.'],
    floor=dict(type='soil',rows=['000000000']+['000001111']*5+['111111111']*5))
add(98, ['AyrEEEEEE','rryEEEEEE','yggEEEEEE','######EEE']+['EEEEEEEEE']*3+['EEE######']+['CKCKCKCKC']*3,23,
    dict(crates=15,knights=12,eggs=101,armadillos=1), [actor('Armadillo',0,0)],
    ['51 opening eggs plus50 additional eggs account for the101 target. Aftermove1,39eggs remain visible andgoal89; aftermove2,40eggs are visible andgoal83. Sevennew eggs entered in that interval. Exact native insertion weights/order remain unknown.','Crate visual6-rivet stage should not be collapsed to a bare one-hit crate without a contact study.'])
DATA[98]['eggSupply'] = dict(initialVisible=51,additionalReserve=50,totalTarget=101,nativeInsertionWeights='unknown')
add(99, ['bgrryybb', 'rbbrrygr', 'ybyyggyr'] + ['#SSgySS#'] * 2 + ['SSSSSSSS'] * 2 + ['#SSWWSS#'] * 2 + ['SSSSSSSS'] * 2,31,
    dict(swords=120,purpleFloor=76),
    [actor('SwordRack',c,r,2,2,swords=10,stage='closed') for r,cs in ((3,(1,5)),(5,(0,2,4,6)),(7,(1,5)),(9,(0,2,4,6))) for c in cs],
    ['Four source cells are visually empty at columns3–4,rows7–8; other floor is concealed beneath racks.'],
    floor=dict(type='purpleCoverage',initial=['00000000']*7+['00011000']*2+['00000000']*2))
add(100, ['brgrggyg#', 'ygbbgbrg#', 'ryybbrybV', 'SSSSybygV', 'SSSSrybby', 'JJSSrrggb', 'JJSSgryrb', 'JJSSSSrry', 'JJSSSSbgb'] + ['##JJJJ###'] * 2,24,
    dict(cameras=4,swords=50,locks=1,soil=16),
    [actor('SwordRack',0,3,2,2,swords=10,stage='closed'),actor('SwordRack',2,3,2,2,swords=10,stage='closed'),actor('SwordRack',2,5,2,2,swords=10,stage='closed'),actor('SwordRack',2,7,2,2,swords=10,stage='closed'),actor('SwordRack',4,7,2,2,swords=10,stage='closed')]+[actor('Camera',c,r,2,2) for c,r in ((0,5),(0,7),(2,9),(4,9))]+[actor('GuardianLock',8,2,1,2)],
    ['Star-lock target has visible1×2 footprint and the same HUD icon asLevel90 locks, rather than large lower coin chamber from95.','16 soil cells are under four2×2 Cameras; partial reveal observed while some Cameras remain.','Camera capture/power-hit thresholds cannot be inferred from the opening.'],
    floor=dict(type='soil',rows=['000000000']*5+['110000000']*4+['001111000']*2))

# The uncovered soil below the cabinet bank and between the Sword Rack banks
# has no pieces at entry. Preserve the underlying active cells for later refill.
for level in (77, 93):
    DATA[level]['initiallyEmptyCellsTopDown'] = [
        dict(x=x, row=row) for row, line in enumerate(DATA[level]['gridTopDown'])
        for x, value in enumerate(line) if value == 'D'
    ]

proof95 = 'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_85827602-4eb7-487e-b9ea-31b104d5c8e7/Screens/20261122T010739_619335900_L095_M11_Settled.png'
DATA[95]['sources'].append(dict(path=proof95,sha256=hashlib.sha256((ROOT/proof95).read_bytes()).hexdigest(),role='opened5×5 coin bank directly exposes center purple seed'))

clean79 = 'Verification/Campaign/Chapter2Reference/OpeningColorEvidence/L79_PreEvent_10.05.png'
video79 = 'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_0203ba59-4688-4f5b-a8e4-a217ec6d55bf/Video/MV237_20261119T053719_499893900_0001.mp4'
DATA[79]['sources'] += [
    dict(path=clean79, sha256=hashlib.sha256((ROOT/clean79).read_bytes()).hexdigest(),
         role='all15 clean original ordinary colors before event insertion', requestedVideoOffsetSeconds=10.05),
    dict(path=video79, sha256=hashlib.sha256((ROOT/video79).read_bytes()).hexdigest(),
         role='original native entry video for the derived10.05-second frame'),
]
DATA[79]['ordinaryColorEvidence'] = dict(
    firstColumn=3, firstRow=3, gridTopDown=['ggb','ybg','yby','byg','ggy'],
    eventReplacementsExcluded=[dict(x=x,row=row) for x,row in ((3,3),(5,3),(3,4),(3,5),(5,5))],
    initialPowerGrant=False)
DATA[79]['uncertainties'][1]='Five Winged event replacements are excluded; all15 original ordinary colors are directly visible in the pre-event video frame at10.05 seconds.'
DATA[84]['ordinaryColorEvidence'] = dict(
    firstColumn=0, firstRow=4, gridTopDown=['yygyr','yrygy','bbggr','ggyrr','grbbg','ygyyr'],
    eventReplacementsExcluded=[], initialPowerGrant=False,
    observedFirstSwapTopDown=[dict(x=2,row=4),dict(x=2,row=5)],
    observedSettledPowersAfterFirstSwap=[dict(type='verticalRocket',x=2,row=5),dict(type='Winged',x=2,row=6)])

# Visible riveted bands determine the additional reinforced crate stages.
for n,bands in {79:3,82:1,88:1,95:0,98:3}.items():
    DATA[n]['reinforcedCrateVisualBands']=bands
    DATA[n]['crateDurabilityEvidence']='Directly transcribed band/rivet stage; one contact per stage remains the runtime contact rule.'
DATA[88]['crateVisualBandsTopDown']=[dict(x=x,row=row,bands=0) for row in range(1,5) for x in range(4)]
for value in DATA[88]['actors']:
    if value['type']=='GemBar' and value['anchor']==[5,5]:
        value['reverse']=True
for value in DATA[97]['actors']:
    if value['type']=='GemBar' and value['footprint']==[1,5]:
        value['reverse']=True
for n in [78,88,90,97]:
    cased=n in [78,88,97]
    for value in DATA[n]['actors']:
        if value['type']=='GemBar':
            value.update(color=3 if cased else 1,casingLayers=2 if cased else 0,
                         approvedVariant='Chapter1PurpleCasing419' if cased else 'Chapter1GreenCore417')

# The only uncovered cell has an actual TNT in the native opening. Its source
# entitlement is unisolated, but removing it creates an unplayable board.
DATA[89]['gridTopDown'][4]='FFFF!FFFF'
DATA[89]['legend']=dict(LEGEND, **{'!':'opening TNT visible in native entry; entitlement provenance not isolated'})
DATA[89]['authoredPowersTopDown']=[dict(x=4,row=4,type='bomb')]
DATA[89]['uncertainties'][0]='The central opening TNT is directly visible and required to open the entirely blocked board; native level-versus-event entitlement provenance remains unisolated.'

for data in DATA.values():
    if 'bottles' in data['goals']:
        data['goals']['syrupBottles']=data['goals'].pop('bottles')


if __name__ == '__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('levels',type=int,nargs='*',help='Only rewrite these late layouts; omit for76-100.')
    args=parser.parse_args()
    selected=sorted(args.levels or DATA.keys())
    assert all(n in DATA for n in selected), selected
    dest=OUT/'Layouts';dest.mkdir(exist_ok=True)
    for n in selected:
        data=DATA[n]
        (dest/f'Level{n:03}.json').write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n','utf8')
    print(f'Wrote {len(selected)} visible layouts to {dest}')
