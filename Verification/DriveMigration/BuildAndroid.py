"""Fresh, isolated Unity 2022 Android QA build. Run with the project's Python 3.12."""
import hashlib
import json
import os
import re
import shutil
import subprocess
import tempfile
import winreg
import zipfile
from contextlib import contextmanager
from pathlib import Path
from xml.etree import ElementTree

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
DRIVE = Path(ROOT.anchor)
SRC = ROOT / "Unity"
BASE = DRIVE / "HOTR_BuildTemp"
EDITOR = Path(os.environ["ProgramFiles"]) / "Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe"
ANDROID = Path("Data/PlaybackEngines/AndroidPlayer")
KIT = DRIVE / "HeartRainUnity6LTS95/6000.3.27f1/Editor" / ANDROID
SDK = KIT / "SDK"
TOOLS = SDK / "build-tools/36.0.0"
JAVA = KIT / "OpenJDK/bin/java.exe"
PACKAGE = "com.heartoftherain.migration500"


def require(ok, message):
    if not ok:
        raise RuntimeError(message)


def sha(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def source_files(project):
    for name in ("Assets", "Packages", "ProjectSettings"):
        for path in (project / name).rglob("*"):
            require(not (path.is_junction() or path.is_symlink()), f"Linked input {path}")
            if path.is_file():
                yield path.relative_to(project)


def stage(run):
    game = run / "Game"
    files = sorted(source_files(SRC))
    levels = SRC / "Assets/HeartOfTheRain/M47/Data/Levels"
    for level in range(1, 501):
        path = levels / f"C{(level-1)//50+1:02d}_L{level:03d}.json"
        require(path.is_file(), f"Missing level {level}")
    for name in ("Assets", "Packages", "ProjectSettings"):
        shutil.copytree(SRC / name, game / name)
    manifest = {}
    for rel in files:
        digest = sha(SRC / rel)
        require(sha(game / rel) == digest, f"Source mismatch {rel}")
        manifest[rel.as_posix()] = digest
    (run / "Source.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
    # Keep the existing campaign QA policy. Do not edit the production project.
    ads = game / "Assets/HeartOfTheRain/Resources/HOTR_Advertising/Configuration.json"
    cfg = json.loads(ads.read_bytes())
    cfg["enabled"] = False
    ads.write_text(json.dumps(cfg, indent=2), encoding="utf-8")
    harness = game / "Assets/Editor/FreshAndroidQA.cs"
    harness.parent.mkdir(exist_ok=True)
    require(not harness.exists(), "QA harness already present")
    shutil.copyfile(HERE / harness.name, harness)
    print(f"Verified {len(files)} source files, including 500 campaign levels", flush=True)


def environment(run):
    env = os.environ.copy()
    env["PATH"] = os.pathsep.join(p for p in env["PATH"].split(os.pathsep)
                                  if not re.search(r"(?i)\bE:[\\/]", p))
    for k in ("HOTR_VK_ID_ANDROID_CLIENT_SECRET", "HOTR_VK_ID_ANDROID_ENABLED",
              "HOTR_RELEASE_SIGNING_PASSWORD", "HOTR_RELEASE_KEYSTORE", "HOTR_RUSTORE_RELEASE_CONFIG",
              "ANDROID_SDK_HOME", "ANDROID_SDK_ROOT", "ANDROID_HOME", "JAVA_TOOL_OPTIONS"):
        env.pop(k, None)
    temp = run / "Temp"
    user = BASE / "QAAndroidUser"
    for d in (temp, user, run / "GI"):
        d.mkdir(exist_ok=True)
    env.update(TEMP=str(temp), TMP=str(temp), TMPDIR=str(temp), HOTR_FRESH_QA=str(run),
               GRADLE_USER_HOME=str(DRIVE / "HOTR_FontGradleCache"),
               GRADLE_RO_DEP_CACHE=str(DRIVE / "HOTR_GradleDependencies"),
               ANDROID_USER_HOME=str(user), UPM_CACHE_ROOT=str(BASE / "Chapter5Campaign/UPM"))
    return env


@contextmanager
def editor_tools():
    # The two Unity versions share the SDK/Gradle preferences on this machine.
    kit = EDITOR.parent / ANDROID
    selected = {"AndroidSdkRoot": kit / "SDK", "GradlePath": kit / "Tools/gradle"}
    key = r"Software\Unity Technologies\Unity Editor 5.x"
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, key, 0,
                        winreg.KEY_QUERY_VALUE | winreg.KEY_SET_VALUE) as reg:
        names = [winreg.EnumValue(reg, i)[0] for i in range(winreg.QueryInfoKey(reg)[1])]
        prior = {}
        try:
            for setting, path in selected.items():
                name, = [k for k in names if re.fullmatch(setting + r"(?:_h\d+)?", k)]
                value, kind = winreg.QueryValueEx(reg, name)
                require(path.is_dir() and kind in (winreg.REG_BINARY, winreg.REG_SZ), name)
                new = str(path).encode() + b"\0" if kind == winreg.REG_BINARY else str(path)
                prior[name] = value, kind, new
                winreg.SetValueEx(reg, name, 0, kind, new)
            yield
        finally:
            for name, (value, kind, new) in prior.items():
                if winreg.QueryValueEx(reg, name) == (new, kind):
                    winreg.SetValueEx(reg, name, 0, kind, value)


def export(run, env):
    require(b"unity.exe" not in subprocess.check_output(
        ["tasklist.exe", "/FI", "IMAGENAME eq Unity.exe"]).lower(),
        "Close other Unity editors before the temporary SDK selection")
    with editor_tools():
        subprocess.run([EDITOR, "-batchmode", "-nographics", "-quit", "-buildTarget", "Android",
                        "-job-worker-count", "4", "-projectPath", run / "Game", "-logFile", run / "Unity.log",
                        "-giCustomCacheLocation", run / "GI", "-executeMethod", "FreshAndroidQA.Export"],
                       cwd=run, env=env, check=True, timeout=1800, creationflags=subprocess.CREATE_NO_WINDOW)
    require(b"FRESH_ANDROID_EXPORT_PASS" in (run / "Unity.log").read_bytes(), "Unity export failed")


def main():
    require(ROOT.drive.upper() == "F:" and BASE.resolve().drive.upper() == ROOT.drive.upper(),
            "Use the F: project and staging drive")
    for path in (EDITOR, JAVA, TOOLS / "aapt2.exe", TOOLS / "lib/apksigner.jar",
                 KIT / "Tools/gradle/lib/gradle-launcher-9.3.1.jar"):
        require(path.is_file(), f"Missing {path}")
    run = Path(tempfile.mkdtemp(prefix="Fresh-", dir=BASE))
    print(run, flush=True)
    stage(run)
    env = environment(run)
    export(run, env)
    package(run, env)


def configure(project):
    # The source player uses the 2022 editor. Only the exported project needs
    # the newer Android Gradle plugin used by the installed Android toolchain.
    def patch(rel, pairs):
        file = project / rel
        text = file.read_text(encoding="utf-8")
        for before, after in pairs:
            text = text.replace(before, after)
        file.write_text(text, encoding="utf-8")

    patch("build.gradle", [("version '7.4.2'", "version '9.1.1'")])
    for module in ("launcher", "unityLibrary"):
        patch(module + "/build.gradle", [("compileSdkVersion 34", "compileSdkVersion 36"),
              ("buildToolsVersion '34.0.0'", "buildToolsVersion '36.0.0'"),
              ("proguard-android.txt", "proguard-android-optimize.txt")])
    patch("unityLibrary/proguard-unity.txt", [("-ignorewarnings\n", "")])
    (project / "local.properties").write_text(f"sdk.dir={SDK.as_posix()}\n", encoding="utf-8")
    properties = project / "gradle.properties"
    lines = [line for line in properties.read_text(encoding="utf-8").splitlines()
             if not line.startswith("android.aapt2FromMavenOverride=")]
    lines.append(f"android.aapt2FromMavenOverride={TOOLS.as_posix()}/aapt2.exe")
    properties.write_text("\n".join(lines) + "\n", encoding="utf-8")

    # The offline QA package has no live VK account or client credentials.
    provider = project / "unityLibrary/HeartOfTheRainIdentity82.androidlib"
    gradle = provider / "build.gradle"
    lines = [line for line in gradle.read_text(encoding="utf-8").splitlines()
             if "com.vk.id:vkid:" not in line and "androidx.activity:activity:" not in line]
    body = "\n".join(lines)
    exclude = "java.exclude '**/VkNative*.java'"
    if exclude not in body:
        marker = "manifest.srcFile 'AndroidManifest.xml'"
        require(marker in body, "Unexpected identity module")
        body = body.replace(marker, marker + "\n            " + exclude)
    gradle.write_text(body + "\n", encoding="utf-8")
    manifest = provider / "AndroidManifest.xml"
    xml = ElementTree.parse(manifest)
    app = xml.getroot().find("application")
    for activity in app.findall("activity"):
        if "VkNativeAuthActivity209" in activity.get("{http://schemas.android.com/apk/res/android}name", ""):
            app.remove(activity)
    xml.write(manifest, encoding="utf-8", xml_declaration=True)


def check_export(run, project):
    require(run.parent == BASE and run.name.startswith("Fresh-") and run.resolve() == run
            and project == run / "GeneratedGradle" and project.resolve(strict=True) == project,
            "Unexpected Gradle path")
    require(not any(p.is_symlink() or p.is_junction() for p in project.rglob("*")), "Linked Gradle path")


def package(run, env):
    project = run / "GeneratedGradle"
    check_export(run, project)
    require(b"FRESH_ANDROID_EXPORT_PASS" in (run / "Unity.log").read_bytes(), "No Unity receipt")
    configure(project)
    user = Path(env["ANDROID_USER_HOME"]).as_posix()
    temp = Path(env["TEMP"]).as_posix()
    env.update(ANDROID_HOME=str(SDK), ANDROID_SDK_ROOT=str(SDK), JAVA_HOME=str(JAVA.parents[1]),
               JAVA_TOOL_OPTIONS=f"-Duser.home={user} -Djava.io.tmpdir={temp} -Xss4m")
    with (run / "Gradle.log").open("wb") as out:
        subprocess.run([JAVA, "-classpath", KIT / "Tools/gradle/lib/gradle-launcher-9.3.1.jar",
                        "org.gradle.launcher.GradleMain", ":launcher:assembleDebug", "--offline",
                        "--project-cache-dir", project / "qaGradle", "--no-daemon", "--max-workers=3",
                        "--console=plain", "-Pandroid.builtInKotlin=false", "-Pandroid.newDsl=false"],
                       cwd=project, env=env, stdout=out, stderr=subprocess.STDOUT, check=True, timeout=900)
    require(b"BUILD SUCCESSFUL" in (run / "Gradle.log").read_bytes(), "Gradle did not succeed")
    for filename in ("Unity.log", "Gradle.log"):
        require(not re.search(rb"(?i)\bE:[\\/]", (run / filename).read_bytes()),
                f"Old volume path in {filename}")
    apk = project / "launcher/build/outputs/apk/debug/launcher-debug.apk"
    badging = subprocess.check_output([TOOLS / "aapt2.exe", "dump", "badging", apk], env=env)
    require(f"package: name='{PACKAGE}' versionCode='1'".encode() in badging, "Incorrect QA application ID")
    (run / "APKBadging.txt").write_bytes(badging)
    with (run / "Signature.txt").open("wb") as log:
        subprocess.run([JAVA, "-jar", TOOLS / "lib/apksigner.jar", "verify", "--verbose", "--print-certs", apk],
                       env=env, stdout=log, stderr=subprocess.STDOUT, check=True)
    with zipfile.ZipFile(apk) as archive:
        require("lib/armeabi-v7a/libunity.so" in archive.namelist() and archive.testzip() is None,
                "Invalid APK archive")
    output = run / "GoldenHeart-Fresh-QA.apk"
    require(not output.exists(), f"Already built {output}")
    shutil.copyfile(apk, output)
    digest = sha(output)
    require(digest == sha(apk), "APK copy mismatch")
    (run / "SHA256.txt").write_text(f"{digest}  {output.name}\n", encoding="ascii")
    check_export(run, project)
    shutil.rmtree(project)
    print(output, digest, flush=True)


if __name__ == "__main__":
    main()
