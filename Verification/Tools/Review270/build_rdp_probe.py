"""Package the read-only Review270 source for a focused VPS RDP inspection."""

import base64
import gzip
from pathlib import Path


HERE = Path(__file__).resolve().parent
SCRIPT = HERE / "probe_hosted_worker.py"
OUTPUT = Path(r"E:\HOTR_BuildTemp\Review270\RdpWorkerProbe.txt")


def main():
    payload = base64.b64encode(gzip.compress(SCRIPT.read_bytes(), mtime=0)).decode("ascii")
    source = ("import base64,gzip,sys;"
              "sys.argv=['probe',r'C:\\ProgramData\\HeartOfTheRain\\services\\staging-manifest.json',"
              "r'C:\\Apps\\HeartOfTheRain\\Monetization126\\Backend',"
              "r'C:\\ProgramData\\HeartOfTheRain\\Level17Backup'];"
              "exec(compile(gzip.decompress(base64.b64decode('" + payload + "')), '<Review270Worker>', 'exec'))")
    # No VPS file is written: code arrives in process memory and prints only
    # aggregate hashes/counts. PowerShell copies output for local inspection.
    command = ("& 'C:\\Apps\\HeartOfTheRain\\Backend\\.venv-service\\Scripts\\python.exe' "
               "-B -c \"" + source + "\" 2>&1 | Out-String | Set-Clipboard")
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(command, encoding="ascii")
    print(f"{OUTPUT} ({len(command)} characters)")


if __name__ == "__main__":
    main()
