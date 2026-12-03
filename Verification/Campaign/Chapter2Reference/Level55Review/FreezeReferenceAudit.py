from pathlib import Path
from PIL import Image
import colorsys
import hashlib
import json
import statistics

ROOT = Path.cwd()
OUT = Path(__file__).resolve().parent
BOOT = ROOT/'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_fb241dd1-ce44-47ee-beff-5c4b941d7e42'
SCREENS = BOOT/'Screens'
def bind(p):
    p=p.resolve();raw=p.read_bytes()
    return dict(path=p.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(raw).hexdigest(),bytes=len(raw))
def save(name,data):
    p=OUT/name
    assert not p.exists(), 'Immutable receipt exists: '+str(p)
    p.write_text(json.dumps(data,indent=2,ensure_ascii=True)+'\n',encoding='utf-8')
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))

opening=SCREENS/'20261111T234857_482665700_BS_L055_Opening.png'
pre=OUT/'SourceFrames/OpeningTransition/Frame_0008112602.png'
payload=OUT/'SourceFrames/FirstReveal/Frame_0000718937.png'
green=SCREENS/'20261111T235348_161328400_BS_L055_OrbGreenVault_before.png'
red=SCREENS/'20261111T235600_540082000_BS_L055_GreenVaultUnlock_after.png'
assert bind(opening)['sha256']=='09b31f52fd530a6d6abcd2acf3d2c8649ccc6f0be14d69895b9ce4cc8eb0deca'
assert bind(pre)['sha256']=='f2181d6824c66653ba08dd57952b11ce7d7fa3aabeeb24343e2b2f3389a27042'
assert bind(payload)['sha256']=='548bd99b6c9d01b12a53a3f67e37b85208bc34ceb4f54a912b874ac4ec819df0'

def hsv(p,cx,cy):
    im=Image.open(p).convert('RGB')
    values=[colorsys.rgb_to_hsv(*(v/255 for v in im.getpixel((x,y)))) for x in range(cx-6,cx+7) for y in range(cy-6,cy+7)]
    return dict(hueDegrees=round(statistics.median(v[0] for v in values)*360,6),saturation=round(statistics.median(v[1] for v in values),6),value=round(statistics.median(v[2] for v in values),6),sampleBox=[cx-6,cy-6,cx+6,cy+6],pixels=169)
mapping={'g':1,'r':2,'y':4,'b':5}
prototypes={1:117,2:3,4:44.3,5:216.8}
def nearest(h):return min(prototypes,key=lambda key:min(abs(h-prototypes[key]),360-abs(h-prototypes[key])))
cells=[]
for row,line in enumerate(['bbr?','byrr','grbg','bbyy']):
    for k,symbol in enumerate(line):
        if symbol=='?':continue
        x=k+5;y=9-row;cx=round(89+x*90.3);cy=round(461+row*90.3)
        sample=hsv(opening,cx,cy);assert nearest(sample['hueDegrees'])==mapping[symbol]
        cells.append(dict(x=x,y=y,color=mapping[symbol],symbol=symbol,source=bind(opening),pixelCenter=[cx,cy],hsv=sample,provenance='Stable first-attempt opening; cell unaffected by timed Rocket.'))
sample=hsv(pre,811,800);assert nearest(sample['hueDegrees'])==4
recovered=dict(x=8,y=9,color=4,symbol='y',source=bind(pre),pixelCenter=[811,800],hsv=sample,pts=8112602,seconds=90.140022,timeBase='1/90000',provenance='Directly visible Sun before timed Rocket replacement; board still slides beneath the entry character overlay. The same15 surrounding opening colors match the stable opening. No gameplay input occurred before the entitlement replaces this tile.')
cells.append(recovered)
opening_evidence=dict(version=1,level=55,status='PASS',scope='16 actual ordinary opening colors:15 stable-opening HSV samples plusone directly visible pre-bonus Sun HSV sample.',geometry=dict(columns=9,rows=10,stableFirstCenter=[89,461],pitch=[90.3,90.3],runtimeY='9-topDownRow',preBonusRecoveredCellCenter=[811,800],preBonusBoardTranslated=True),activeRegularColors=[1,2,4,5],prototypeHueDegrees=prototypes,cells=sorted(cells,key=lambda c:(-c['y'],c['x'])),recoveredCells=[recovered],count=16,knownFromStableOpening=15,directlyRecovered=1,productionCorrectionRequired=False,sources=[bind(opening),bind(pre),bind(OUT/'SourceFrames/OpeningTransition/Metadata.json'),bind(OUT/'SourceFrames/OpeningTransition/Selection.json')],limits=['Pre-bonus Sun is darker under the intro overlay; hue47.586deg remains close to stable Sun44.3deg and far from green117deg/red3deg/blue216.8deg.', 'Retry ordinary colors differ and were not substituted into the authored opening.', 'No event Rocket is authored; the pre-bonus underlying Sun already matches current color4. Original ledger remains unchanged.'])
save('OpeningColorEvidence.json',opening_evidence)

payload_cells=[]
for y in range(6):
    for x in range(5):
        family='coin' if x%2==0 else ('millcart' if y==5 else 'crate')
        cell=dict(x=x,y=y,family=family)
        if family=='crate':cell.update(visibleHorizontalBands=2,visibleRivets=4,authoredHP=3,durabilityLimit='Band count verifies stage artwork; an isolated universal hit-to-HP mapping is not established by this still.')
        payload_cells.append(cell)
reveal_meta=read(OUT/'SourceFrames/FirstReveal/Metadata.json')
retry_meta=read(OUT/'SourceFrames/RetryReveal/Metadata.json')
reveal=dict(version=1,level=55,status='PASS_DIRECT_FULL_PAYLOAD',safe=dict(x=0,y=0,width=5,height=6,coveredCells=30,initialColor=5,initialQuota=10,phases=[dict(color=5,count=10),dict(color=1,count=15),dict(color=2,count=10)]),payload=payload_cells,counts=dict(coin=18,crate=10,millcart=2),proof=dict(source=bind(payload),pts=718937,seconds=7.988189,timeBase='1/90000',video=reveal_meta['video'],hud=dict(moves=9,coins=18,crates=10,eggs=18,turtles=2),all30MembersVisible=True),formerlyReconstructedCoins=[dict(x=4,y=y,nowDirectlyVisible=True) for y in range(2,6)],chronology=[dict(seconds=0,observation='Closed Safe red quota1;10moves;18coins/10crates/18eggs/2animals.'),dict(seconds=5.020167,observation='9moves; streaks/sparks reach final dial while Safe cover remains.'),dict(seconds=5.984733,observation='Bright final dial/lock completion effect; cover still visible.'),dict(seconds=6.986989,observation='Large cover/dial fragments move aside and fixed coin/crate/animal grid becomes visible.'),dict(seconds=7.988189,observation='Complete18coin/10crate/2animal payload is unobscured; HUD coins remain18.')],alternatePowerReveal=dict(video=retry_meta['video'],action='Orb+red',journalActionId='20261112T002038_868483300',observation='In second attempt, one final red quota completes; payload appears and four coins disappear fromcolumn4,y2..5 within this command, before the next recorded input. This does not imply blanket opening-turn coin immunity.',times=[73.0073,74.005956,75.006911],quotaBefore=1,coinsBefore=18,coinsAfter=14),sources=[bind(payload),bind(OUT/'SourceFrames/FirstReveal/Metadata.json'),bind(OUT/'SourceFrames/FirstReveal/Selection.json'),bind(OUT/'SourceFrames/RetryReveal/Metadata.json'),bind(OUT/'SourceFrames/RetryReveal/Selection.json'),bind(green),bind(red)],limits=['Chronology uses sparse original samples; it bounds ordering rather than measuring an exact private animation delay.', 'Alternate Orb reveal does not isolate whether one power activation or a later chained activation removes the four coins.', 'The full first-attempt payload directly resolves the original four-coin reconstruction. Payload layout, counts and current authored Sun require no data changes.', 'No source observation establishes global random layout/target selection or all reinforcement durability rules.'])
save('SafeRevealEvidence.json',reveal)

ledger=ROOT/'Verification/Campaign/Chapter2Reference/Layouts/Level055.json'
audit=dict(version=1,level=55,status='REFERENCE_AUDIT_COMPLETE',scope='Level55 only; retained source/read-only production audit. No ADB, Editor, input, data, runtime or artwork mutation.',board=dict(columns=9,rows=10,activeCells=90,maskTopDown=['.........']*10,moves=21,gridTopDown=['EEEEEbbry','EEEEEbyrr','EEEEEgrbg','EEEEEbbyy']+['VVVVVEEEE']*6,ordinary=16,eggs=44,safeCovered=30,eggRanges=[dict(xMin=0,xMax=4,yMin=6,yMax=9,count=20),dict(xMin=5,xMax=8,yMin=0,yMax=5,count=24)]),goals=[dict(family='coin',count=18),dict(family='crate',count=10),dict(family='egg',count=44),dict(family='millcart',count=2)],safe=reveal['safe'],hiddenActors=[dict(x=1,y=5,family='millcart'),dict(x=3,y=5,family='millcart')],openingColorEvidence=bind(OUT/'OpeningColorEvidence.json'),safeRevealEvidence=bind(OUT/'SafeRevealEvidence.json'),originalLedger=bind(ledger),verifiedStageScreens=[dict(phase='blue',quota=10,source=bind(opening)),dict(phase='green',quota=15,source=bind(green)),dict(phase='red',quota=10,source=bind(red))],artworkAcceptance=['Reuse approved teal/gold wooden Safe416 and Counter416 for5x6 footprint, actual folding/retirement/reveal stages, with centered counter.', 'Reuse approved Turtle idle/retract/shell resources for hidden actors once created; do not introduce reference animal art.', 'Reuse approved coin, Egg and crate staged art; preserve currentGUIDs, palette and layouts. Native current crates configuredHP3; two visible bands/four rivets verified separately from general durability.'],mechanicAcceptance=['Safe color quotas progress blue10 -> green15 -> red10; closed Safe cannot be treated as a generic hitpoint obstacle.', 'Final color completion retires shared5x6 cover and creates30 fixed payload members exactly once.', 'Deferred coin/crate/actor goal stock must remain conserved while hidden, during shared-root retirement and after reveal/checkpoint.', 'Hidden actor source clocks and identities begin at actual reveal; approved Turtle rules apply after introduction, with no draw before creation.', 'Subsequent legitimate power hits may collect newly revealed coins within the same command; no blanket referenceSafe opening-turn immunity is inferred.', 'Source ordinary colors and retry randomness are distinct. No timed event Rocket or purchased booster is added to the authored board.'],knownLimits=['Reference first attempt failed and retry won with10moves remaining; these are source sample outcomes, not current deterministic route/balance promises.', 'Current approved Turtle behaviors extend owner rules from51-54; the still payload proof does not independently establish every roll/blocker interaction.', 'Precise private source clocks, seeded RNG, power target selection and general crateHP/contact mapping remain unmeasured.', 'Source pre-bonus board is translated beneath entry overlay; only stable15colors plus clearly exposed Sun are recovered.', 'No full application/profile/backend/provider/store/physical phone qualification or Level56 work is claimed.'])
save('ReferenceAudit.json',audit)
(OUT/'ReferenceAudit.md').write_text('# Level55 reference audit\n\nThe retained source proves a full9x10 board,21moves,44Eggs and a5x6 Safe at(0,0). The upper-right4x4 workspace has16 known colors. The formerly obscured top-right tile is a Sun, directly visible before the timed Rocket replaces it; current authored color4 is correct. Retry colors differ and were not substituted.\n\nThe Safe requires blue10,green15,red10. Its full first-attempt reveal at7.988189s shows all18coins,10reinforcedcrates andtwo animals: coins fill columns0/2/4 acrossy0..5, animals occupy(1,5)/(3,5), and crates fill columns1/3,y0..4. Thus thefour coins formerly reconstructed atc4,y2..5 are now directly proven. Two visible bands/four rivets verify the crate stage art; a universalHP rule is not inferred from that still.\n\nSparse original-PTS samples show final red completion, cover/dial retirement and the fixed payload. In the alternate Orb+red command, four revealed coins are collected before the next input; exact individual chained-activation attribution is not isolated. No source art redesign, data correction, event starter or RNG claim is required. Reuse approved Safe416/Counter416, Turtle and other obstacle resources.\n\nOpeningColorEvidence.json and SafeRevealEvidence.json contain the exact hashes, geometry, original PTS, cells and limits. Original ledger and approved54 evidence remain unchanged.\n',encoding='utf-8')
for name in ['OpeningColorEvidence.json','SafeRevealEvidence.json','ReferenceAudit.json','ReferenceAudit.md']:
    print(json.dumps(bind(OUT/name)))
