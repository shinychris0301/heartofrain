"""Source-only Level56 audit. Writes only this new Level56Review folder."""
from pathlib import Path
import json,hashlib
OUT=Path(__file__).resolve().parent
ROOT=next(p for p in OUT.parents if (p/'Codex_Handoff').is_dir())
BOOT=ROOT/'Verification/Evidence/MatchVillains237/ADBBlueStacks/Boot_fb241dd1-ce44-47ee-beff-5c4b941d7e42'
def bind(p):return dict(path=p.relative_to(ROOT).as_posix(),bytes=p.stat().st_size,sha256=hashlib.sha256(p.read_bytes()).hexdigest())
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def write(n,o):(OUT/n).write_text(json.dumps(o,indent=2,allow_nan=False)+'\n',encoding='utf-8')
assert not (OUT/'ReferenceManifest.json').exists(),'Frozen source audit cannot be overwritten.'
ledger=ROOT/'Verification/Campaign/Chapter2Reference/Layouts/Level056.json'
l=read(ledger); grid=l['gridTopDown']
active=[dict(x=x,y=10-r) for r,row in enumerate(grid) for x,c in enumerate(row) if c!='#']
flowers=[dict(x=x,y=10-r) for r,row in enumerate(grid) for x,c in enumerate(row) if c=='F']
void=[dict(x=x,y=10-r) for r,row in enumerate(grid) for x,c in enumerate(row) if c=='#']
assert len(active)==80 and len(flowers)==26 and len(void)==19
actors=[dict(x=a['x'],y=0,length=a['height'],orientation='vertical_up',sourceObstacleColor=3,approvedCasingLayers=2) for a in l['actors']]
assert sum(a['length'] for a in actors)==44
observations=[]
def frame(group,pts,note,direct=True):
 p=OUT/'SourceFrames'/group/('Frame_%010d.png'%pts);s=read(p.parent/'Selection.json');f=next(f for f in s['frames'] if f['pts']==pts)
 observations.append(dict(group=group,pts=pts,timeBase=s['timeBase'],seconds=f['seconds'],image=bind(p),video=s['video'],viewMode='full_original_PNG' if direct else 'resized_navigation_atlas',observation=note))
frame('OpeningCleanCandidate',1415985,'Clean settled26-move opening before Orb: all10ordinary colors and80-cell diagonal geometry; cell0,8 is red. Eight full purple casings above fixed bases; white flowers fill26 cells. Six existing purple source-floor cells are partly hidden by the last pillars.')
frame('OpeningCleanCandidate',1422353,'After clean frame the external event inserts Orb at0,8 with visible event label; not an authored initial power. No turn has been spent.',False)
frame('FirstYellowMatch',223640,'Before YellowV3,25moves/8crystals/26flowers/74floor. Several frontier covers have lost white blossoms but retain purple foliage. First Orb command did not collect flower goals despite visible first-stage changes.')
frame('FirstYellowMatch',628485,'After YellowV3,24moves/8crystals/24flowers/74floor; two previously weakened covers gone, other covers remain foliage-only. Ordinary pieces are falling/refilling newly accessible cells; covers and bases remain fixed.')
frame('CasingBlast',338150,'Before TNT+Rocket,17moves/8crystals/8flowers/74floor. Purple casings intact on most roots; earlier small bottom crack onfirstroot. This is already a progressed state, not fresh opening.',False)
frame('CasingBlast',607990,'After TNT+Rocket,16moves/8crystals/7flowers/74floor. Same command leaves cracked purple casings on several roots, fully bare green rod onx3, and intact casings onx4/5. This compound attack does not isolate exact individual hit count per root.')
frame('DirectCrystalRocket',475859,'Before direct vertical Rocket:10moves/8crystals,flowers checked,74floor. Barex5rod reaches worldy4; original authored taller length has already been reduced. Source Rocket directly above it at5,5.')
frame('DirectCrystalRocket',741117,'After direct Rocket and cascades:9moves/8crystals/74floor; barex5top now worldy3, one-cell shortening at fixed base. Released5,4 and5,5 contain ordinary green pieces. Crystal goal stays8 while root survives.')
frame('LastPillarFloor',315691,'3moves,onecrystal remains atx8/worldy0..1;flowers checked,floor74. Purple sourcefloor atx6/7/worldy0..1 is already exposed under ordinary/power items; seed placement is not a global all-crystals visibility lock.')
frame('LastPillarFloor',497339,'2moves,floor53 whilecrystalHUD stillreads1; finalbodyregion is heavily obscured by powers. This demonstrates HUD counters need not update simultaneously; it does not prove a live root can/cannot permit floor spread.')
frame('LastPillarFloor',584502,'2moves,crystalcheck,floor21; connected purple coverage now spans many active cells while independent powers/refills remain in flight. No void becomes an active cell.')
frame('LastPillarFloor',944182,'Same finalchain,2moves,floor2; distinctnewordinary bodies and remainingpowers visible on covered floor. The last two targets are not an opening state.')

mechanics=[
 dict(topic='flower stage',observed='White-flowered cover can lose blossoms without incrementing the flower goal; later disappearance increments it. Source foliage stays in its cell, ordinary tiles enter the freed cell.',approvedMapping='Reuse current FlowerGrass447/ConnectedGrassBed413 two-stage cover semantics and approved artwork; source purple foliage does not authorize a regular tileID3.',notEstablished='A compound Orb/cascade does not determine one unique sourcecontact per changed cover or hidden generator rules.'),
 dict(topic='emerald casing and length',observed='Closed purple sleeve, cracked sleeve with green opening, and baregreen rod are directly visible. Bare rod shortens from top toward its fixed grinder/base. Goal counts whole survivingroots, not every removed section.',approvedMapping='Eight native417rods/base meshes and419purple sleeve stages, independent coverHP2 and length2..9. Preserve current approved textures/GUIDs; do not stretch one sprite over arbitraryheight.',notEstablished='The selected TNT+Rocket chain contains multiple hits; source pixels alone do not prove exact two-contact durability. Two-sleeve setting is retained approvedfamilyconfiguration, not a new count inference.'),
 dict(topic='floor',observed='Six initial purple-covered cells formx6..8/y0..1, partly concealed by pillars. Source goal74 held through much of the attempt; after finalpowerchain purplecoverage expands andgoal drops74→53→21→2 in sampledframes.',approvedMapping='Reuse current connected Rainwater Floor407/FloorWave409 presentation and local contact/spread logic. Purple referencefloor art is not an active regularcolor.',notEstablished='No universal all-eight-emeralds-gone unlock is proved. Earlier availability/actualseedcontacts and source goal-flight lag are not isolated. The one shownchain cannot determine exact local propagation/multi-power/refill scheduling.'),
 dict(topic='powers and gravity',observed='External Orb replaces clean red0,8 beforefirstinput. Earned Rockets/TNT/winged/Orb appear later; directRocket shortensrod and tiles refillspaceabove. Flower removal also permitsfall/refill.',approvedMapping='Clean default opening has no forcedexternalpowers. Preserve current separately approved Rocket/Bomb/item activation semantics and earlierlevels.',notEstablished='Private RNG, exacttargeting, combo contact order and millisecondsourcewaiting rules are not determined by these boundedframes. NoTurtles occur in56; noTurtleflag shouldbeinvented.')]
audit=dict(version=1,level=56,status='SOURCE_AUDIT_COMPLETE',scope='Read-only retainedreference audit; new receipts only. NoUnity/ADB/input/native56orAndroid56test claimed. Level55approvedinputs untouched;57held.',
 sources=[bind(ledger),bind(BOOT/'Actions.jsonl'),bind(ROOT/'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_55_56_FIELD_NOTES.md')],
 opening=dict(columns=9,rows=11,activeCells=80,inactiveCells=19,moves=26,goals=dict(emeraldRoots=8,flowers=26,floorRemaining=74),
  cleanGridTopDown=read(OUT/'RecoveredOpeningColors.json')['cleanGridTopDown'],active=active,void=void,flowerCells=flowers,
  emeraldActors=actors,emeraldFootprintCells=44,ordinaryCells=10,confirmedOrdinary=read(OUT/'OpeningColorEvidence.json')['confirmedCells'],
  initiallyCoveredFloor=[dict(x=x,y=y) for x in (6,7,8) for y in (0,1)],turtles=0,authoredStartingPowers=[],
  excludedExternalOrb=dict(x=0,y=8,cleanUnderlyingColor=2,evidence='Clean15.733167 followedbyeventOrb15.803922; allgoals/movesunchanged.')),
 recoveredOpening=bind(OUT/'RecoveredOpeningColors.json'),openingHSV=bind(OUT/'OpeningColorEvidence.json'),
 observations=observations,mechanics=mechanics,
 acceptanceNeeded=[
  'Fresh real GameplayScreen Level56opening:80-cell mask/19void,26moves,10exactsourcecolors,8distinctrods oflength2..9/cover2,26flowers,74floorremaining/sixcoveredseeds; noforcedOrb orregular0/3.',
  'Peractor/root source clocks and actualrod/base/sleeve meshownership:closed→cracked→bare→shortened→retired, no stretchedtips, ghostbases, lostretainedmaterial or borrowedrootstage. Exactgoalonlyatfullrootretirement.',
  'FlowerHP2→1 with no goal then removalwithgoal, connectedapprovedart andcontactdatedrefill. Ordinaryexisting/topbirthtransit mustrespect steppedmask andoccupiedrod/covercells.',
  'Floor actualconnectedcoverage/goal HUD at exactlocalcontacttimes, sixhiddeninitialseeds, positiveexposedseedinteraction whileanotherrootlives ifnativecaseallows. Do notaddglobalunlock basedonlatecounterobservation.',
  'Multiplepower contacts, createdpowers, checkpoint/RNG/retry and previousapproved51–55 regressions; dynamicqualifiedraw/compiled datedfixtures beforeactualGPU/player observations.',
  'IndependentAndroidOSinput/palette/installedidentity/freshmanualreset andownerreview remain required before57; unaidedsolverclears are nothumanbalance/privateRNG parity.'
 ],limitations=['Sourcevideo is variable cadence; timestamps are originalPTS and only selected full frames were directly inspected. JPEG overviews are navigation.','Sourcegoalicons can lag physicalcontacts. HeavycompoundFX hide somehits, so noexactper-ray timing/globalfloorlock is inferred.','Initialsixfloorpositions reconcile ledger/80−74 and late exposedrectangle; notallcoveredpixelsareunobscured atinitialopening.','Currentartreuse is required; sourcevisualanalysis is not approvaltoimport sourcegameart, inventnewrules ormodifyLevel55.'])
write('ReferenceAudit.json',audit)
md='''# Level56 retained-reference audit

The source is9×11 with80 active cells,26moves,eight emerald roots,26two-stage flower covers and74remaining floor cells. Ten ordinary cells are directly known. The clean pre-event frame at originalPTS1415985/90000 (15.733167s) resolves the former Orb-obscured world(0,8) as red/Heart2; the remaining nine agree with the ledger. The small source-bound [recovery receipt](RecoveredOpeningColors.json) supports a narrow correction without changing the historicalledger. [All10 HSV measurements](OpeningColorEvidence.json) include actualsourcepixelcenters.

Eight vertical pillars sit at x1..8,y0 with lengths2..9 (44occupiedcells);26flowers+44pillar cells+10ordinary=80. Nineteen cells remain outside the mask. Six initially purple-covered floor cells are x6..8,y0..1;80−6=74 targets. The initialview partlyconceals those cells; the later final-pillar view exposes x6/7 and agrees with the retained rectangle. There are noTurtles. The Orb is visibly inserted by an external event after the clean opening and is excluded from authored starters.

Flower covers visibly lose white blossoms while retaining foliage without goal credit, then disappear with goal credit and allow refill. Purple sleeves have closed, cracked and baregreen states; bare rods shorten from the top toward fixed bases. The direct Rocket sample shortens x5 byonecell and refills freed cells while the root goal stays8. Compoundblast frames do not isolate the exact number ofhits per sleeve. Preserve the alreadyapproved two-sleeve/length semantics and current417/419/447/413art; purple obstacles do not authorize reserved regularcolor3.

Late in the referenceattempt,onepillar remains while the floor count is74. In the final compoundchain the count reaches53 while the crystalHUDstillshows1, then21 with thecrystalcheck, and2 later. Goalflight/FX obscure physical retirement. This does **not** prove a global all-pillars-gone floor gate, or exact per-ray/refill timing. Reuse approved localfloor/contact behavior pending qualifiedcaseevidence; keep the source observation distinct from an inferredrule.

The [JSON audit](ReferenceAudit.json) binds originalPTS/fullframes, allplacements and a bounded native/GPU/Android acceptance list. NoUnity,ADB,inputorproduction/art/datachanges were made by this sourceaudit. Current56 engine/devicequalification, privateRNG/targeting, humanbalance, physicalphone andstoreacceptance remain separate;57requiresownerapprovalof56.
'''
(OUT/'ReferenceAudit.md').write_text(md,encoding='utf-8')
paths=set(p for p in (OUT/'SourceFrames').rglob('*') if p.is_file())
paths.update([OUT/'ExtractReference.py',OUT/'FreezeOpeningEvidence.py',OUT/'FreezeReferenceAudit.py',OUT/'OpeningColorEvidence.json',OUT/'RecoveredOpeningColors.json',OUT/'ReferenceAudit.json',OUT/'ReferenceAudit.md',ledger,BOOT/'Actions.jsonl',ROOT/'Codex_Handoff/Documentation/237_MATCH_VILLAINS_LEVELS_55_56_FIELD_NOTES.md'])
for p in (OUT/'SourceFrames').glob('*/Metadata.json'): paths.add(ROOT/read(p)['video']['path'])
write('ReferenceManifest.json',dict(version=1,level=56,status='FROZEN_SOURCE_ONLY',bindings=[bind(p) for p in sorted(paths)],bindingCount=len(paths),directFullFrameObservations=sum(o['viewMode']=='full_original_PNG' for o in observations),navigationOnlyObservations=sum(o['viewMode']=='resized_navigation_atlas' for o in observations),boundPNGFiles=sum(p.suffix=='.png' for p in paths),noProductionWrites=True,noEditorOrADB=True))
print(json.dumps({n:bind(OUT/n)['sha256'] for n in ['ReferenceAudit.json','ReferenceAudit.md','ReferenceManifest.json']}))
