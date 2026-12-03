# Read-only catalog history inventory for the Windows VPS through RDP drive sharing.
# Run in VPS PowerShell. Makes a SQLite online backup in an automatically removed
# temporary directory, prints aggregate counts only, and changes no service files.
param(
    [string]$SharedRoot = '\\tsclient\E\Projects\Heart_of_the_Rain',
    [string]$Backend = 'C:\Apps\HeartOfTheRain\Monetization126\Backend'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$python = 'C:\Apps\HeartOfTheRain\Backend\.venv-service\Scripts\python.exe'
$manifest = 'C:\ProgramData\HeartOfTheRain\services\staging-manifest.json'
$active = Join-Path $Backend 'config\levels.json'
$candidate = Join-Path $SharedRoot 'Verification\Campaign\Current269\ServerLevelCatalog.DRAFT.json'
$auditRoot = Join-Path $SharedRoot 'Backend'
$temporary = 'C:\ProgramData\HeartOfTheRain\Review269Audit'
foreach ($path in @($python, $manifest, $active, $candidate,
        (Join-Path $auditRoot 'hotr_backend\campaign_history_audit247.py'))) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Required audit input missing: $path" }
}
$oldDigest = (Get-FileHash -LiteralPath $active -Algorithm SHA256).Hash.ToLowerInvariant()
$newDigest = (Get-FileHash -LiteralPath $candidate -Algorithm SHA256).Hash.ToLowerInvariant()
if ($oldDigest -ne 'af6579bcca42fb6f85dbd8c1e8dc8450cfd24fe7ae39d6f3675098f96063dd84') {
    throw "Hosted catalog differs from the reviewed active version: $oldDigest"
}
if ($newDigest -ne '7470cc0ffece1691f08bff797294a94563012240737e7b6f81c9a727b9b79a0c') {
    throw "Draft catalog differs from the reviewed version: $newDigest"
}
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$code = @'
import json, pathlib, sqlite3, sys, tempfile
from contextlib import closing
manifest_path, old_path, new_path, audit_package, temp_root = map(pathlib.Path, sys.argv[1:])
sys.path.insert(0, str(audit_package))
from hotr_backend.campaign_history_audit247 import audit
manifest = json.loads(manifest_path.read_text(encoding='utf-8-sig'))
source = pathlib.Path(manifest['dataDirectory']) / 'authority.sqlite3'
if not source.is_file():
    raise SystemExit('Owned authority database missing')
with tempfile.TemporaryDirectory(prefix='history269-', dir=temp_root) as folder:
    snapshot = pathlib.Path(folder) / 'authority.sqlite3'
    with closing(sqlite3.connect(f'file:{source.as_posix()}?mode=ro', uri=True)) as live, closing(sqlite3.connect(snapshot)) as copy:
        live.backup(copy)
    result = audit(snapshot, old_path, new_path)
    print(json.dumps({key: result[key] for key in (
        'status', 'schemaVersion', 'attemptsTotal', 'attemptsByState',
        'attemptsByCatalog', 'activeAttemptsByCatalog', 'replayAttempts',
        'replayLevelMismatches', 'pendingReplayOperations', 'workerSlotOccupied',
        'boundAttempts', 'unboundAttempts', 'bindingFieldMismatches', 'blockers',
        'catalogActivated', 'migrationReady')}, indent=2))
'@
$previous = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
try { & $python -B -c $code $manifest $active $candidate $auditRoot $temporary; $exit = $LASTEXITCODE }
finally { $ErrorActionPreference = $previous }
if ($exit -ne 0) { throw "Read-only history inventory failed (exit $exit)" }
