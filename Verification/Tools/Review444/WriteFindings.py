from pathlib import Path
import hashlib
import html
import json
import re

ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Verification/Evidence/GoldenHeart/Review444'
SRC=ROOT/'Unity/Assets/HeartOfTheRain'
CLONE=Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')
def read(p): return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def save(name,value): (OUT/name).write_text(json.dumps(value,indent=2,ensure_ascii=True)+'\n',encoding='utf-8')

native=read(OUT/'NativeChecks.json')
build=read(OUT/'BuildB/BuildReceipt.json')
device=read(OUT/'LDPlayer/DeviceChecks.json')
installed=read(OUT/'LDPlayer/InstalledReceipt.json')
manual=read(OUT/'LDPlayer/ManualChecks.json')
assert native['status']=='PASS_LEVEL32_NATIVE444' and native['engineErrors']==0
assert build['status']=='PASS_ISOLATED_REVIEW444' and build['errors']==build['warnings']==0
assert device['status']=='PASS_LEVEL32_DEVICE444' and device['finalWon'] and device['retryPassed']
assert installed['status']=='PASS_MANUAL_INSTALL444' and installed['apkSHA256']==build['apkSha256']
assert manual['actions']==manual['createdPowers']==0 and manual['moves']==18 and manual['soil']==36
assert all(device[k]==0 for k in ['errors','exceptions','hudMismatchFrames','boundsViolations','terrainMismatchFrames','materialFaultFrames','textFaultFrames'])
assert sha(SRC/'M47/Data/Levels/C01_L031.json')==read(OUT/'Approved31.json')['levelJSONSHA256']

files=['M46/Runtime/BoardModel.cs','M46/Runtime/EmeraldColumns417.cs','M46/Runtime/BoardPresentation.cs',
 'M46/Runtime/SoilPresentation443.cs','M48/Runtime/AdvancedObstacleRulesPure.cs',
 'M47/Runtime/EmeraldColumnVisual417.cs','M47/Runtime/GameplayScreen.cs','M47/Runtime/ConnectedSoil443.cs',
 'M47/Runtime/CoveredFloorVisual255.cs','App/Profile/Runtime/VersionedLevel117.cs',
 'M47/Data/Levels/C01_L032.json','Resources/HOTR_LegacyLevels444/C01_L032.json']
files += [p.relative_to(SRC).as_posix() for folder in ['Review417','Review419','Review443'] for p in (SRC/'Gameplay/Art'/folder).rglob('*') if p.is_file()]
parity=[]
for rel in files:
 a,b=SRC/rel,CLONE/rel
 assert b.exists(),rel
 x,y=sha(a),sha(b)
 if x==y: parity.append(dict(path=rel,sha256=x,parity='exact bytes'))
 else:
  assert rel.endswith('.meta'),rel
  matched={}
  for field in ['guid','enableMipMap','sRGBTexture','isReadable','filterMode','maxTextureSize','textureType','spriteMode','spritePixelsToUnits','alphaIsTransparency']:
   pattern=r'^\s*'+field+r': (.*)$'
   left,right=re.findall(pattern,a.read_text(),re.M),re.findall(pattern,b.read_text(),re.M)
   assert left==right,(rel,field,left,right)
   if left: matched[field]=left
  assert 'guid' in matched
  parity.append(dict(path=rel,sourceSHA256=x,cloneSHA256=y,parity='same GUID and critical import settings; Unity-generated metadata differs',matched=matched))
save('SourceCloneParity.json',dict(status='PASS_SOURCE_CLONE_PARITY444',files=parity))

level=read(SRC/'M47/Data/Levels/C01_L032.json')
prior=read(SRC/'Resources/HOTR_LegacyLevels444/C01_L032.json')
changed=sorted(k for k in level.keys()|prior.keys() if level.get(k)!=prior.get(k))
assert changed==sorted(['emeraldBarVersion444','emeraldSleeveLayers','initialPowerUps','initialTiles','integrationNotes','obstacles','revision','soilClearVersion443'])
assert not level['initialPowerUps'] and len(level['initialTiles'])==27
reference=read(OUT/'Reference/Observations.json')
mapped={(t['x'],t['y']):t['color'] for t in level['initialTiles']}
for y,row in zip([8,7,6],reference['referenceOpeningColorsTopToBottom']):
 for x,color in enumerate(row): assert mapped[x if x<4 else x+1,y]==color
save('DataDiff.json',dict(status='PASS_LEVEL32_DATA_DIFF444',changedFields=changed,
 priorSHA256=sha(SRC/'Resources/HOTR_LegacyLevels444/C01_L032.json'),currentSHA256=sha(SRC/'M47/Data/Levels/C01_L032.json'),
 unchanged=dict(columns=9,rows=9,activeCells=81,moves=18,soil=36,seed=58332),
 referenceColorsMapped=24,extraCenterColors=3,removedUnearnedPowers=5,
 casing='Independent one-contact purple cover, then green core',
 directions='Upper fixed right grinder; lower fixed left grinder',
 exactPriorCheckpointRecovery=True))

regressions=[]
for p in sorted((OUT/'Regressions').rglob('*.json')):
 r=read(p)
 if isinstance(r,dict) and 'status' in r:
  assert r['status'].startswith('PASS_') and not r.get('error'),p
  checks=r.get('checks');checks=len(checks) if isinstance(checks,list) else checks
  regressions.append(dict(file=p.relative_to(OUT).as_posix(),status=r['status'],checks=checks))
assert len(regressions)==13
limits=[
 'Only the dedicated LDPlayer instance was connected; physical-device testing remains pending.',
 'The native reference is eight columns/32 soil; the app retains its approved nine-column/36-soil adaptation.',
 'Reference clear:17 actions with five event-granted powers. Local checked clear:7 actions without those powers. Exact native RNG/refill and human difficulty are not established.',
 'Outside-board rejection and the first ordinary swipe were Android OS inputs. The remaining six clear actions used normal-speed GameplayScreen handlers.',
 'Native contacts show the casing/core transition, but universal native per-contact capping and targeting rules remain unproven.',
 'This isolated preview does not certify main-app settlement, celebrations, ads, payments or hosted catalog deployment. Earlier Review426 tutorial gaps remain open.',
]
save('Findings.json',dict(status='PASS_LEVEL32_REVIEW444B_READY_FOR_OWNER',date='2026-11-18',level=32,ownerApprovedThrough=31,
 rootCauses=['Legacy purple bar artwork stayed purple while shrinking instead of exposing a green core.',
 'Upper/lower grinder anchors were reversed relative to the reference.',
 'Five SkyDrop event powers were copied into an app without streak eligibility.',
 'Soil used the older per-cell presentation and end-of-sequence updates.'],
 changes=['Scoped independent covers and continuous cropped green cores with fixed opposing grinders.',
 'Approved purple casing fragments and green crystal chips move downward before fading.',
 'Approved connected brown soil clears at contacts; top-fed refill preserves the initially empty lower region.',
 '24 verified pre-bonus colors plus three center-column adaptation colors; no starting powers.',
 'Exact predecessor definition/checkpoints retained; no repeated first-encounter tutorial.'],
 native=native,device=device,installed=installed,build=build,regressions=regressions,
 reusedArt=['Gameplay/Art/Review417','Gameplay/Art/Review419','Gameplay/Art/Review443'],
 apk='E:/HOTR_BuildTemp/Review444/GoldenHeart_GameplayReview444B.apk',mainInstalledAppTouched=False,hostedCatalogDeployed=False,level33Started=False,limitations=limits))

figures=[('Reference: pre-bonus tile colors','Reference/BeforeBonus.png'),('Reference: whole casings','Reference/Opening.png'),
 ('Reference: green cores revealed','Reference/AfterCoverBreak.png'),('Reference: fixed grinders and retraction','Reference/AfterSectionLoss.png'),
 ('Installed LDPlayer opening','LDPlayer/OpeningSoil.png'),('Independent casing breaks','LDPlayer/RevealedCore.png'),
 ('Moving pillar fragments','LDPlayer/FallingPillarShards.png'),('Tiles refill from above into the soil','LDPlayer/TopFedSoilFill.png'),
 ('Full clear','LDPlayer/Final.png'),('Fresh manual preview','LDPlayer/ManualOpening.png')]
cards=''.join('<figure><figcaption>'+html.escape(t)+'</figcaption><a href="'+p+'"><img loading="lazy" src="'+p+'"></a></figure>' for t,p in figures)
links=[('Findings.json','Findings'),('NativeChecks.json','Native checks'),('LDPlayer/DeviceChecks.json','LDPlayer audit'),
 ('LDPlayer/InstalledReceipt.json','Installed APK'),('SourceCloneParity.json','Source parity'),('Reference/Observations.json','Reference analysis'),('DataDiff.json','Data diff')]
page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Level32 covered pillars - Review444 B</title><style>body{margin:24px auto;max-width:1100px;padding:0 18px;background:#eaf5fc;color:#173a50;font:17px/1.5 system-ui}h1{line-height:1.15}a{color:#005a98;margin-right:14px}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(250px,1fr));gap:18px}figure{margin:0;background:white;padding:12px;border-radius:12px}img{width:100%;height:auto}figcaption{font-weight:700;margin-bottom:8px}video{width:100%;max-width:420px}.note{background:white;padding:18px;border-radius:12px}</style>'''
page+='<h1>Level32: covered pillars above bare soil</h1><p class="note">Level31 is approved. Level32 now has independent purple covers, green cores, correctly opposed fixed grinders, falling fragments, and connected brown soil. The separate B preview is ready for review.</p>'
page+='<p>The app retains its nine-column adaptation:18 moves,two nine-section pillars and36 initially empty soil cells. All24 native pre-bonus colors were mapped, with three extra center-column tiles. Five unearned event powers were removed. First ordinary match reveals only the upper core; the lower cover and soil remain intact.</p>'
page+=f'<p>Native Unity2022:{native["checks"]} assertions / {native["gpuSamples"]} GPU renders. Thirteen targeted regressions passed, including Level31 and the earlier covered-pillar levels. LDPlayer:{device["frames"]} audited frames,full clear in7 actions /11 moves left,then retry. Both covers,18 sections,two pillars and36 soil clear once. Zero audited runtime,Hud,terrain,material,text or bounds faults. Android errors0/warnings0.</p>'
page+='<p>'+''.join('<a href="'+p+'">'+html.escape(t)+'</a>' for p,t in links)+'</p><section>'+cards+'</section>'
page+='<h2>Installed LDPlayer gameplay capture</h2><video controls preload="metadata" src="LDPlayer/SoilBarsGameplay.mp4" poster="LDPlayer/OpeningSoil.png"></video><h2>Scope and limits</h2><ul>'+''.join('<li>'+html.escape(x)+'</li>' for x in limits)+'</ul><p>Separate package com.heartoftherain.review444. Fresh manual opening:18 moves,36 soil,two intact casings,zero starting powers,tool stocks3,no automatic play or timeout. Superseded emulator QA31 archived/removed. Main app/profile/catalog untouched. Level33 not started.</p></html>'
(OUT/'Comparison.html').write_text(page,encoding='utf-8')

doc='''# Level32 covered pillars and bare soil review

18 November 2026. Owner approved Level31 Review443 B and authorized Level32. Status: **IN_REVIEW on LDPlayer**, final B. No physical phone connected. Level33 has not been started.

Reference32 shows8 columns/9 rows,18 moves,two full-width purple-covered bars and32 initially bare soil cells. The upper grinder is on the right; the lower grinder is on the left. Direct footage shows purple shell fragments exposing complete green cores,then core sections retracting into fixed grinders. All24 top-row colors were decoded before SkyDrop replaced five tiles. The app retains its approved full9x9 adaptation,18 moves,two nine-section bars,36 bare soil cells and seed58332. The extra center column uses three ordinary colors. Five unearned event powers were removed; match-created powers remain.

The older local version used permanently purple shrinking rods,opposed the grinder anchors incorrectly,and used legacy per-cell soil. New emeraldBarVersion444=1 enables independent one-contact casings and the approved continuous rod/casing mesh renderer. Casing uses approved purple art; its first hit reveals the entire green core without removing a section or changing the other pillar. Later distinct contacts remove sections. Grinders remain fixed; texture crops at constant density rather than stretching. Cover fragments span the struck rod and fall; green chips emit at the disappearing tip and fall. Both stay masked. The approved connected brown soil and icon from31 use soilClearVersion443=1 for contact-timed clears and falling crumbs. Tiles begin only in the upper three rows; the lower36 cells remain empty while the two barriers block supply,then fill from authored top-edge entries. No repeated first-encounter tutorial is invented for already-known mechanics.

All changes are scoped to new Level32 flags. Exact predecessor JSON and checkpoint2 remain under HOTR_LegacyLevels444; new covered-bar checkpoint7 retains both independent cover states and RNG. Older pre-344 definition/art recovery remains. Approved31 JSON is hash-identical. Gameplay mutations remain in model/tool services; animations do not grant rewards.

Native Unity2022.3.62f3:4,766 assertions /five GPU renders. Verified opening geometry/colors/no bonus powers,independent casing and core/tool contacts,stock/move accounting,blocked empty-soil supply,top-edge births,exact checkpoint restoration,legacy recovery,masked continuously cropped rod positions,Hud contact order,both playback compilers,full clear and zero native errors. Checked route:7 actions/11 moves left,36 soil,two cover losses,18 section losses,two pillar retirements,12 match-created powers and300 top-edge spawns. Thirteen regressions passed:31,30,29,28,24,22,12,13,14,Ram model,Ram tutorial,SavedDefinitions and Introductions.

Final B Android build:zero errors/warnings,using the established qualified Unity6 clone. Runtime/data/PNG source/clone bytes match; Unity-generated metadata differences retain original GUIDs and critical import settings. Production build guards/settings restored by exact hash. All project/build/cache/log/APK work is on E:.

Installed LDPlayer test:actual outside-board tap and first ordinary swipe,remaining six inputs through normal-speed GameplayScreen handlers,all cover/core/debris/refill/soil phases,full clear and retry;zero audited runtime,exceptions,Hud,terrain,material,text or bounds faults. Final installed APK hash verified. Fresh manual Level32 remains ready with18 moves,36 soil,two full intact casings,zero powers/accepted inputs and tool stocks3;no auto-play or timeout. Superseded QA443 report archived before exact package uninstall. Main app/profile/catalog untouched.

Limits:physical phone pending;not wholly manual or human difficulty certification. Native geometry is8 columns/32 soil and its17-action clear used five event powers. Exact later RNG/refill/targeting and universal native contact caps are unproven. Main-app settlement,celebrations,ads,payments and hosted deployment were not tested. Earlier Review426 tutorial gaps remain open.

Changed source:Level32 JSON;BoardModel field/guards;AdvancedObstacleRulesPure casing initialization/validation;EmeraldColumns417 animation poses and fragments;EmeraldColumnVisual417 scoped renderer;GameplayScreen renderer flag;VersionedLevel117 and verification fixtures;exact predecessor JSON/meta;new LevelThirtyTwo444Verification. Existing approved art/GUIDs reused. Tools:Verification/Tools/Review444.

APK:E:/HOTR_BuildTemp/Review444/GoldenHeart_GameplayReview444B.apk. Package:com.heartoftherain.review444.

Evidence:Verification/Evidence/GoldenHeart/Review444/Comparison.html,Findings.json,NativeChecks.json,LDPlayer/DeviceChecks.json,LDPlayer/InstalledReceipt.json,SourceCloneParity.json,DataDiff.json and Reference/Observations.json.
'''
doc+='\nAPK SHA-256:'+build['apkSha256']+'.\n'
(ROOT/'Codex_Handoff/Documentation/444_LEVEL32_COVERED_PILLARS_AND_BARE_SOIL_REVIEW.md').write_text(doc,encoding='utf-8')
update='18 November review444 LEVEL32: Owner approved31 Review443 B. Preserved full9x9/81 cells,18 moves,two nine-section pillars,36 bare soil and seed58332. Mapped24 reference colors plus3 center-column tiles;removed5 unearned event powers. Corrected upper-right/lower-left fixed grinders;scoped independent purple casing/green core transitions,continuous crop and falling chips. Approved connected brown soil clears at contact;bare lower cells fill only from top entries after barriers open. Exact predecessor/checkpoint2 and new checkpoint7 recover. Native4766/5 GPU;13 targeted regressions pass;approved31 JSON unchanged. Final B Android errors0/warnings0. LDPlayer full clear7/11 left and retry;zero audited runtime/render/Hud/text faults. Final installed hash/fresh manual opening verified;QA443 archived/removed on emulator. Main app/profile/catalog untouched. No physical phone;9-column adaptation,native event aids,exact later RNG/human balance/main-app integration and Review426 tutorial gaps remain explicit. Level32 IN_REVIEW;33 not started. See444_LEVEL32_COVERED_PILLARS_AND_BARE_SOIL_REVIEW.md and Verification/Evidence/GoldenHeart/Review444/Comparison.html.'
for name in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
 p=ROOT/'Codex_Handoff/Documentation'/name;t=p.read_text(encoding='utf-8-sig')
 if update not in t:
  first,rest=t.split('\n',1);p.write_text(first+'\n\n'+update+'\n'+rest,encoding='utf-8')
p=ROOT/'Codex_Handoff/Documentation/443_LEVEL31_SOIL_REFERENCE_AND_DESIGN_REVIEW.md';t=p.read_text(encoding='utf-8-sig')
approval='18 November 2026 follow-up: owner approved Level31 Review443 B and authorized Level32. Approved definition/APK hashes are frozen in Review444/Approved31.json. Level31 JSON remains unchanged.'
if approval not in t:p.write_text(t.rstrip()+'\n\n'+approval+'\n',encoding='utf-8')
print('PASS: Level32 findings,parity,reference map and current documentation written.')
