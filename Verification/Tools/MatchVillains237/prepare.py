"""Create an isolated ordinary-play reference installation; never copy saves."""
from pathlib import Path
import datetime
import hashlib
import json
import subprocess
import sys
import time

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from hotr_ldplayer import find_ldconsole

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Verification/Evidence/MatchVillains237/Setup'
CACHE = ROOT / '.verification-cache/MatchVillains237/Apks'
ADB = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe'
CONSOLE = str(find_ldconsole())
PACKAGE = 'com.goodjobgames.matchvillains'
NAME = 'MV_Research237'

def run(args, timeout=180):
    return subprocess.run(args, capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=timeout, check=True).stdout.strip()

def log(action, **fields):
    OUT.mkdir(parents=True, exist_ok=True)
    item = dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(), action=action, **fields)
    with (OUT / 'Preparation.jsonl').open('a', encoding='utf-8') as f:
        f.write(json.dumps(item) + '\n')
    print(json.dumps(item), flush=True)

def rows():
    return [line.split(',') for line in run([CONSOLE, 'list2']).splitlines() if line.strip()]

def main():
    CACHE.mkdir(parents=True, exist_ok=True)
    source = [ADB, '-s', 'emulator-5554']
    paths = run(source + ['shell', 'pm', 'path', PACKAGE]).splitlines()
    assert paths and all(p.startswith('package:/data/app/') and p.endswith('.apk') for p in paths)
    apks = []
    for item in paths:
        remote = item.removeprefix('package:')
        dest = CACHE / Path(remote).name
        log('pull_public_install_package', file=dest.name, source='existing LDPlayer index 0; no user data')
        run(source + ['pull', remote, str(dest)])
        apks.append(dest)
        log('public_package_received', file=dest.name, bytes=dest.stat().st_size, sha256=hashlib.file_digest(dest.open('rb'), 'sha256').hexdigest())
    targets = [r for r in rows() if r[1] == NAME]
    if not targets:
        log('create_research_emulator', name=NAME)
        created = subprocess.run([CONSOLE, 'add', '--name', NAME], capture_output=True, timeout=180)
        log('create_command_result', exitCode=created.returncode, output=created.stdout.decode('utf-8', 'replace')[:400])
        targets = [r for r in rows() if r[1] == NAME]
    assert len(targets) == 1 and int(targets[0][0]) >= 2
    index = int(targets[0][0])
    serial = f'emulator-{5554 + 2 * index}'
    if targets[0][4] != '1':
        log('set_research_display', index=index, resolution='900,1600,320')
        changed = subprocess.run([CONSOLE, 'modify', '--index', str(index), '--resolution', '900,1600,320', '--memory', '4096'], capture_output=True, timeout=30)
        log('display_command_result', exitCode=changed.returncode)
    log('launch_research_emulator', index=index, name=NAME, serial=serial)
    proc = subprocess.Popen([CONSOLE, 'launch', '--index', str(index)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=subprocess.CREATE_NO_WINDOW)
    proc.wait(timeout=45)
    a = [ADB, '-s', serial]
    for _ in range(90):
        time.sleep(2)
        try:
            if run(a + ['shell', 'getprop', 'sys.boot_completed'], timeout=6) == '1':
                break
        except (subprocess.SubprocessError, OSError):
            pass
    else:
        raise RuntimeError('Research emulator did not boot')
    direct = run(a + ['shell', 'cat', '/proc/sys/kernel/random/boot_id'])
    bound = run([CONSOLE, 'adb', '--index', str(index), '--command', 'shell cat /proc/sys/kernel/random/boot_id'])
    assert direct and direct in bound
    assert run(a + ['shell', 'pm', 'list', 'packages', PACKAGE]) == '', 'Fresh target already has reference app; inspect before proceeding'
    log('install_public_package_splits', index=index, serial=serial, files=[p.name for p in apks])
    result = run(a + ['install-multiple', *map(str, apks)], timeout=240)
    assert 'Success' in result
    metadata = run(a + ['shell', 'dumpsys', 'package', PACKAGE])
    summary = [s.strip() for s in metadata.splitlines() if any(k in s for k in ['versionName=', 'versionCode=', 'firstInstallTime='])]
    receipt = dict(index=index, serial=serial, name=NAME, package=PACKAGE, version=summary, freshInstall=True, saveDataCopied=False, binding='direct ADB boot id equals index-scoped ldconsole boot id')
    (OUT / 'Target.json').write_text(json.dumps(receipt, indent=2), encoding='utf-8')
    log('fresh_install_complete', **receipt)

if __name__ == '__main__':
    main()
