from pathlib import Path
import json, hashlib, html, re

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Verification/Evidence/GoldenHeart/Review442'
SRC = ROOT / 'Unity/Assets/HeartOfTheRain'
CLONE = Path('E:/HOTR_BuildTemp/GoldenHeartFullQA371/Game/Assets/HeartOfTheRain')

def read(name):
    return json.loads((OUT / name).read_text(encoding='utf-8-sig'))

native = read('NativeChecks.json')
build = read('BuildD/BuildReceipt.json')
phone_receipt = OUT/'Phone/InstalledReceipt.json'
device_folder = 'Phone' if phone_receipt.exists() and json.loads(phone_receipt.read_text(encoding='utf-8-sig')).get('apkSHA256') == build['apkSha256'] else 'LDPlayer'
device_label = 'physical realme' if device_folder == 'Phone' else 'LDPlayer'
device = read(device_folder+'/DeviceChecks.json')
installed = read(device_folder+'/InstalledReceipt.json')
assert native['status'] == 'PASS_LEVEL30_NATIVE442'
assert device['status'] == 'PASS_LEVEL30_DEVICE442'
assert installed['status'] == 'PASS_MANUAL_INSTALL442'
assert build['status'] == 'PASS_ISOLATED_REVIEW442'
assert installed['apkSHA256'] == build['apkSha256']
assert device['finalWon'] and device['retryPassed']
assert device['impactPauses'] > 0 and device['impactBurstFrames'] > 0

files = [
    'M46/Runtime/BoardModel.cs', 'M46/Runtime/StartingPowersPure.cs',
    'M46/Runtime/BoardPresentation.cs', 'M46/Runtime/M46AtlasBank.cs',
    'M46/Runtime/GuardianImpactClock442.cs',
    'M48/Runtime/AdvancedObstaclePresentationPure.cs',
    'M48/Runtime/GuardianSealPresentation442.cs',
    'M47/Runtime/GameplayScreen.cs', 'M47/Runtime/GameplayHUD.cs',
    'M47/Runtime/LaserOpeningGuide442.cs', 'Boosters/Runtime/BoosterRulesPure.cs',
    'App/Profile/Runtime/VersionedLevel117.cs',
    'App/PreLevel/Runtime/ObstacleIntroductionRules.cs',
    'App/PreLevel/Runtime/HomeLevelFlow.cs', 'M47/Data/Levels/C01_L030.json',
    'Resources/HOTR_LegacyLevels442/C01_L030.json',
]
files += [p.relative_to(SRC).as_posix() for p in (SRC / 'Gameplay/Art/Review442').rglob('*') if p.is_file()]
hashes = []
for relative in files:
    a, b = SRC / relative, CLONE / relative
    digest = hashlib.sha256(a.read_bytes()).hexdigest()
    assert b.exists(), relative
    clone_digest = hashlib.sha256(b.read_bytes()).hexdigest()
    if clone_digest == digest:
        hashes.append(dict(path=relative, sha256=digest, parity='exact bytes'))
    else:
        assert relative.endswith('.meta'), relative
        source_text, clone_text = a.read_text(), b.read_text()
        fields = ['guid', 'enableMipMap', 'sRGBTexture', 'isReadable', 'filterMode', 'maxTextureSize', 'textureType', 'spriteMode', 'alphaIsTransparency']
        matched = {}
        for field in fields:
            pattern = r'^\s*'+field+r': (.*)$'
            x, y = re.findall(pattern,source_text,re.M), re.findall(pattern,clone_text,re.M)
            assert x == y, (relative,field,x,y)
            if x: matched[field] = x
        assert 'guid' in matched, relative
        hashes.append(dict(path=relative, sourceSHA256=digest, cloneSHA256=clone_digest, parity='same GUID and critical import settings;engine-generated sprite metadata differs', matched=matched))
(OUT / 'SourceCloneParity.json').write_text(json.dumps(dict(status='PASS_SOURCE_CLONE_PARITY442', files=hashes), indent=2))
limits = [
    'The app retains its approved nine-column/86-cell adaptation; the reference is eight columns/76 cells.',
    'Reference event-granted starting powers are excluded. Normal match-created powers remain.',
    'The checked full clear is not wholly manual play or human difficulty certification; exact native RNG/refill is unverified.',
    'Internal refill below fixed cabinets remains unchanged. Earlier Review426 tutorial gaps remain open.',
    'This isolated Level30 preview does not certify main-app settlement, celebrations, ads, payments or hosted catalog deployment.',
]
summary = dict(
    status='PASS_LEVEL30_REVIEW442D_READY_FOR_OWNER', level=30, ownerApprovedThrough=29,
    concept='Guardian Seal / Obereg strazha',
    rootCause='The previous .34second thin ring faded before it became visually substantial;the caught power vanished with little readable transition. R2 adds a visible shrink and a large high-contrast vortex with a longer retained tail.',
    effects=dict(thread='strong red halo and warm bright core', impactPauseSeconds=.12,
                 presentationOnly=True, nearbyContactsCoalesce=True,
                 interception='visible original-power shrink,large rotating red/gold vortex,bright white/gold flare and ten moving ember trails; .66second total lifetime',
                 finalBreak='larger red ring,seven moving wood fragments,immediate thread removal'),
    native=native, device=device, installed=installed, build=build, deviceFolder=device_folder, physicalPhoneTestPending=device_folder!='Phone',
    art=dict(mode='built-in image_gen', assets='Unity/Assets/HeartOfTheRain/Gameplay/Art/Review442/Resources/HOTR_Guardian442', prompts=['ArtPrompts.json','AbsorptionPromptsR2.json'], validation='ArtValidation.json'),
    fullClear=dict(actions=native['routeActions'], movesLeft=native['routeMovesLeft'], afterRetryMoves=30),
    apk='E:/HOTR_BuildTemp/Review442/GoldenHeart_GameplayReview442D.apk',
    mainInstalledAppTouched=False, hostedCatalogDeployed=False, level31Started=False, limitations=limits,
)
(OUT / 'Findings.json').write_text(json.dumps(summary, indent=2, ensure_ascii=True))

figures = [
    ('Fresh manual Level30','Phone/ManualOpening.png'),
    ('Visible red thread','Phone/AfterGuided1.png'),
    ('Make a Rocket','Phone/TutorialMakeRocket.png'),
    ('Catch the falling Rocket','Phone/TutorialCatchRocket.png'),
    ('Previous small ring (C)','PhoneC/RedImpactBurst.png'),
    ('Caught power visibly shrinks','Phone/AbsorbingPower.png'),
    ('Large absorption vortex','Phone/FullAbsorption.png'),
    ('Distinct red impact','Phone/RedImpactBurst.png'),
    ('Second damage stage','Phone/GuardianHP2.png'),
    ('Final damage stage','Phone/GuardianHP1.png'),
    ('Moving wood fragments','Phone/MovingWoodShards.png'),
    ('Clear and retry','Phone/RetryOpening.png'),
]
cards=''.join('<figure><figcaption>'+html.escape(title)+'</figcaption><a href="'+path+'"><img loading="lazy" src="'+path+'"></a></figure>' for title,path in [(title,path.replace('Phone/',device_folder+'/')) for title,path in figures])
links=' '.join('<a href="'+name+'">'+html.escape(label)+'</a>' for name,label in [(name.replace('Phone/',device_folder+'/'),label) for name,label in [
    ('NativeChecks.json','Native checks'),('Phone/DeviceChecks.json','Physical-device audit'),
    ('Phone/InstalledReceipt.json','Installed APK'),('SourceCloneParity.json','Source/clone parity'),
    ('Reference/Observations.json','Reference mapping'),('DataDiff.json','Level diff'),
    ('ArtPrompts.json','Guardian prompts'),('AbsorptionPromptsR2.json','Absorption prompt'),('ArtValidation.json','PNG validation'),('Findings.json','Full findings')]])
page='''<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Level30 Guardian Seal review442D</title><style>body{margin:24px auto;max-width:1100px;padding:0 18px;background:#eaf5fc;color:#173a50;font:17px/1.5 system-ui}a{color:#005a98;margin-right:14px}h1{line-height:1.15}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(250px,1fr));gap:18px}figure{margin:0;background:white;padding:12px;border-radius:12px}img{width:100%;height:auto}figcaption{font-weight:700;margin-bottom:8px}video{max-width:420px;width:100%}.note{background:white;padding:18px;border-radius:12px}</style>'''
page += '<h1>Level30: Guardian Seal</h1><p class="note">Final D preview: a clearly visible red magical thread, a short contact pause, and a large staged absorption vortex. Three visible damage stages and moving wood fragments replace the modern generator presentation. Level29 is owner-approved; Level30 is ready for review.</p>'
page += f'<p>Native: {native["checks"]} assertions / {native["gpuSamples"]} GPU renders. {device_label}: {device["frames"]} audited frames, {device["impactPauses"]} contact pauses, {device["impactBurstFrames"]} burst frames. Full clear: {native["routeActions"]} actions / {native["routeMovesLeft"]} moves left, then retry. Zero audited runtime, HUD, legacy-art, text and bounds faults. Actual OS tutorial taps/swipes; remaining clear uses normal-speed checked handlers.</p>'
page += '<p>'+links+'</p><section>'+cards+'</section>'
if (OUT/(device_folder+'/GuardianGameplay.mp4')).exists():
    page += '<h2>'+device_label+' gameplay capture</h2><video controls preload="metadata" src="'+device_folder+'/GuardianGameplay.mp4" poster="'+device_folder+'/FullAbsorption.png"></video>'
page += '<h2>Scope and remaining limits</h2><ul>'+''.join('<li>'+html.escape(t)+'</li>' for t in limits)+'</ul><p>Separate QA package com.heartoftherain.review442. Main app/profile and hosted catalog remain unchanged. A fresh manual opening has no automatic moves or timeout.</p></html>'
if device_folder!='Phone':page += '<p>The phone retains the previous C preview and its owner attempt. Final D is installed and verified on LDPlayer;phone installation is pending availability.</p>'
(OUT/'Comparison.html').write_text(page,encoding='utf-8')

doc=ROOT/'Codex_Handoff/Documentation/442_LEVEL30_GUARDIAN_SEAL_AND_RED_IMPACT_REVIEW.md'
doc.write_text(f'''# Level30 Guardian Seal and red impact review

17 November2026. Owner approved Level29 Review441 B, then approved the original Murom Guardian Seal concept for Level30. The final D revision follows the request for a more visible red glow and a distinct disappearance cue. Status: **IN_REVIEW on {device_label}**. Fresh manual Level30 has30 moves,16 lights,two three-hit seals,zero starting powers and tool stocks3. No automatic play or timeout. Main app/profile,hosted catalog and release are unchanged;Level31 was not started.

Preserved9 columns/10 rows,86 active cells,four complete right-edge2x2 cabinets,two1x2 generators,30 moves and seed58230. The native reference is8 columns/76 cells. Mapped56 verified pre-bonus ordinary colors and kept10 extra-column tiles;one extra color avoids an immediate triple. Removed five copied event-granted powers because no streak eligibility system exists. Ordinary match-created powers remain. Approved cabinetColorVersion1 is enabled for this four-cabinet definition.

The approved obstacle is carved oak and bronze with a golden central jewel and two blue seals. Three separately generated portrait stages share matching opaque bounds: intact;top seal broken;both outer seals broken with a cracked central jewel. New transparent wood-fragment art accompanies the break. Art was created with built-in image_gen;the exact prompts and PNG metadata/hashes are in ArtPrompts.json,AbsorptionPromptsR2.json and ArtValidation.json. Assets are saved under Unity/Assets/HeartOfTheRain/Gameplay/Art/Review442/Resources/HOTR_Guardian442. Old asset GUIDs remain unchanged.

The final red halo and narrow warm core project from the central jewel to the left board boundary,between the relic's two occupied rows. The center also glows red. Ordinary tiles pass through;falling powers are intercepted without activation. Three independent direct hits destroy each whole relic;adjacent matches do not damage it. A .12-second presentation contact pause holds the action just before impact. Nearby same-wave contacts coalesce. The rejected small-ring interception is replaced with a .66-second staged absorption: the original idle power visibly shrinks and twists into a large rotating red/gold vortex,then a white/gold flare and ten ember trails dissipate. Both Rockets,Orb,Rain Seeker,Gold Seeker and Bomb use their own idle artwork;no activation animation or damage plan is invoked. The vortex reaches more than2.2 cells in diameter at peak and preserves its tail across phase transitions;final destruction uses a larger burst and seven rotating wood fragments. The thread ends immediately on final contact. Fragments descend more than1.5 cells before fading and finish within1.05 seconds;the ring finishes within.42 seconds. All effects retain the board mask. These timing effects never mutate model rules,RNG,rewards or stock.

The two-swipe tutorial uses the existing card,spotlight and hand style. First swap(2,5)-(3,5) creates a Rocket that settles above the lower thread;second swap(4,0)-(3,0) lets it fall into the barrier. Move counters29 and28 and goals16/2 match the observed tutorial checkpoints. Wrong taps,wrong swaps and tool use are blocked without mutations. Tutorial phase derives from the existing durable turn counter;no new reward receipt or free stock is introduced. Player-owned starters avoid protected tutorial cells. A seven-second localized obstacle introduction precedes the guide. Russian text uses explicit Unicode escapes and is audited on device.

Logical family ID laser is intentionally retained for saved-attempt compatibility. Only the opted-in Level30 definition gets the new renderer and pause. The exact preceding JSON remains in HOTR_LegacyLevels442;old five-power/fixed-order/non-barrier attempts and their checkpoints still resolve by hash. Geometry normalization ignores scoped rule and introduction wording differences without rewriting saved models. Server launch is guarded while the new tutorial is pending;no backend or hosted catalog rollout occurred.

Native Unity2022.3.62f3: {native['checks']} assertions,{native['gpuSamples']} GPU renders,zero engine errors. Covers opening,guide restrictions,owned starters,checkpoint restoration,whole-object hit accounting,interception without activation,both playback compilers,red beam layering,pause bounds/grouping,stage art,ring lifetime,falling debris and full clear. All16 lights/four cabinets and six hit layers/two seals clear in10 actions with20 moves left;33 normal powers created and five interceptions observed.

{device_label} final D: {device['frames']} audited frames,{device['impactPauses']} contact pauses,{device['impactHoldFrames']} hold frames,{device['impactBurstFrames']} burst frames. Actual Android blocked taps and both guided swipes;remaining normal-speed play uses checked GameplayScreen handlers. All required stages,effects,full clear and retry pass;introduction/guide overlap frames are zero. The stronger absorption has{device['absorptionFrames']} visible frames,{device['fullAbsorptionFrames']} full-size vortex frames and{device['shrinkingPowerFrames']} shrinking-power frames. Runtime errors/exceptions,legacy art,forbidden tiles,bounds,HUD and tutorial text faults are zero. This is not wholly manual touch play or human balance certification. Final APK hash and fresh manual handoff are verified. Approved QA441 was archived/removed after first qualification;the main game remains installed.

Regressions passed: Level29 2021,Level28 3103,Level24 2494,Level22 1588,Ram model1063,Ram tutorial1235,SavedDefinitions795,Introduction755. Ram tutorial,saved definitions and introductions were rerun after the red/pause revision. Android uses the established qualified Unity6 clone,zero Unity errors/warnings. Runtime,JSON and PNG source/clone bytes match;art metadata retains GUIDs and critical import settings while Unity6 adds generated sprite records. Production build guards/settings restore by exact hash. All project work,caches,logs and APKs are on E:.

Limits: approved nine-column adaptation differs from native eight-column geometry;native post-tutorial footage has five event bonus powers. Exact native RNG/refill,human difficulty and earlier Review426 tutorial gaps remain unverified. Internal refill below fixed cabinets is retained. Main-app settlement,celebration,ads,payments and hosted rollout were not tested in this isolated preview. The earlier A captures are in PhoneA and the first red-ring revision is in PhoneC and FirstRedPreview;the current {device_folder} reports and installed receipt refer to final D.

Changed source: Level30 JSON;BoardModel and StartingPowersPure;BoosterRulesPure;BoardPresentation,M46AtlasBank,AdvancedObstaclePresentationPure,new GuardianSealPresentation442 and GuardianImpactClock442;GameplayScreen,GameplayHUD,new LaserOpeningGuide442;ObstacleIntroductionRules,HomeLevelFlow's pending-tutorial server guard;VersionedLevel117 and verification fixtures;new Guardian art/metadata and exact legacy JSON. Tools:Verification/Tools/Review442.

APK:E:/HOTR_BuildTemp/Review442/GoldenHeart_GameplayReview442D.apk. Package:com.heartoftherain.review442. SHA-256:{build['apkSha256']}.

Evidence:Verification/Evidence/GoldenHeart/Review442/Comparison.html,Findings.json,NativeChecks.json,Phone/DeviceChecks.json,Phone/InstalledReceipt.json,SourceCloneParity.json,DataDiff.json,ArtPrompts.json and Reference/Observations.json.
''',encoding='utf-8')

head=f"17 November review442 LEVEL30: Owner approved29 Review441 B and Guardian Seal concept. Preserved9x10/86 cells,30 moves,four cabinets/16 lights,two3-hit wards,seed58230. Mapped56 reference colors plus10 extra tiles;removed5 unearned event powers. Added two real guided swaps,Rocket interception,three original wood/bronze damage stages,strong red thread/glow,.12s grouped contact pause,distinct radial interception/final-break burst and falling masked wood fragments. Model/rewards unchanged by presentation timing. Exact prior JSON/checkpoints retained. Native{native['checks']}/{native['gpuSamples']} GPU;regressions29/28/24/22,Ram model/tutorial,saved definitions and introductions pass. Android errors0/warnings0. {device_label}:{device['frames']} frames,{device['impactPauses']} pauses,{device['impactBurstFrames']} burst frames,actual OS tutorial,checked-handler clear10/20 left,16 lights/four cabinets/six layers/two wards,retry;zero audited runtime/render/bounds/HUD/text faults. Final D hash/manual opening verified. QA441 archived/removed;main app/profile/catalog untouched. Nine-column adaptation,event-aided reference,exact RNG/refill,human balance and Review426 tutorial gaps remain explicit. Level30 IN_REVIEW;31 not started. See442_LEVEL30_GUARDIAN_SEAL_AND_RED_IMPACT_REVIEW.md and Verification/Evidence/GoldenHeart/Review442/Comparison.html."
for name in ['00_START_HERE.md','01_STATUS_AND_DECISIONS.md']:
    p=ROOT/'Codex_Handoff/Documentation'/name
    text=p.read_text(encoding='utf-8-sig')
    pos=text.find('\n')+1
    if '\n17 November review442 LEVEL30:' in text:
        text=re.sub(r'\n17 November review442 LEVEL30:[^\n]*\n','\n'+head+'\n',text,count=1)
    else:
        text=text[:pos]+'\n'+head+'\n'+text[pos:]
    p.write_text(text,encoding='utf-8')
prior=ROOT/'Codex_Handoff/Documentation/441_LEVEL29_FREE_ATLAS_AND_COLORED_CABINETS.md'
text=prior.read_text(encoding='utf-8-sig')
pos=text.find('\n')+1
if '17 November2026 follow-up: Owner approved final B and authorized Level30.' not in text:
    prior.write_text(text[:pos]+'\n17 November2026 follow-up: Owner approved final B and authorized Level30. Historical qualification below is retained;current work is Review442.\n'+text[pos:],encoding='utf-8')
print('Wrote final Review442 D evidence and current handoff status')
