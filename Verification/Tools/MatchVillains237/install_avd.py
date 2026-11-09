"""Install the unmodified public reference package on an explicitly named AVD."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Verification/Evidence/MatchVillains237/Setup'
ADB = 'E:/AndroidDev/Sdk/platform-tools/adb.exe'
PACKAGE = 'com.goodjobgames.matchvillains'

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--serial', required=True)
    parser.add_argument('--avd', required=True)
    args = parser.parse_args()
    assert args.serial.startswith('emulator-') and args.serial[9:].isdigit()
    a = [ADB, '-s', args.serial]
    def run(rest, timeout=40):
        result = subprocess.run(a + rest, capture_output=True, text=True, timeout=timeout)
        if result.returncode:
            raise RuntimeError(result.stderr.strip() or result.stdout.strip())
        return result.stdout.strip()
    names = [n for n in run(['emu', 'avd', 'name']).splitlines() if n and n != 'OK']
    assert names == [args.avd] and run(['shell', 'getprop', 'ro.kernel.qemu']) == '1'
    assert run(['shell', 'pm', 'list', 'packages', PACKAGE]) == '', 'Existing app/save requires inspection; no reinstall performed'
    apks = [ROOT / '.verification-cache/MatchVillains237/Apks' / n for n in ['base.apk', 'split_UnityDataAssetPack.apk', 'split_config.arm64_v8a.apk']]
    assert all(p.is_file() for p in apks)
    expected = {json.loads(line)['file']: json.loads(line)['sha256'] for line in (OUT / 'Preparation.jsonl').read_text(encoding='utf-8').splitlines() if json.loads(line).get('action') == 'public_package_received'}
    for p in apks:
        with p.open('rb') as f:
            assert hashlib.file_digest(f, 'sha256').hexdigest() == expected[p.name]
    def log(action, **fields):
        data = dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(), action=action, avd=args.avd, serial=args.serial, **fields)
        with (OUT / 'Preparation.jsonl').open('a', encoding='utf-8') as f:
            f.write(json.dumps(data) + '\n')
        print(json.dumps(data), flush=True)
    log('install_unmodified_public_package_on_AVD', files=[p.name for p in apks], saveDataCopied=False, installerSource='ADB sideload of existing public package; no installer identity override')
    output = run(['install-multiple', *map(str, apks)], timeout=240)
    assert 'Success' in output
    metadata = run(['shell', 'dumpsys', 'package', PACKAGE])
    receipt = dict(avd=args.avd, serial=args.serial, package=PACKAGE, version=[s.strip() for s in metadata.splitlines() if any(k in s for k in ['versionName=', 'versionCode=', 'firstInstallTime='])], saveDataCopied=False, freshInstall=True, distribution='unmodified existing public package installed via ADB')
    (OUT / ('Target_' + args.avd + '.json')).write_text(json.dumps(receipt, indent=2), encoding='utf-8')
    log('AVD_install_complete', version=receipt['version'])

if __name__ == '__main__':
    main()
