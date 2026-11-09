"""Verify/install the official API 36 Google Play image and create one new AVD.

Does not launch an emulator, install an app, accept licenses, or reset an AVD.
Run only after download_play_image.py has produced its verified receipt.
"""

from __future__ import annotations

import copy
import datetime as dt
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import shutil
import stat
import subprocess
import sys
import uuid
import xml.etree.ElementTree as ET
import zipfile


ROOT = Path(__file__).resolve().parents[3]
SDK = Path("E:/AndroidDev/Sdk")
AVD_HOME = Path("E:/AndroidDev/avd")
JAVA = Path("E:/HeartRainUnity6LTS95/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK")
CACHE = ROOT / ".verification-cache/MatchVillains237/GooglePlayImage"
OUT = ROOT / "Verification/Evidence/MatchVillains237/Setup"
PACKAGE = "system-images;android-36;google_apis_playstore;x86_64"
ARCHIVE = CACHE / "x86_64-36_r07.zip"
SHA1 = "16fa3c441d29fde6c9eea2f766eecf77032d68b4"
SIZE = 1924689206
TARGET = SDK / "system-images/android-36/google_apis_playstore/x86_64"
AVD_NAME = "MV_API36_Play237"
AVD_DIR = AVD_HOME / (AVD_NAME + ".avd")
AVD_INI = AVD_HOME / (AVD_NAME + ".ini")
RECEIPT = OUT / "GooglePlayAVDCreate.json"
LOG = OUT / "GooglePlayAVDCreate.log"
SDKMANAGER = SDK / "cmdline-tools/latest/bin/sdkmanager.bat"
AVDMANAGER = SDK / "cmdline-tools/latest/bin/avdmanager.bat"


def utc() -> str:
    return dt.datetime.now(dt.timezone.utc).isoformat()


def require(condition: bool, message: str) -> None:
    if not condition:
        raise RuntimeError(message)


def contained(path: Path, parent: Path) -> Path:
    path, parent = path.resolve(), parent.resolve()
    require(path.is_relative_to(parent) and path != parent,
            f"Path escaped its intended directory: {path}")
    return path


def digest(path: Path, algorithm: str = "sha256") -> str:
    with path.open("rb") as source:
        return hashlib.file_digest(source, algorithm).hexdigest()


def event(action: str, **fields) -> None:
    line = json.dumps(dict(utc=utc(), action=action, **fields), ensure_ascii=False)
    with LOG.open("a", encoding="utf-8") as dest:
        dest.write(line + "\n")
    print(line, flush=True)


def run(arguments: list[str | Path], env: dict[str, str], timeout: int = 240,
        input_text: str | None = None) -> subprocess.CompletedProcess:
    args = list(map(str, arguments))
    event("command", argv=args)
    result = subprocess.run(args, env=env, input=input_text, capture_output=True,
                            text=True, encoding="utf-8", errors="replace", timeout=timeout)
    with LOG.open("a", encoding="utf-8") as dest:
        dest.write(result.stdout + "\n" + result.stderr + "\n")
    event("command_complete", executable=Path(args[0]).name, returncode=result.returncode)
    return result


def read_properties(path: Path) -> dict[str, str]:
    return dict(line.split("=", 1) for line in path.read_text(encoding="utf-8-sig").splitlines()
                if "=" in line and not line.lstrip().startswith(("#", "!")))


def verify_source_properties(directory: Path) -> dict[str, str]:
    props = read_properties(directory / "source.properties")
    expected = {"AndroidVersion.ApiLevel": "36", "SystemImage.Abi": "x86_64",
                "SystemImage.TagId": "google_apis_playstore", "Pkg.Revision": "7"}
    require(all(props.get(k, "").strip() == v for k, v in expected.items()),
            "Image source.properties does not match the selected official package")
    for name in ("system.img", "ramdisk.img", "kernel-ranchu", "vendor.img"):
        require((directory / name).is_file(), f"Required image payload missing: {name}")
    require((directory / "userdata.img").is_file() or (directory / "data/empty_data_disk").is_file(),
            "Image is missing both legacy userdata and the current empty-data layout")
    return props


def marker_only_target() -> bool:
    if not TARGET.exists():
        return False
    require(TARGET.is_dir() and not TARGET.is_symlink(), "Image target is not a normal directory")
    items = {p.relative_to(TARGET).as_posix() for p in TARGET.rglob("*")}
    require(items == {".installer", ".installer/.installData"},
            "Existing image target has unexplained contents; refusing overwrite")
    marker = TARGET / ".installer/.installData"
    require(not marker.is_symlink() and marker.is_file(), "Invalid installer marker")
    require("com.android.repository.impl.installer.BasicInstaller" in marker.read_text(encoding="utf-8"),
            "Existing installer marker is not the expected SDK BasicInstaller marker")
    return True


def extract_verified_archive(staging: Path) -> int:
    total = 0
    destinations: set[str] = set()
    with zipfile.ZipFile(ARCHIVE) as archive:
        members: list[tuple[zipfile.ZipInfo, Path]] = []
        for item in archive.infolist():
            name = item.filename
            require("\\" not in name and "\0" not in name, "Unsafe archive path spelling")
            parts = PurePosixPath(name).parts
            require(parts and parts[0] == "x86_64" and not name.startswith("/"),
                    f"Unexpected archive prefix: {name}")
            require(all(p not in ("..", ".") and ":" not in p for p in parts),
                    f"Unsafe archive path: {name}")
            mode = item.external_attr >> 16
            require(not stat.S_ISLNK(mode), f"Archive symlink refused: {name}")
            if len(parts) == 1:
                require(item.is_dir(), "Archive root is not a directory")
                continue
            target = contained(staging.joinpath(*parts[1:]), staging)
            normalized = str(target).casefold()
            require(normalized not in destinations, f"Duplicate archive destination: {name}")
            destinations.add(normalized)
            total += item.file_size
            members.append((item, target))
        require(shutil.disk_usage(staging.parent).free > total + 2 * 1024**3,
                "Insufficient free space for staged image plus 2 GiB margin")
        for item, target in members:
            if item.is_dir():
                target.mkdir(parents=True, exist_ok=True)
            else:
                target.parent.mkdir(parents=True, exist_ok=True)
                with archive.open(item) as source, target.open("xb") as dest:
                    shutil.copyfileobj(source, dest, length=4 * 1024**2)
                require(target.stat().st_size == item.file_size, f"Extracted size mismatch: {item.filename}")
    return total


def package_is_recognized(env: dict[str, str]) -> bool:
    result = run([SDKMANAGER, f"--sdk_root={SDK}", "--list_installed"], env)
    require(result.returncode == 0, "sdkmanager installed-package discovery failed; see setup log")
    return any(line.strip().split("|", 1)[0].strip() == PACKAGE
               for line in result.stdout.splitlines())


def official_local_metadata(repository: ET.Element, remote: ET.Element) -> None:
    """Fallback only: preserve official package fields in the supported local schema."""
    require(not (TARGET / "package.xml").exists(), "Existing package.xml will not be overwritten")
    common = "http://schemas.android.com/repository/android/common/02"
    sys_img = "http://schemas.android.com/sdk/android/repo/sys-img2/04"
    xsi = "http://www.w3.org/2001/XMLSchema-instance"
    require(repository.tag == "{" + sys_img + "}sdk-sys-img", "Unexpected official repository schema")
    ET.register_namespace("repo", common)
    ET.register_namespace("xsi", xsi)
    root = ET.Element("{" + common + "}repository", {"xmlns:sys-img": sys_img})
    for license_node in repository.findall("license"):
        root.append(copy.deepcopy(license_node))
    local = ET.SubElement(root, "localPackage", {"path": PACKAGE, "obsolete": "false"})
    for child in remote:
        if child.tag not in ("archives", "channelRef"):
            local.append(copy.deepcopy(child))
    ET.indent(root)
    ET.ElementTree(root).write(TARGET / "package.xml", encoding="utf-8", xml_declaration=True)
    event("official_remote_metadata_converted_to_local", source=str(CACHE / "repository.xml"),
          output=str(TARGET / "package.xml"), sha256=digest(TARGET / "package.xml"))


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    require(os.name == "nt", "This preparation script targets the named Windows SDK")
    require(not RECEIPT.exists(), "A setup receipt already exists; inspect it before any repeat run")
    require(not AVD_DIR.exists() and not AVD_INI.exists(), "Named AVD already exists; no force or reset allowed")
    for path in (SDKMANAGER, AVDMANAGER, JAVA / "bin/java.exe", ARCHIVE, CACHE / "repository.xml"):
        require(path.is_file(), f"Required input is unavailable: {path}")
    contained(TARGET, SDK / "system-images/android-36/google_apis_playstore")
    contained(AVD_DIR, AVD_HOME)
    contained(AVD_INI, AVD_HOME)
    old_marker = marker_only_target()
    download_path = OUT / "GooglePlayImageDownload.json"
    require(download_path.is_file(), "Verified downloader receipt is not ready; finish download first")
    download = json.loads(download_path.read_text(encoding="utf-8-sig"))
    require(download.get("verified") is True and download.get("package") == PACKAGE
            and download.get("actualSha1") == SHA1 and download.get("expectedSha1") == SHA1
            and download.get("bytes") == SIZE
            and Path(download.get("archive", "")).resolve() == ARCHIVE.resolve(),
            "Downloader receipt does not match the selected official archive")
    repository = ET.parse(CACHE / "repository.xml").getroot()
    remote = next((p for p in repository.findall("remotePackage") if p.get("path") == PACKAGE), None)
    require(remote is not None, "Official repository lacks the selected package")
    complete = remote.find("archives/archive/complete")
    require(complete is not None and complete.findtext("url") == ARCHIVE.name
            and complete.findtext("checksum") == SHA1 and complete.findtext("size") == str(SIZE),
            "Official repository archive identity mismatch")
    require(ARCHIVE.stat().st_size == SIZE, "Archive download is incomplete")
    actual = digest(ARCHIVE, "sha1")
    require(actual == SHA1, "Official SHA1 mismatch; archive will not be extracted")
    event("archive_verified", archive=str(ARCHIVE), bytes=SIZE, sha1=actual)
    staging = contained(TARGET.parent / (".mv237-staging-" + uuid.uuid4().hex), TARGET.parent)
    staging.mkdir()
    extracted = extract_verified_archive(staging)
    props = verify_source_properties(staging)
    backup = None
    # Recheck immediately before promotion; a resumed SDK install must not be overwritten.
    require(old_marker == marker_only_target(), "Image target changed during extraction")
    if old_marker:
        backup = contained(TARGET.parent / ("x86_64.previous-installer-" + dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%S") + "-" + uuid.uuid4().hex[:8]), TARGET.parent)
        TARGET.rename(backup)
        event("stale_installer_marker_preserved", original=str(TARGET), preserved=str(backup))
    require(not TARGET.exists(), "Image target appeared during staging; promotion refused")
    staging.rename(TARGET)
    event("official_image_installed", directory=str(TARGET), extracted_bytes=extracted,
          source_properties_sha256=digest(TARGET / "source.properties"))
    env = dict(os.environ, JAVA_HOME=str(JAVA), ANDROID_HOME=str(SDK),
               ANDROID_SDK_ROOT=str(SDK), ANDROID_AVD_HOME=str(AVD_HOME))
    env["PATH"] = str(JAVA / "bin") + os.pathsep + env.get("PATH", "")
    recognized = package_is_recognized(env)
    discovery = "sdk_legacy_source_properties_or_bundled_metadata"
    if not recognized:
        require(not (TARGET / "package.xml").exists(),
                "SDK rejected existing package metadata; refusing to replace it")
        official_local_metadata(repository, remote)
        require(package_is_recognized(env), "SDK did not recognize official local metadata; see log")
        discovery = "official_remote_package_converted_to_local"
    AVD_HOME.mkdir(parents=True, exist_ok=True)
    require(not AVD_DIR.exists() and not AVD_INI.exists(), "Named AVD appeared; refusing to overwrite")
    result = run([AVDMANAGER, "create", "avd", "--name", AVD_NAME, "--package", PACKAGE,
                  "--device", "pixel_7", "--path", AVD_DIR], env, input_text="no\n")
    require(result.returncode == 0, "avdmanager create failed; no force/retry performed")
    config_path = AVD_DIR / "config.ini"
    require(config_path.is_file() and AVD_INI.is_file(), "New AVD configuration incomplete")
    config = read_properties(config_path)
    image_dir = config.get("image.sysdir.1", "").replace("\\", "/").strip("/")
    require(image_dir == "system-images/android-36/google_apis_playstore/x86_64",
            "Created AVD is bound to an unexpected image")
    require(config.get("hw.device.name") == "pixel_7", "Created AVD does not use pixel_7")
    if config.get("PlayStore.enabled") != "yes":
        # avdmanager inherits this UI capability flag from its hardware profile.
        # The actual system image above is already the verified Google Play image.
        text = config_path.read_text(encoding="utf-8")
        require("PlayStore.enabled=no" in text, "Unexpected Play Store capability flag")
        config_path.write_text(text.replace("PlayStore.enabled=no", "PlayStore.enabled=yes"), encoding="utf-8")
        config = read_properties(config_path)
        event("new_AVD_Play_Store_capability_enabled", avd=AVD_NAME)
    require(config.get("PlayStore.enabled") == "yes", "Created Google Play AVD is not PlayStore-enabled")
    data = dict(utc=utc(), action="prepare_official_Google_Play_AVD", complete=True,
                avd=AVD_NAME, avd_directory=str(AVD_DIR), avd_home=str(AVD_HOME), sdk=str(SDK),
                package=PACKAGE, device="pixel_7", archive=str(ARCHIVE), archive_bytes=SIZE,
                verified_sha1=actual, image_directory=str(TARGET), image_properties=props,
                metadata_discovery=discovery, stale_installer_backup=str(backup) if backup else None,
                config_sha256=digest(config_path), avd_ini_sha256=digest(AVD_INI),
                launched=False, app_installed=False, existing_avds_changed=False)
    RECEIPT.write_text(json.dumps(data, indent=2), encoding="utf-8")
    event("AVD_preparation_complete", receipt=str(RECEIPT), avd=AVD_NAME, launched=False)


if __name__ == "__main__":
    try:
        main()
    except Exception as error:
        OUT.mkdir(parents=True, exist_ok=True)
        event("AVD_preparation_failed", error_type=type(error).__name__, reason=str(error), launched=False)
        sys.exit(1)
