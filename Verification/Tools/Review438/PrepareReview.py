"""Resume only the deferred Level 27 changes atop approved Level 26."""
from pathlib import Path
import hashlib
import json
import shutil
import uuid

ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / 'Unity/Assets/HeartOfTheRain'
DRAFT = Path('E:/HOTR_BuildTemp/Review436/DeferredSource/Unity/Assets/HeartOfTheRain')
WORK = Path('E:/HOTR_BuildTemp/Review438')
TOOLS = ROOT / 'Verification/Tools/Review438'
OUT = ROOT / 'Verification/Evidence/GoldenHeart/Review438'

def read(path):
    return path.read_text(encoding='utf-8-sig')

def write(path, text):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding='utf-8', newline='\n')

def replace_once(text, before, after):
    assert text.count(before) == 1, before
    return text.replace(before, after, 1)

def meta(path, folder=False):
    target = Path(str(path) + '.meta')
    assert not target.exists(), target
    write(target, 'fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\n' +
          ('folderAsset: yes\nDefaultImporter:\n' if folder else 'DefaultImporter:\n') +
          '  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')

assert not (WORK / 'SourceBaseline/Receipt.json').exists(), 'Preparation already ran'
baseline = []
for relative in ['M46/Runtime/BoardModel.cs', 'M47/Runtime/ConnectedGrassBed413.cs',
                 'App/Profile/Runtime/VersionedLevel117.cs',
                 'Verification/Editor/VersionedLevel117Verification.cs',
                 'M47/Data/Levels/C01_L026.json', 'M47/Data/Levels/C01_L027.json',
                 'M47/Runtime/EmeraldColumnVisual417.cs']:
    src = ASSETS / relative
    dst = WORK / 'SourceBaseline' / relative
    dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(src, dst)
    baseline.append({'path': relative, 'sha256': hashlib.sha256(src.read_bytes()).hexdigest()})
write(WORK / 'SourceBaseline/Receipt.json', json.dumps(baseline, indent=2))

# Keep the exact prior JSON and give only new resources new GUIDs.
legacy = ASSETS / 'Resources/HOTR_LegacyLevels438'
legacy.mkdir(parents=True)
meta(legacy, True)
shutil.copy2(ASSETS / 'M47/Data/Levels/C01_L027.json', legacy / 'C01_L027.json')
meta(legacy / 'C01_L027.json')
level = json.loads(read(DRAFT / 'M47/Data/Levels/C01_L027.json'))
level['revision'] = level['revision'].replace('Review436', 'Review438')
write(ASSETS / 'M47/Data/Levels/C01_L027.json', json.dumps(level, ensure_ascii=False, indent=2) + '\n')

p = ASSETS / 'M46/Runtime/BoardModel.cs'
write(p, replace_once(read(p), 'level.globalLevel==19||level.globalLevel==24)',
                      'level.globalLevel==19||level.globalLevel==24||level.globalLevel==27)'))
p = ASSETS / 'M47/Runtime/ConnectedGrassBed413.cs'
write(p, replace_once(read(p), 'level.globalLevel==18||level.globalLevel==20',
                      'level.globalLevel==18||level.globalLevel==27&&level.ghostReleaseLimitPerTurn==-1||level.globalLevel==20'))
p = ASSETS / 'App/Profile/Runtime/VersionedLevel117.cs'
s = replace_once(read(p), 'number==26?"HOTR_LegacyLevels437/C01_L026":null',
                 'number==26?"HOTR_LegacyLevels437/C01_L026":number==27?"HOTR_LegacyLevels438/C01_L027":null')
s = replace_once(s, 'if(a.globalLevel==26&&b.globalLevel==26)a.tileSeed=b.tileSeed=0;',
                 'if(a.globalLevel==26&&b.globalLevel==26)a.tileSeed=b.tileSeed=0;\n'
                 '            if(a.globalLevel==27&&b.globalLevel==27){a.tileSeed=b.tileSeed=0;a.movesProposal=b.movesProposal=0;a.ghostReleaseLimitPerTurn=b.ghostReleaseLimitPerTurn=0;}')
write(p, s)
p = ASSETS / 'Verification/Editor/VersionedLevel117Verification.cs'
s = replace_once(read(p), 'new27.movesProposal==21&&', 'new27.movesProposal==16&&new27.ghostReleaseLimitPerTurn==-1&&')
draft = read(DRAFT / 'Verification/Editor/VersionedLevel117Verification.cs')
extra = draft[draft.index('                var prior436='):draft.index('                var prior28=')].replace('436', '438')
s = replace_once(s, '                var prior28=', extra + '                var prior28=')
write(p, s)

for name in ['LevelTwentySeven436Verification.cs', 'Level27Probe436Verification.cs']:
    dst = ASSETS / 'Verification/Editor' / name.replace('436', '438')
    write(dst, read(DRAFT / 'Verification/Editor' / name).replace('436', '438'))
    meta(dst)

for src in (ROOT / 'Verification/Tools/Review436').iterdir():
    if src.suffix in ['.ps1', '.cs']:
        write(TOOLS / src.name.replace('436', '438'), read(src).replace('436', '438'))

# The known-good fresh-report gate prevents a stale PASS after compilation failure.
s = read(ROOT / 'Verification/Tools/Review437/RunNative.ps1').replace('437', '438').replace('TwentySix', 'TwentySeven')
write(TOOLS / 'RunNative.ps1', s)
p = TOOLS / 'BuildDeviceReview.ps1'
s = replace_once(read(p), "'Resources\\HOTR_LegacyLevels438',", "'Resources\\HOTR_LegacyLevels437','Resources\\HOTR_LegacyLevels438',")
write(p, s)

# Cleanup now targets the approved Level 26 QA, preserving both the main app and 27.
p = TOOLS / 'CleanupPriorQA.ps1'
write(p, read(p).replace('435', '437'))
p = TOOLS / 'CollectDevice.ps1'
s = read(p).replace("firstInput='Actual Android OS ordinary opening swipe'", "firstInput=('Actual Android OS ordinary opening '+$r.firstKind)")
write(p, s)

host = ASSETS / 'Verification/Editor/Level27Device438CompileCheck.cs'
write(host, read(TOOLS / 'FourTileDeviceReview438.cs'))
meta(host)

OUT.mkdir(parents=True, exist_ok=True)
shutil.copytree(ROOT / 'Verification/Evidence/GoldenHeart/Review436/Reference', OUT / 'Reference')
for name in ['AutoMode.txt', 'ManualMode.txt', 'SelectedSeed.json', 'OpeningColorReview.json']:
    shutil.copy2(ROOT / 'Verification/Evidence/GoldenHeart/Review436' / name, OUT / name)

# Hash checks ensure the Level 26 corrections survive the resumed 27 patch.
for relative in ['M47/Data/Levels/C01_L026.json', 'M47/Runtime/EmeraldColumnVisual417.cs']:
    assert (ASSETS / relative).read_bytes() == (WORK / 'SourceBaseline' / relative).read_bytes()
assert 'number==26?"HOTR_LegacyLevels437/C01_L026"' in read(ASSETS / 'App/Profile/Runtime/VersionedLevel117.cs')
assert 'var prior437=' in read(ASSETS / 'Verification/Editor/VersionedLevel117Verification.cs')
write(OUT / 'ResumeReceipt.json', json.dumps({
    'status': 'LEVEL27_RESUMED_ON_APPROVED26',
    'deferredDraft': str(DRAFT), 'level26DataAndRendererByteIdentical': True,
    'level26PriorDefinitionAndRecoveryTestsRetained': True,
    'level27OldDefinitionByteIdentical': (legacy / 'C01_L027.json').read_bytes() == (WORK / 'SourceBaseline/M47/Data/Levels/C01_L027.json').read_bytes(),
    'mainInstalledGameTouched': False
}, indent=2))
print('Prepared Level 27 Review438 atop approved Level 26; prior27 retained exactly.')
