"""Build the review 291 measurement APK 0.9.152/319 (not a release) with the original Windows DPAPI signing custody.

The password is verified locally and passed only in the Unity child process
environment. It is never printed, written to the repository, or put on a
command line. Run with the current Windows owner account.
"""
from __future__ import annotations

import os
from pathlib import Path
import subprocess
import sys

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(REPO / "Release" / "Signing"))
import manage_release_signing as signing  # noqa: E402

JDK = Path(r"E:\HeartRainUnity6LTS95\6000.3.27f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK")
TEMP_ROOT = Path(r"E:\HOTR_BuildTemp\Review291Temp")
ROOT = Path(os.environ["LOCALAPPDATA"]) / "HeartOfTheRain" / "ReleaseSigning" / "RuStore"
BUILD = HERE / "BuildMeasure319.ps1"


def main() -> int:
    if os.name != "nt":
        raise RuntimeError("Windows signing custody required")
    if TEMP_ROOT.drive.upper() != "E:":
        raise RuntimeError("Release temporary files must stay on E:")
    TEMP_ROOT.mkdir(parents=True, exist_ok=True)
    for name in ("TEMP", "TMP", "TMPDIR"):
        os.environ[name] = str(TEMP_ROOT)
    password = signing.local_password(ROOT)
    certificate = signing.verify(ROOT, JDK, password)
    if certificate["sha256"] != "7257537a5b329cc5b018d93299d748404432c1b49f1b2388444ab843a4ba170d":
        raise RuntimeError("The local key differs from the published release key")
    print("Original release private key verified; using current-user DPAPI custody.", flush=True)
    env = os.environ.copy()
    env["HOTR_RELEASE_SIGNING_PASSWORD"] = password
    command = ["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(BUILD)]
    if len(sys.argv) > 1:
        if sys.argv[1:] != ["--check"]:
            raise RuntimeError("Only --check is supported")
        command.append("-Check")
    try:
        return subprocess.run(command, env=env, check=False).returncode
    finally:
        env.pop("HOTR_RELEASE_SIGNING_PASSWORD", None)
        password = None


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, ValueError, KeyError, signing.SigningError, RuntimeError):
        # Do not forward exception details: they might contain private inputs.
        print("Signed release build stopped; private material was preserved.", file=sys.stderr)
        raise SystemExit(1)
