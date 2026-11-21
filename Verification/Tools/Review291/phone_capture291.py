"""Capture the same screens before and after installing a build, for pixel comparison (review 286 procedure).

Usage: phone_capture291.py <label>
Screens: Home, Profile (default tab, Avatars, Banners, Frames, Stats), Shop, Rankings, back to Home.
Every tap first checks the game is the foreground activity; the run stops if it is not. No level is started,
no purchase, no ad. Output: Verification/Evidence/Review291/Phone/<label>/*.png
"""
import json, os, re, subprocess, sys, time
from pathlib import Path

# HOTR_ADB: use the adb binary of whichever server already runs; a client of another version restarts that server.
ADB = os.environ.get('HOTR_ADB', r'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe')
ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Verification/Evidence/Review291/Phone' / sys.argv[1]
PKG = 'com.heartoftherain.game'; ACT = PKG + '/com.unity3d.player.UnityPlayerActivity'
# 720x1600 portrait layout, measured on build 130/131 captures.
TAPS = {'profile': (85, 135), 'home': (360, 1500), 'shop': (648, 1500), 'ranks': (218, 1500), 'close': (650, 365)}
TABS = {'avatars': (144, 748), 'banners': (302, 748), 'frames': (446, 748), 'stats': (590, 748)}


def adb(*a, timeout=90):
    return subprocess.run([ADB, *a], capture_output=True, timeout=timeout).stdout


def top():
    t = adb('shell', 'dumpsys', 'activity', 'activities').decode('utf-8', 'replace')
    return t.split('topResumedActivity=')[1].split('\n')[0] if 'topResumedActivity=' in t else ''


def tap(x, y, wait=2.0):
    cur = top()
    if 'UnityPlayerActivity' not in cur or PKG not in cur:
        raise SystemExit('STOP: game is not in front: ' + cur[:90])
    adb('shell', 'input', 'tap', str(x), str(y)); time.sleep(wait)


def shot(name):
    (OUT / f'{name}.png').write_bytes(adb('exec-out', 'screencap', '-p'))


OUT.mkdir(parents=True, exist_ok=True)
info = adb('shell', 'dumpsys', 'package', PKG).decode('utf-8', 'replace')
meta = {'versionCode': re.search(r'versionCode=(\d+)', info).group(1), 'versionName': re.search(r'versionName=(\S+)', info).group(1)}
adb('shell', 'am', 'force-stop', PKG); time.sleep(2); adb('logcat', '-c')
adb('shell', 'am', 'start', '-n', ACT); time.sleep(22)
shot('01_home')
tap(*TAPS['profile'], 3); shot('02_profile_default')
for name, xy in TABS.items():
    tap(*xy, 2); shot('03_profile_' + name)
adb('shell', 'input', 'keyevent', 'KEYCODE_BACK'); time.sleep(2)
if 'UnityPlayerActivity' not in top():
    adb('shell', 'am', 'start', '-n', ACT); time.sleep(5)
tap(*TAPS['shop'], 2.5); shot('04_shop')
tap(*TAPS['ranks'], 2.5); shot('05_ranks')
tap(*TAPS['home'], 2.5); shot('06_home_again')
log = adb('logcat', '-d', '-v', 'brief').decode('utf-8', 'replace')
errors = [l for l in log.splitlines() if re.search(r'E/Unity|E/AndroidRuntime|Could not create sprite|Exception', l) and 'goodjob' not in l]
meta['unityErrors'] = errors[:20]
(OUT / 'meta.json').write_text(json.dumps(meta, indent=1), encoding='utf-8')
print(json.dumps({'label': sys.argv[1], **{k: v for k, v in meta.items() if k != 'unityErrors'}, 'errorLines': len(errors)}))
