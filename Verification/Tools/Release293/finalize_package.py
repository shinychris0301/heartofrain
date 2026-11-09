"""Accept a signed Gradle output only after checking its release identity.

Unity may fail its initial Gradle package task on this PC. The generated Gradle
project can then be assembled separately by diagnose_package.py. This script
does not sign or modify the APK; it rejects stale or wrong-version outputs.
"""
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess

import build_direct_live as release

sdk = release.EDITOR.parent / 'Data/PlaybackEngines/AndroidPlayer/SDK/build-tools/36.0.0'
candidate = (release.GAME / 'Library/Bee/Android/Prj/IL2CPP/Gradle/launcher'
             '/build/outputs/apk/release/launcher-release.apk')
if not candidate.is_file() or candidate.stat().st_size < 100_000_000:
    raise RuntimeError('NoCurrentGradleReleaseApk')
badging = subprocess.run([str(sdk / 'aapt.exe'), 'dump', 'badging', str(candidate)],
                        capture_output=True, check=True).stdout.decode('utf-8', 'replace')
identity = re.search(r"^package: name='([^']+)' versionCode='([^']+)' versionName='([^']+)'",
                     badging, re.M)
if not identity or identity.groups() != ('com.heartoftherain.game', str(release.VERSION), '1.0.0'):
    raise RuntimeError('WrongApkIdentity')
signature = subprocess.run([str(sdk / 'apksigner.bat'), 'verify', '--print-certs',
                            str(candidate)], capture_output=True, check=True,
                           env=dict(os.environ, JAVA_HOME=str(release.EDITOR.parent / 'Data/PlaybackEngines/AndroidPlayer/OpenJDK'))).stdout.decode('utf-8', 'replace')
certificate = re.search(r'Signer #1 certificate SHA-256 digest: ([0-9a-f]{64})', signature)
if not certificate or certificate.group(1) != release.SIGNER:
    raise RuntimeError('WrongApkSigner')
release.APK.parent.mkdir(parents=True, exist_ok=True)
if release.APK.exists():
    raise RuntimeError('ReleaseArtifactAlreadyExists')
shutil.copy2(candidate, release.APK)
digest = hashlib.sha256(release.APK.read_bytes()).hexdigest()
receipt = {'status': 'PASS_SIGNED_GRADLE_RELEASE', 'package': identity.group(1),
           'versionCode': int(identity.group(2)), 'versionName': identity.group(3),
           'signerSha256': certificate.group(1), 'apkSha256': digest,
           'bytes': release.APK.stat().st_size,
           'buildNote': 'Unity compiled/exported; generated Gradle package step passed separately after Unity initial packaging failure.'}
release.EVIDENCE.mkdir(parents=True, exist_ok=True)
(release.EVIDENCE / 'Artifact.json').write_text(json.dumps(receipt, indent=2) + '\n', 'utf-8')
print(json.dumps(receipt))
