"""Review 291: copy the device-accepted APK size steps 1 to 5 from the measurement clone into the release snapshot.

Usage: sync_release_snapshot.py [--apply | --restore]   (default: dry run)
Files: the seven Profile design-kit metas and ProfileAssets.cs (step 1), the 28 gameplay sprite metas (step 2),
the eight clarity-registered artwork metas, UIClarityRegistry.json and UIClarityGuard.cs (step 3), the 19 Home and
PreLevel art metas, AndroidArtCompression.cs/.json with metas (new files) and the two patched import policies (step 4), the three Profile banner metas (step 5).
The clone (E:\\HOTR_BuildTemp\\Review291\\Game) is the release snapshot plus exactly these files and the
measurement version; it produced builds 315-317 and, after a fresh clone of the snapshot on 12 November, 318 and 319. That clone was deleted after the
step 5 sync (owner-approved); --apply and the dry run need a fresh clone, --restore needs only the backup.
Originals were kept in .verification-cache/Live293/Backup_v313_Review291 for --restore; that backup was deleted in the
12 November storage cleanup (owner-approved), so --restore now stops. Files that step 4 adds are deleted on --restore.
After --apply the snapshot is compared with the clone over Assets, Packages and ProjectSettings: the only
expected difference is ProjectSettings.asset (version 313 versus the measurement version).
"""
import hashlib, json, shutil, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
SNAP = ROOT / '.verification-cache/Live293/Game'
CLONE = Path(r'E:\HOTR_BuildTemp\Review291\Game')
BACKUP = ROOT / '.verification-cache/Live293/Backup_v313_Review291'
PROFILE = 'Assets/HeartOfTheRain/App/Profile/Art/DesignKitR1/'
FILES = [PROFILE + n + '.png.meta' for n in ('Frame_Rainkeeper_R1', 'Frame_Lantern_R1', 'Frame_Garden_R1', 'Stat_Level_R1', 'Stat_Chapter_R1', 'Stat_Stars_R1', 'Stat_Progress_R1')]
FILES.append('Assets/HeartOfTheRain/App/Profile/Runtime/ProfileAssets.cs')
G2 = json.loads((ROOT / 'Verification/Evidence/Review291/Step1_G2.json').read_text(encoding='utf-8-sig'))
FILES += [r['path'] + '.meta' for r in G2 if '/Profile/' not in r['path']]
CLARITY = 'Assets/HeartOfTheRain/App/UIClarity/Editor/'
FILES += ['Assets/HeartOfTheRain/App/' + n + '.png.meta' for n in (
    'NoMovesDesign/Art/SP_CoinPouch', 'DailyGiftDesign/Art/DG_Gift_Chest', 'WellworksDesign/Art/Reward_Golden_Seeker',
    'GameplayLoadingDesign/Art/Rainbow_Orb_Original', 'AccountDesign/Art/Close', 'NoMovesDesign/Art/LifeLostHeart',
    'DailyGiftDesign/Art/Reward_Hammer', 'GameplayLoadingDesign/Art/Rain_Seeker_Original')]
FILES += [CLARITY + 'UIClarityRegistry.json', CLARITY + 'UIClarityGuard.cs']
import json as _json
FILES += [e['path'] + '.meta' for e in _json.loads((ROOT / 'Unity' / CLARITY / 'AndroidArtCompression.json').read_text(encoding='utf-8'))['entries']]
NEW = [CLARITY + 'AndroidArtCompression.cs', CLARITY + 'AndroidArtCompression.cs.meta', CLARITY + 'AndroidArtCompression.json', CLARITY + 'AndroidArtCompression.json.meta']
FILES += NEW + ['Assets/HeartOfTheRain/App/Home/Editor/HomeArtImportPolicy.cs', 'Assets/HeartOfTheRain/App/PreLevel/Editor/PreLevelReview.cs']
FILES += [PROFILE + n + '.png.meta' for n in ('Banner_Village_R3', 'Banner_Twilight_R3', 'Banner_Lantern_R3')]
assert len(FILES) == 74, len(FILES)


def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest() if p.exists() else None


def tree(root):
    out = {}
    for top in ('Assets', 'Packages', 'ProjectSettings'):
        for p in (root / top).rglob('*'):
            if p.is_file():
                out[p.relative_to(root).as_posix()] = p
    return out


mode = '--apply' if '--apply' in sys.argv else '--restore' if '--restore' in sys.argv else 'dry'
rows = []
if mode == '--restore':
    # The backup was deleted in the 12 November storage cleanup (owner-approved); --restore is no longer available.
    if not BACKUP.is_dir():
        sys.exit('Backup_v313_Review291 was deleted on 12 November; --restore is no longer available')
    for f in FILES:
        if f in NEW:
            (SNAP / f).unlink(missing_ok=True); rows.append({'file': f, 'removed': True}); continue
        shutil.copy2(BACKUP / f, SNAP / f); rows.append({'file': f, 'restored': True})
else:
    for f in FILES:
        same = digest(SNAP / f) == digest(CLONE / f)
        rows.append({'file': f, 'alreadySynced': same})
        if mode == '--apply' and not same:
            dst = BACKUP / f; dst.parent.mkdir(parents=True, exist_ok=True)
            if not dst.exists() and f not in NEW:
                shutil.copy2(SNAP / f, dst)
            shutil.copy2(CLONE / f, SNAP / f)
result = {'mode': mode, 'files': len(FILES), 'rows': rows}
if mode == '--apply':
    a, b = tree(SNAP), tree(CLONE)
    only_snap = sorted(set(a) - set(b)); only_clone = sorted(set(b) - set(a))
    differ = sorted(k for k in set(a) & set(b) if a[k].stat().st_size != b[k].stat().st_size or digest(a[k]) != digest(b[k]))
    result.update({'comparedFiles': len(set(a) & set(b)), 'onlyInSnapshot': only_snap, 'onlyInClone': only_clone, 'differing': differ})
    result['status'] = 'PASS' if not only_snap and not only_clone and differ == ['ProjectSettings/ProjectSettings.asset'] else 'CHECK'
out = ROOT / 'Verification/Evidence/Review291' / ('ReleaseSync.json' if mode == '--apply' else 'ReleaseSync_' + mode.strip('-') + '.json')
out.write_text(json.dumps(result, indent=1), encoding='utf-8')
print(mode, 'files', len(FILES), 'to copy', sum(1 for r in rows if not r.get('alreadySynced', True)),
      {k: (len(v) if isinstance(v, list) else v) for k, v in result.items() if k in ('comparedFiles', 'onlyInSnapshot', 'onlyInClone', 'differing', 'status')})
