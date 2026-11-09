"""Build the isolated, release-signed sandbox v292 without logging signing material."""
import importlib.util
import json
import os
from pathlib import Path
import re
import subprocess

ROOT = Path(__file__).resolve().parents[3]
GAME = ROOT / '.verification-cache/OfflineEvents229/Game'
EVIDENCE = ROOT / 'Verification/Evidence/ShopButtons235/Build292'
CONFIG = ROOT / '.verification-cache/OfflineEvents229/Release292.json'
APK = ROOT / 'Unity/Builds/FontOptionF/HeartOfTheRain_DirectSandbox292.apk'
EDITOR = Path(r'E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe')
CUSTODY = Path(os.environ['LOCALAPPDATA']) / 'HeartOfTheRain/ReleaseSigning/RuStore'
SIGNER = '7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d'


def signing_module():
    source = ROOT / 'Release/Signing/manage_release_signing.py'
    spec = importlib.util.spec_from_file_location('hotr_signing292', source)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def scrub(password):
    marker = password.encode('ascii')
    replaced = 0
    suffixes = {'.gradle', '.properties', '.json', '.txt', '.log', '.yaml', '.yml',
                '.xml', '.bat', '.cmd', '.rsp', '.cs', '.java', '.kt', '.asset'}
    for base in (GAME / 'Library', GAME / 'Temp', GAME / 'ProjectSettings', EVIDENCE):
        if not base.exists():
            continue
        for path in base.rglob('*'):
            if path.is_file() and path.suffix.lower() in suffixes:
                data = path.read_bytes()
                if marker in data:
                    path.write_bytes(data.replace(marker, b'<private-signing-password-removed>'))
                    replaced += 1
    return replaced


def main():
    if not GAME.is_dir() or not EDITOR.is_file() or APK.exists():
        raise RuntimeError('IsolatedSandboxInputsRequired')
    for relative in ('App/Shop/Runtime/ShopLayout.cs',
                     'App/Shop/Runtime/ShopPage.cs',
                     'App/Advertising/Runtime/RewardedAdsLayout85.cs',
                     'App/ShopCheckout86/Runtime/ShopCheckoutUi86.cs'):
        source = ROOT / 'Unity/Assets/HeartOfTheRain' / relative
        target = GAME / 'Assets/HeartOfTheRain' / relative
        if not source.is_file() or not target.is_file() or not target.with_suffix(target.suffix + '.meta').is_file():
            raise RuntimeError('ShopSourceOrGuidMissing:' + relative)
        target.write_bytes(source.read_bytes())
    relative = 'App/Shop/Runtime/ShopButtonSkin.cs'
    source = ROOT / 'Unity/Assets/HeartOfTheRain' / relative
    target = GAME / 'Assets/HeartOfTheRain' / relative
    if not source.is_file() or not source.with_suffix(source.suffix + '.meta').is_file() or target.exists():
        raise RuntimeError('ShopSkinSourceOrTargetUnexpected')
    target.write_bytes(source.read_bytes())
    target.with_suffix(target.suffix + '.meta').write_bytes(source.with_suffix(source.suffix + '.meta').read_bytes())
    original = json.loads(Path(r'C:\HOTR_Direct140\DirectSandbox04\Release281.json').read_text('utf-8-sig'))
    if original['environment'] != 'sandbox' or original['versionCode'] != 281:
        raise RuntimeError('PinnedSandboxConfigRequired')
    original['versionCode'] = 292
    CONFIG.write_text(json.dumps(original, indent=2) + '\n', encoding='utf-8')
    source_rsp = Path(r'C:\HOTR_Direct140\DirectSandbox04\Game\Assets\csc.rsp')
    (GAME / 'Assets/csc.rsp').write_bytes(source_rsp.read_bytes())
    signing = signing_module()
    password = signing.local_password(CUSTODY)
    if signing.verify(CUSTODY, EDITOR.parent / 'Data/PlaybackEngines/AndroidPlayer/OpenJDK', password)['sha256'] != SIGNER:
        raise RuntimeError('ReleaseSignerMismatch')
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    APK.parent.mkdir(parents=True, exist_ok=True)
    env = {key: value for key, value in os.environ.items()
           if not key.upper().startswith('HOTR_') and not re.search(r'KEYSTORE|KEYALIAS|STOREPASS|KEYPASS', key, re.I)}
    env.update(GRADLE_USER_HOME=r'E:\HOTR_FontGradleCache', HOTR_BUILD_CHANNEL='direct_sandbox',
               HOTR_RUSTORE_RELEASE_CONFIG=str(CONFIG), HOTR_DIRECT137_APK=str(APK),
               HOTR_DIRECT137_OUT=str(EVIDENCE), HOTR_DIRECT137_VERSION='0.9.292',
               HOTR_RELEASE_SIGNING_PASSWORD=password,
               HOTR_RELEASE_KEYSTORE=str(CUSTODY / signing.KEYSTORE))
    try:
        result = subprocess.run([str(EDITOR), '-batchmode', '-nographics', '-projectPath', str(GAME),
                                 '-buildTarget', 'Android', '-executeMethod',
                                 'HeartOfTheRain.App.RuStore.Editor.DirectSandboxBuild137.Run',
                                 '-logFile', str(EVIDENCE / 'Unity6Signed292.log')],
                                cwd=GAME, env=env, stdin=subprocess.DEVNULL,
                                timeout=5400, creationflags=subprocess.CREATE_NO_WINDOW)
    finally:
        env.pop('HOTR_RELEASE_SIGNING_PASSWORD', None)
        scrubbed = scrub(password)
        del password
    receipt = EVIDENCE / 'Native.json'
    report = json.loads(receipt.read_text('utf-8')) if receipt.exists() else {'status': 'NO_RECEIPT'}
    print(json.dumps({'exit': result.returncode, 'status': report.get('status'),
                      'errors': report.get('errors'), 'warnings': report.get('warnings'),
                      'secretFilesScrubbed': scrubbed}))
    if result.returncode or report.get('status') != 'PASS_DIRECT_SANDBOX137':
        raise RuntimeError('SignedSandboxBuildFailed')


if __name__ == '__main__':
    main()


