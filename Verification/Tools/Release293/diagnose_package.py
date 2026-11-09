"""Re-run the already generated Gradle package step with a private signer.

The Unity runner scrubs generated signing text after each attempt. Restore it
only for this local diagnostic, capture the stack trace, then scrub it again.
"""
import os
from pathlib import Path
import subprocess
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_direct_live as release

root = release.GAME / 'Library/Bee/Android/Prj/IL2CPP/Gradle'
gradle = root / 'launcher/build.gradle'
log = release.EVIDENCE / 'GradlePackageStacktrace.log'
if not gradle.is_file() or not release.EDITOR.is_file():
    raise RuntimeError('GeneratedGradleProjectRequired')
password = release.signing_module().local_password(release.CUSTODY)
marker = '<private-signing-password-removed>'
source = gradle.read_text('utf-8')
if source.count(marker) != 2:
    raise RuntimeError('ExpectedScrubbedSigningConfig')
gradle.write_text(source.replace(marker, password), 'utf-8')
java = release.EDITOR.parent / 'Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin/java.exe'
launcher = release.EDITOR.parent / 'Data/PlaybackEngines/AndroidPlayer/Tools/gradle/lib/gradle-launcher-9.3.1.jar'
env = dict(os.environ, GRADLE_USER_HOME=r'E:\HOTR_FontGradleCache')
try:
    with log.open('wb') as output:
        result = subprocess.run([str(java), '-Xmx4096m', '-classpath', str(launcher),
                                 'org.gradle.launcher.GradleMain', 'assembleRelease',
                                 '--stacktrace', '--no-daemon'], cwd=root / 'launcher',
                                env=env, stdout=output, stderr=subprocess.STDOUT,
                                stdin=subprocess.DEVNULL, timeout=1800,
                                creationflags=subprocess.CREATE_NO_WINDOW)
finally:
    release.scrub(password)
    del password
print('Gradle diagnostic exit:', result.returncode, 'log:', log)
