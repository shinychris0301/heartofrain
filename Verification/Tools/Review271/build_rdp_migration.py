"""Emit a read-only RDP command for the in-memory SDK125 migration rehearsal."""

import base64
import gzip
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / "Backend" / "hotr_backend" / "campaign_history_migration271.py"
OUTPUT = Path(r"E:\HOTR_BuildTemp\Review271\RdpMigrationCommand.txt")


def main():
    packed = base64.b64encode(gzip.compress(SOURCE.read_bytes(), mtime=0)).decode("ascii")
    code = rf'''import base64,gzip,hashlib,json,pathlib,sqlite3,sys,types
from contextlib import closing
root=pathlib.Path(r'C:\Apps\HeartOfTheRain\Monetization126\Backend')
sys.path.insert(0,str(root))
import hotr_backend
name='hotr_backend.campaign_history_migration271'
module=types.ModuleType(name);module.__package__='hotr_backend';sys.modules[name]=module
exec(compile(gzip.decompress(base64.b64decode('{packed}')),'<Review271Migration>','exec'),module.__dict__)
manifest=json.loads(pathlib.Path(r'C:\ProgramData\HeartOfTheRain\services\staging-manifest.json').read_text(encoding='utf-8-sig'))
replay=manifest['replay']
assert replay['approvalSHA256']=='cffc33acb67c7e8d3c7c77b5d9f52bcaeb37920a44975143c7cfa638021d8c43'
archive=pathlib.Path(r'C:\ProgramData\HeartOfTheRain\ReplayArchive271')
receipt=json.loads((archive/'receipt.json').read_text(encoding='utf-8'))
assert receipt['status']=='verified_inactive_worker_archive' and receipt['approvalSHA256']==replay['approvalSHA256']
from hotr_backend.replay_contract import ApprovedWorker
jobs=pathlib.Path(manifest['dataDirectory'])/'replay-jobs'
worker=ApprovedWorker(replay['bundle'],replay['approvalFile'],replay['approvalSHA256'],
    jobs,enabled=True)
_,pins,pins_sha=worker._verify_bundle()
assert pins_sha==receipt['pinsSHA256']
archived=ApprovedWorker(archive/'Worker',archive/'approval.json',receipt['approvalSHA256'],jobs,enabled=True)
assert archived._verify_bundle()[2]==pins_sha
assert hashlib.sha256((root/'config'/'levels.json').read_bytes()).hexdigest()==receipt['catalogSHA256']
source=pathlib.Path(manifest['dataDirectory'])/'authority.sqlite3'
with closing(sqlite3.connect(source.as_uri()+'?mode=ro',uri=True)) as live, closing(sqlite3.connect(':memory:')) as copy:
    live.backup(copy)
    result=module.rehearse_sdk125_history(copy,replay['approvalSHA256'],pins_sha,pins)
    rollback=module.rollback_memory_rehearsal(copy,result['originalDataDigest'])
    print(json.dumps({{'migration':result,'rollback':rollback}},indent=2,sort_keys=True))
'''
    compile(code, "<Review271Rdp>", "exec")
    payload = base64.b64encode(gzip.compress(code.encode("utf-8"), mtime=0)).decode("ascii")
    command = ("& 'C:\\Apps\\HeartOfTheRain\\Backend\\.venv-service\\Scripts\\python.exe' "
               "-B -c \"import base64,gzip;exec(gzip.decompress(base64.b64decode('"
               + payload + "')).decode())\" 2>&1 | Out-String | Set-Clipboard")
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(command, encoding="ascii")
    print(f"{OUTPUT} ({len(command)} characters)")


if __name__ == "__main__":
    main()
