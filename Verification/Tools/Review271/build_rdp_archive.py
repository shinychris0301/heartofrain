"""Emit the guarded VPS archive command without writing project files on C:."""

import base64
import gzip
from pathlib import Path


SOURCE = Path(__file__).with_name("archive_worker_vps.py")
OUTPUT = Path(r"E:\HOTR_BuildTemp\Review271\RdpArchiveCommand.txt")


def main():
    payload = base64.b64encode(gzip.compress(SOURCE.read_bytes(), mtime=0)).decode("ascii")
    source = ("import base64,gzip,sys;"
              "sys.argv=['archive',r'C:\\ProgramData\\HeartOfTheRain\\services\\staging-manifest.json',"
              "r'C:\\Apps\\HeartOfTheRain\\Monetization126\\Backend',"
              "r'C:\\ProgramData\\HeartOfTheRain\\ReplayArchive271'];"
              "exec(compile(gzip.decompress(base64.b64decode('" + payload + "')), '<Review271Archive>', 'exec'))")
    command = ("& 'C:\\Apps\\HeartOfTheRain\\Backend\\.venv-service\\Scripts\\python.exe' "
               "-B -c \"" + source + "\" 2>&1 | Out-String | Set-Clipboard")
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(command, encoding="ascii")
    print(f"{OUTPUT} ({len(command)} characters)")


if __name__ == "__main__":
    main()
