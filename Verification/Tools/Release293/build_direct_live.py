"""Build the isolated direct-live RuStore candidate without exposing signing data."""
import importlib.util
import json
import os
from pathlib import Path
import re
import subprocess

ROOT = Path(__file__).resolve().parents[3]
GAME = ROOT / '.verification-cache/Live293/Game'
VERSION = 296
EVIDENCE = ROOT / f'Verification/Evidence/Release{VERSION}'
CONFIG = ROOT / f'.verification-cache/Live293/Release{VERSION}.json'
APK = ROOT / f'Release/RuStore/Builds/HeartOfTheRain_DirectLive{VERSION}.apk'
EDITOR = Path(r'E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Unity.exe')
CUSTODY = Path(os.environ['LOCALAPPDATA']) / 'HeartOfTheRain/ReleaseSigning/RuStore'
SIGNER = '7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d'
CODE = (
    'App/RuStore/Editor/DirectSandboxBuild137.cs',
    'App/AccountDesign/AccountModal.cs',
    'App/ServerAccount/Runtime/ProviderAccountUI89.cs',
    'App/ServerAccount/Runtime/VkSigninUI102.cs',
    'App/ServerAccount/Runtime/ServerAccountProviders89.cs',
    'App/ServerAccount/Runtime/ServerAccountModal83.cs',
    'App/ShopCheckout86/Runtime/ShopCheckoutUi86.cs',
    'App/RuStore/Editor/DirectPurchase132Verification.cs',
)


def signing_module():
    source = ROOT / 'Release/Signing/manage_release_signing.py'
    spec = importlib.util.spec_from_file_location('hotr_signing293', source)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def scrub(password):
    marker = password.encode('ascii')
    replaced = 0
    suffixes = {'.gradle', '.properties', '.json', '.txt', '.log', '.yaml',
                '.yml', '.xml', '.bat', '.cmd', '.rsp', '.cs', '.java', '.kt', '.asset'}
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


def prepare():
    if not GAME.is_dir() or not EDITOR.is_file() or APK.exists():
        raise RuntimeError('FreshIsolatedLiveInputsRequired')
    for relative in CODE:
        source = ROOT / 'Unity/Assets/HeartOfTheRain' / relative
        target = GAME / 'Assets/HeartOfTheRain' / relative
        if not source.is_file() or not target.is_file() or not target.with_suffix(target.suffix + '.meta').is_file():
            raise RuntimeError('SourceOrGuidMissing:' + relative)
        target.write_bytes(source.read_bytes())
    source = json.loads((ROOT / '.verification-cache/OfflineEvents229/Release292.json').read_text('utf-8'))
    keys = ('schemaVersion', 'packageName', 'consoleApplicationId', 'paymentReturnScheme',
            'backendOrigin', 'privacyPolicyUrl', 'supportUrl', 'termsUrl',
            'minimumApiLevel', 'targetApiLevel', 'signingCertificateSha256',
            'verificationMode')
    if source['environment'] != 'sandbox' or source['versionCode'] != 292:
        raise RuntimeError('PinnedSourceConfigRequired')
    release = {key: source[key] for key in keys}
    release.update(environment='production', versionCode=VERSION)
    CONFIG.parent.mkdir(parents=True, exist_ok=True)
    CONFIG.write_text(json.dumps(release, indent=2) + '\n', encoding='utf-8')
    flags = (GAME / 'Assets/csc.rsp').read_text('ascii')
    if flags.count('HOTR_DIRECT_SANDBOX132') == 1:
        flags = flags.replace('HOTR_DIRECT_SANDBOX132', 'HOTR_DIRECT_LIVE293;HOTR_HIDE_VK293')
    elif flags.count('HOTR_DIRECT_LIVE293;HOTR_HIDE_VK293') != 1:
        raise RuntimeError('DirectLiveSourceDefinesRequired')
    (GAME / 'Assets/csc.rsp').write_text(flags, encoding='ascii')
    settings = GAME / 'ProjectSettings/ProjectSettings.asset'
    settings_text = settings.read_text('utf-8')
    android_line = re.search(r'(?m)^  scriptingDefineSymbols:\r?\n    Android: ([^\r\n]+)$', settings_text)
    if not android_line:
        raise RuntimeError('AndroidPlayerDefinesMissing')
    defines = android_line.group(1).split(';')
    if 'HOTR_DIRECT_SANDBOX132' in defines:
        defines.remove('HOTR_DIRECT_SANDBOX132')
    for flag in ('HOTR_DIRECT_LIVE293', 'HOTR_HIDE_VK293'):
        if flag not in defines:
            defines.append(flag)
    if 'HOTR_DIRECT_PAY132' not in defines:
        raise RuntimeError('DirectWalletDefineMissing')
    settings.write_text(settings_text[:android_line.start(1)] + ';'.join(defines) + settings_text[android_line.end(1):], 'utf-8')
    ads = json.loads((GAME / 'Assets/HeartOfTheRain/Resources/HOTR_Advertising/Configuration.json').read_text('utf-8'))
    if not ads['enabled'] or ads['rewardedUnitId'] != 'R-M-20291714-1' or ads['interstitialUnitId'] != 'R-M-20291714-2':
        raise RuntimeError('CommercialAdsRequired')
    return release


def main():
    release = prepare()
    signing = signing_module()
    password = signing.local_password(CUSTODY)
    if signing.verify(CUSTODY, EDITOR.parent / 'Data/PlaybackEngines/AndroidPlayer/OpenJDK', password)['sha256'] != SIGNER:
        raise RuntimeError('ReleaseSignerMismatch')
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    APK.parent.mkdir(parents=True, exist_ok=True)
    env = {key: value for key, value in os.environ.items()
           if not key.upper().startswith('HOTR_') and not re.search(r'KEYSTORE|KEYALIAS|STOREPASS|KEYPASS', key, re.I)}
    env.update(GRADLE_USER_HOME=r'E:\HOTR_FontGradleCache', HOTR_BUILD_CHANNEL='direct_live',
               HOTR_RUSTORE_RELEASE_CONFIG=str(CONFIG), HOTR_DIRECT137_APK=str(APK),
               HOTR_DIRECT137_OUT=str(EVIDENCE), HOTR_DIRECT137_VERSION='1.0.0',
               HOTR_RELEASE_SIGNING_PASSWORD=password,
               HOTR_RELEASE_KEYSTORE=str(CUSTODY / signing.KEYSTORE),
               HOTR_VK_ID_ANDROID_ENABLED='0')
    try:
        result = subprocess.run([str(EDITOR), '-batchmode', '-nographics', '-projectPath', str(GAME),
                                 '-buildTarget', 'Android', '-executeMethod',
                                 'HeartOfTheRain.App.RuStore.Editor.DirectSandboxBuild137.Run',
                                 '-logFile', str(EVIDENCE / f'Unity6Signed{VERSION}.log')],
                                cwd=GAME, env=env, stdin=subprocess.DEVNULL,
                                timeout=5400, creationflags=subprocess.CREATE_NO_WINDOW)
    finally:
        env.pop('HOTR_RELEASE_SIGNING_PASSWORD', None)
        scrubbed = scrub(password)
        del password
    receipt = EVIDENCE / 'Native.json'
    report = json.loads(receipt.read_text('utf-8')) if receipt.exists() else {'status': 'NO_RECEIPT'}
    print(json.dumps({'exit': result.returncode, 'status': report.get('status'),
                      'versionCode': release['versionCode'], 'errors': report.get('errors'),
                      'warnings': report.get('warnings'), 'secretFilesScrubbed': scrubbed}))
    if result.returncode or report.get('status') != 'PASS_DIRECT_LIVE293':
        raise RuntimeError('SignedLiveBuildFailed')


if __name__ == '__main__':
    main()
