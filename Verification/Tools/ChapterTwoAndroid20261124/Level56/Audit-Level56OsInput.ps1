# Staged verification tool. Parsing this file does not execute ADB.
# Run only after the Level56 controller has explicitly released its ADB lease.
# Uses real OS input plus the existing status56 readback protocol; no reset,
# checkpoint, power, inventory or level injection. Leaves turn 1 for inspection.
[CmdletBinding()]
param(
    [ValidatePattern('^[A-Za-z0-9.:-]+$')][string]$Serial='emulator-5554',
    [string]$Adb='E:/AndroidDev/Sdk/platform-tools/adb.exe',
    [string]$OutputDirectory='',
    [string]$NativeReplays='',
    [ValidateRange(10,40)][int]$GuidedTimeoutSeconds=25
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$package='com.hotr.chaptertwo20261123'
$protocolRoot='/sdcard/Android/data/com.hotr.chaptertwo20261123/files'
$revision='level56-emerald-flower-floor-v1'
$definitionPath=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L056.json'))
$definition=Get-Content -LiteralPath $definitionPath -Raw -Encoding UTF8|ConvertFrom-Json
if($definition.globalLevel -ne 56 -or $definition.movesProposal -ne 26 -or $definition.columns -ne 9 -or $definition.rows -ne 11 -or @($definition.activeCells).Count -ne 80 -or
    @($definition.initialTiles).Count -ne 10 -or @($definition.initialPowerUps).Count -ne 0 -or
    @($definition.obstacles|Where-Object {$_.family -eq 'emerald'}).Count -ne 8 -or
    @($definition.obstacles|Where-Object {$_.family -eq 'violet' -and $_.hp -eq 2}).Count -ne 26 -or
    $definition.emeraldSleeveLayers -ne 2 -or @($definition.coveredFloorCells).Count -ne 6) { throw 'Expected the source-qualified80-cell Level56 with8emeralds/26flowers/6floorseeds.' }
$expectedMask=@($definition.activeCells|ForEach-Object {[string]$_.x+','+[string]$_.y}|Sort-Object)
if($expectedMask -contains '0,0') {throw 'The chosen void control must be inactive.'}
$definitionSha=(Get-FileHash -LiteralPath $definitionPath -Algorithm SHA256).Hash.ToLowerInvariant()
$utf8=[Text.UTF8Encoding]::new($false)
$auditId=[Guid]::NewGuid().ToString('N')
if([string]::IsNullOrWhiteSpace($NativeReplays)) {
    $NativeReplays=Join-Path $PSScriptRoot '../../../Campaign/Chapter2Reference/Level56Review/Native/CurrentReplays.json'
}
if([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory=Join-Path $PSScriptRoot ('../../../Campaign/Chapter2Reference/Level56Review/Device/Build056A/OsInput_'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ')+'_'+$auditId.Substring(0,8))
}
$outputPath=[IO.Path]::GetFullPath($OutputDirectory)
$adbPath=[IO.Path]::GetFullPath($Adb)
$nativePath=[IO.Path]::GetFullPath($NativeReplays)
foreach($path in @($outputPath,$adbPath,$nativePath)) {
    if(-not [IO.Path]::GetPathRoot($path).Equals('E:\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Source, output and ADB paths must remain on E:.' }
}
if(-not(Test-Path -LiteralPath $adbPath -PathType Leaf)) { throw 'The requested E: ADB executable is missing.' }
if(-not(Test-Path -LiteralPath $nativePath -PathType Leaf)) { throw 'The current native Level56 replay bundle is missing.' }
if(Test-Path -LiteralPath $outputPath) { throw 'Use a new output directory; this audit never overwrites an earlier review.' }

# Pin the expected real first command to the current native source bundle.
$runs=@((Get-Content -Raw -LiteralPath $nativePath -Encoding UTF8|ConvertFrom-Json).runs|Where-Object {$_.level -eq 56 -and $_.seed -eq 67432})
if($runs.Count -ne 1 -or $runs[0].budget -ne 26 -or @($runs[0].actions).Count -lt 1) { throw 'One current authored-seed Level56 route is required.' }
$first=$runs[0].actions[0]
if($first.kind -ne 'swap' -or [Math]::Abs($first.ax-$first.bx)+[Math]::Abs($first.ay-$first.by) -ne 1 -or
    $first.before -notmatch '^[0-9a-f]{16}$' -or $first.after -notmatch '^[0-9a-f]{16}$') {
    throw 'The authored no-starter Level56 route must begin with a qualified adjacent swap.'
}
$openingFingerprint=[string]$first.before
$firstAuditPath=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../Campaign/Chapter2Reference/Level56Review/Native/FirstActionAudit.json'))
$firstAudit=Get-Content -LiteralPath $firstAuditPath -Raw -Encoding UTF8|ConvertFrom-Json
if($firstAudit.status -ne 'PASS_MODEL_FIRST_ACTION_METADATA' -or $firstAudit.seed -ne 67432 -or $firstAudit.before -ne $first.before -or $firstAudit.after -ne $first.after) { throw 'Fresh native first-action state audit required.' }
if($firstAudit.level -ne 56 -or $firstAudit.kind -ne 'swap' -or $firstAudit.definitionSHA256 -ne $definitionSha -or $firstAudit.ax -ne $first.ax -or $firstAudit.ay -ne $first.ay -or $firstAudit.bx -ne $first.bx -or $firstAudit.by -ne $first.by){throw 'Native first-action identity/definition mismatch.'}
$sourceManifestPath=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../Campaign/Chapter2Draft/Level056DeviceReview/SourceManifest.json'))
if((Get-FileHash -LiteralPath $sourceManifestPath -Algorithm SHA256).Hash.ToLowerInvariant() -ne $firstAudit.sourceManifestSHA256){throw 'Native first-action source epoch differs from current source manifest.'}
foreach($pair in @(@($firstAudit.currentReplaysPath,$firstAudit.currentReplaysSHA256),@($firstAudit.rawTurnPath,$firstAudit.rawTurnSHA256),@($firstAudit.nativeReportPath,$firstAudit.nativeReportSHA256))){$bound=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot ('../../../../'+$pair[0])));if((Get-FileHash -LiteralPath $bound -Algorithm SHA256).Hash.ToLowerInvariant() -ne $pair[1]){throw ('Native first-action input changed: '+$pair[0])}}
$expectedFields=@{}
foreach($field in @('emeralds','violets','floor','coveredFloor','worldEmeraldRoots','emeraldMemberCells','sleevedEmeraldRoots','sleeveLayersRemaining','flowerCells','grassCells','regulars','powers')){if(-not $firstAudit.PSObject.Properties[$field]){throw ('Missing nativefirst-action field: '+$field)};$expectedFields[$field]=[int]$firstAudit.$field}
$expectedMoves=[int]$firstAudit.moves
if($expectedMoves -ne 25){throw 'The first native action must cost exactlyone of26moves.'}
$expectedAfter=[string]$first.after
$nativeSha=(Get-FileHash -Algorithm SHA256 -LiteralPath $nativePath).Hash.ToLowerInvariant()

function Write-Json([string]$name,$value) {
    [IO.File]::WriteAllText((Join-Path $outputPath $name),($value|ConvertTo-Json -Depth 35),$utf8)
}
function Native-Argument([string]$value) {
    if($value.Length -gt 0 -and $value -notmatch '[\s"]') { return $value }
    # Windows CommandLineToArgvW quoting; JSON is never used as shell escaping.
    return '"'+([regex]::Replace([regex]::Replace($value,'(\\*)"','$1$1\"'),'(\\+)$','$1$1'))+'"'
}
function Adb-Text([string[]]$Arguments,[switch]$AllowMissing) {
    $info=[Diagnostics.ProcessStartInfo]::new()
    $info.FileName=$adbPath
    $info.Arguments=(@('-s',$Serial)+$Arguments|ForEach-Object {Native-Argument $_}) -join ' '
    $info.UseShellExecute=$false;$info.CreateNoWindow=$true
    $info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
    $info.StandardOutputEncoding=$utf8;$info.StandardErrorEncoding=$utf8
    $child=[Diagnostics.Process]::new();$child.StartInfo=$info
    try {
        if(-not $child.Start()) { throw 'Unable to start the requested ADB client.' }
        $stdout=$child.StandardOutput.ReadToEndAsync();$stderr=$child.StandardError.ReadToEndAsync()
        if(-not $child.WaitForExit(6000)) {
            # Stop only this timed-out client, never the ADB server or another QA.
            $child.Kill();throw 'The audit ADB client timed out; no gesture will be retried automatically.'
        }
        $child.WaitForExit();$body=$stdout.Result;$detail=$stderr.Result
        if($child.ExitCode -ne 0 -and -not($AllowMissing -and $child.ExitCode -eq 1)) { throw ('ADB failed: '+$detail.Trim()) }
        return [pscustomobject]@{text=$body;exitCode=$child.ExitCode}
    } finally { $child.Dispose() }
}

$ancestorIds=[Collections.Generic.HashSet[int]]::new()
$ancestor=$PID
while($ancestor -gt 0 -and $ancestorIds.Add($ancestor)) {
    $parent=Get-CimInstance Win32_Process -Filter ('ProcessId='+$ancestor) -ErrorAction Stop
    if(-not $parent) { break };$ancestor=[int]$parent.ParentProcessId
}
function Require-HostIdle {
    $processes=@(Get-CimInstance Win32_Process -ErrorAction Stop)
    $unity=@($processes|Where-Object {$_.Name -ieq 'Unity.exe'})
    if($unity.Count -gt 0) { throw 'A Unity Editor is active. Preserve it and wait for an explicit QA handoff.' }
    $controllers=@($processes|Where-Object {
        -not $ancestorIds.Contains([int]$_.ProcessId) -and $_.CommandLine -and
        $_.CommandLine -match '(?i)Invoke-Level[0-9]+Qa\.ps1|Audit-Level[0-9]+OsInput\.ps1|screenrecord|scrcpy|uiautomator|monkeyrunner|\binput\s+(swipe|tap)\b'
    })
    if($controllers.Count -gt 0) { throw 'Another QA controller, recorder or input process is active; no competing gesture was sent.' }
}
function Require-Foreground {
    $window=(Adb-Text @('shell','dumpsys','window','windows')).text
    $focus=@($window -split '\r?\n'|Where-Object {$_ -match 'mCurrentFocus='}|Select-Object -First 1)
    if($focus.Count -eq 0 -or $focus[0] -match 'mCurrentFocus=null') {
        $activity=(Adb-Text @('shell','dumpsys','activity','activities')).text
        $focus=@($activity -split '\r?\n'|Where-Object {$_ -match 'topResumedActivity=|mResumedActivity:'}|Select-Object -First 1)
    }
    if($focus.Count -ne 1 -or $focus[0] -notmatch 'com\.hotr\.chaptertwo20261123/') { throw 'The isolated Level56 activity is not foreground; no gesture was sent.' }
    return $focus[0].Trim()
}
function Require-DeviceIdle {
    $active=(Adb-Text @('shell','pidof','screenrecord','com.android.commands.monkey','uiautomator','scrcpy') -AllowMissing).text.Trim()
    if($active) { throw 'A device recorder or automation process is active; it was preserved.' }
    $pending=Adb-Text @('shell','test','-e',($protocolRoot+'/Level56Command.json')) -AllowMissing
    if($pending.exitCode -eq 0) { throw 'A Level56 QA command is already pending; it was preserved.' }
}
function Validate-Report($value,[switch]$OwnPending) {
    $required=@('package','revision','currentLevel','status','error','errors','exceptions','turn','moves','emeralds','violets','floor','coveredFloor','worldEmeraldRoots','emeraldMemberCells','sleevedEmeraldRoots','sleeveLayersRemaining','flowerCells','grassCells','regulars','powers','width','height','columns','rows','activeCells','boardFirstCellX','boardFirstCellY','columnDX','columnDY','rowDX','rowDY','cellCenters','fromX','fromY','toX','toY','fingerprint','manualFresh','runId','commandId','commandState','mainActions','fixtureActions','fullTurnSweepBridgeValidated','definitionSHA256','signatureValidationMode','androidProjectionSHA256','assertionFailures','materialFaults','boundsFaults')
    foreach($name in $required){if($null -eq $value -or -not $value.PSObject.Properties[$name]){throw ('Missing measured report field: '+$name)}}
    if($value.package -ne $package -or $value.revision -ne $revision -or $value.currentLevel -ne 56 -or $value.definitionSHA256 -ne $definitionSha -or $value.signatureValidationMode -ne 'ANDROID_REVIEWED_EXACT' -or $value.androidProjectionSHA256 -ne '50c745b9e699cca3687b923af23ea7c4cb58941168b21f9adedfb827a43d8325'){throw 'Current authored56 manual QA report required.'}
    if($value.error -or $value.errors -ne 0 -or $value.exceptions -ne 0 -or $value.assertionFailures -ne 0 -or $value.materialFaults -ne 0 -or $value.boundsFaults -ne 0 -or $value.status -like 'FAIL*'){throw 'App runtime failure; preserve evidence before input.'}
    if($value.width -ne 900 -or $value.height -ne 1600 -or $value.columns -ne 9 -or $value.rows -ne 11 -or $value.activeCells -ne 80 -or @($value.cellCenters).Count -ne 80){throw 'Expected measured900x1600/9x11/80-cell56.'}
    if([Math]::Abs($value.columnDY) -gt .1 -or [Math]::Abs($value.rowDX) -gt .1 -or $value.columnDX -lt 40 -or $value.rowDY -lt 40 -or [Math]::Abs($value.columnDX-$value.rowDY) -gt .1){throw 'Measured square-cell basis is invalid.'}
    $measured=@($value.cellCenters|ForEach-Object {[string]$_.x+','+[string]$_.y}|Sort-Object)
    if(@($measured|Select-Object -Unique).Count -ne 80 -or @(Compare-Object $expectedMask $measured).Count -ne 0){throw 'All80 measured active cells must exactly match the authored mask.'}
    foreach($pair in @(@($first.ax,$first.ay,$value.fromX,$value.fromY),@($first.bx,$first.by,$value.toX,$value.toY))){$point=Cell-Point $value $pair[0] $pair[1];if([Math]::Abs($point.x-$pair[2]) -gt 1 -or [Math]::Abs($point.y-$pair[3]) -gt 1){throw 'Projected first command differs from native.'}}
    if($value.status -notin @('PASS_LEVEL56_ANDROID_MANUAL_READY','MANUAL_LEVEL56_READY')){throw 'Current manual-ready status required.'}
    if(-not $OwnPending -and $value.commandState -notin @('','DONE')){throw 'A QA command is active or rejected; no competing input.'}
}
function Read-Report {
    $read=Adb-Text @('shell','cat',($protocolRoot+'/ChapterTwoAndroid.json'))
    try { return ($read.text|ConvertFrom-Json) } catch { return $null }
}
function Fresh-Report([string]$stage) {
    Require-HostIdle;Require-DeviceIdle
    $old=Read-Report;Validate-Report $old
    $id=[Guid]::NewGuid().ToString('N')
    $command=@{id=$id;command='status56'}|ConvertTo-Json -Compress
    $payload=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($command))
    # Only the existing, no-gameplay status56 protocol in this private package.
    $remote="sh -c 'printf %s $payload | base64 -d > $protocolRoot/Level56OsStatus_$id.tmp && mv $protocolRoot/Level56OsStatus_$id.tmp $protocolRoot/Level56Command.json'"
    $null=Adb-Text @('shell',$remote)
    $until=[Diagnostics.Stopwatch]::StartNew();$latest=$null
    while($until.Elapsed.TotalSeconds -lt 9) {
        Start-Sleep -Milliseconds 150
        $latest=Read-Report
        if($null -eq $latest) { continue }
        Validate-Report $latest -OwnPending
        if($latest.runId -ne $old.runId) { throw 'The QA app restarted during readback; do not retry either gesture.' }
        if($latest.commandId -eq $id -and $latest.commandState -eq 'DONE') {
            Write-Json ($stage+'.json') $latest
            return $latest
        }
        if($latest.commandId -ne $old.commandId -and $latest.commandId -ne $id) { throw 'Another QA controller acquired the command file during this audit.' }
    }
    throw ('Timed out waiting for a fresh measured '+$stage+' report; no automatic reset or gesture retry was sent.')
}
function Require-FreshOpening($value) {
    Validate-Report $value
    $opening=@{turn=0;moves=26;emeralds=8;violets=26;floor=74;coveredFloor=6;worldEmeraldRoots=8;emeraldMemberCells=44;sleevedEmeraldRoots=8;sleeveLayersRemaining=16;flowerCells=26;grassCells=0;regulars=10;powers=0}
    if(-not $value.manualFresh -or $value.fingerprint -ne $openingFingerprint){throw 'Fresh authored56 opening required.'}
    foreach($key in $opening.Keys){if($value.$key -ne $opening[$key]){throw ('Opening measured field differs: '+$key)}}
}
function Save-OsScreenshot([string]$name) {
    $null=Require-Foreground
    $remote='/sdcard/Level56OsInput_'+$auditId+'_'+$name+'.png'
    $local=Join-Path $outputPath ($name+'.png')
    $null=Adb-Text @('shell','screencap','-p',$remote)
    $null=Adb-Text @('pull',$remote,$local)
    $bytes=[IO.File]::ReadAllBytes($local)
    if($bytes.Length -lt 24 -or [BitConverter]::ToString($bytes[0..7]) -ne '89-50-4E-47-0D-0A-1A-0A') { throw 'The real OS screenshot is not a complete PNG.' }
    $w=[int]$bytes[16]*16777216+[int]$bytes[17]*65536+[int]$bytes[18]*256+[int]$bytes[19]
    $h=[int]$bytes[20]*16777216+[int]$bytes[21]*65536+[int]$bytes[22]*256+[int]$bytes[23]
    if($w -ne 900 -or $h -ne 1600) { throw 'The real OS screenshot dimensions differ from 900x1600.' }
    return [pscustomobject]@{file=($name+'.png');width=$w;height=$h;sha256=(Get-FileHash -Algorithm SHA256 -LiteralPath $local).Hash.ToLowerInvariant()}
}
function Cell-Point($report,[int]$x,[int]$y) {
    $row=($report.rows-1)-$y
    return [pscustomobject]@{x=[int][Math]::Round($report.boardFirstCellX+$x*$report.columnDX+$row*$report.rowDX);y=[int][Math]::Round($report.boardFirstCellY+$x*$report.columnDY+$row*$report.rowDY)}
}
function Require-ScreenPoint([int]$x,[int]$y) {
    if($script:measuredWidth -le 0 -or $script:measuredHeight -le 0 -or $x -lt 0 -or $x -ge $script:measuredWidth -or $y -lt 0 -or $y -ge $script:measuredHeight) { throw 'The requested OS point is outside the actual measured display; no ignored off-screen input may qualify this audit.' }
}
function Outside-BoardPoint($report) {
    if($expectedMask -contains '0,0'){throw 'Void control unexpectedlyactive.'}
    $point=Cell-Point $report 0 0
    Require-ScreenPoint $point.x $point.y
    return [pscustomobject]@{x=$point.x;y=$point.y;edge='authored-mask-void';virtualX=0;virtualY=0;roundedCellX=0;roundedCellY=0;active=$false}
}
function Os-Tap([int]$x,[int]$y) {
    Require-ScreenPoint $x $y
    Require-HostIdle;Require-DeviceIdle
    $focus=Require-Foreground
    $started=[DateTime]::UtcNow.ToString('o')
    $null=Adb-Text @('shell','input','tap',[string]$x,[string]$y)
    return [ordered]@{point=@($x,$y);startedUtc=$started;foreground=$focus}
}
function Measured-State($value){$state=[ordered]@{};foreach($key in @('fingerprint','turn','moves','emeralds','violets','floor','coveredFloor','worldEmeraldRoots','emeraldMemberCells','sleevedEmeraldRoots','sleeveLayersRemaining','flowerCells','grassCells','regulars','powers','mainActions','fixtureActions','fullTurnSweepBridgeValidated')){$state[$key]=$value.$key};return $state}
function Os-Swipe([int]$x1,[int]$y1,[int]$x2,[int]$y2) {
    Require-ScreenPoint $x1 $y1;Require-ScreenPoint $x2 $y2
    Require-HostIdle;Require-DeviceIdle
    $focus=Require-Foreground # The actual focus check immediately precedes input.
    $started=[DateTime]::UtcNow.ToString('o')
    $null=Adb-Text @('shell','input','swipe',[string]$x1,[string]$y1,[string]$x2,[string]$y2,'250')
    return [ordered]@{from=@($x1,$y1);to=@($x2,$y2);milliseconds=250;startedUtc=$started;foreground=$focus}
}

Require-HostIdle
New-Item -ItemType Directory -Path $outputPath | Out-Null
$receipt=[ordered]@{
    status='RUNNING';scope='Level56 only; actual OS void/rejected and guided swipes plus freshly measured model report fields. No checkpoint/power injection, reset, RNG, renderer-idle, profile, approval or Level57 claim.'
    auditId=$auditId;createdUtc=[DateTime]::UtcNow.ToString('o');package=$package;revision=$revision;serial=$Serial
    nativeReplays=$nativePath;nativeReplaySHA256=$nativeSha;definitionSHA256=$definitionSha;firstAuditSHA256=(Get-FileHash -LiteralPath $firstAuditPath -Algorithm SHA256).Hash.ToLowerInvariant();expectedOpening=$openingFingerprint;expectedFirstAfter=$expectedAfter
    counterScope='Current API has automated main/fixture/bridge counters, no manual-action or report-write counter. One accepted manual action is established by fresh command acknowledgements, turn0-to1, one move, exact native fingerprint and all native state fields.'
    idleObservationSeconds=2;normalSpeedObservationSeconds=8;outsideBoardTap=$null;wrongSwipe=$null;guidedSwipe=$null;screenshots=@();error=''
}
try {
    Require-DeviceIdle;$null=Require-Foreground
    $size=(Adb-Text @('shell','wm','size')).text
    $sizes=[regex]::Matches($size,'(?m)(?:Physical|Override) size:\s*(\d+)x(\d+)')
    if($sizes.Count -eq 0 -or $sizes[$sizes.Count-1].Groups[1].Value -ne '900' -or $sizes[$sizes.Count-1].Groups[2].Value -ne '1600') { throw 'Actual Android display size must be 900x1600.' }
    $initial=Fresh-Report 'Initial';Require-FreshOpening $initial
    $script:measuredWidth=[int]$initial.width;$script:measuredHeight=[int]$initial.height
    # The established obstacle introduction policy is not modified by this audit. This bounded idle wait
    # does not establish renderer-idle or focus lifecycle behavior.
    Start-Sleep -Seconds 2
    $before=Fresh-Report 'BeforeWrong';Require-FreshOpening $before
    $receipt.runId=$before.runId;$receipt.before=Measured-State $before
    $receipt.screenshots+=Save-OsScreenshot 'OpeningOs'
    $void=Outside-BoardPoint $before
    $receipt.outsideBoardGeometry=$void
    $receipt.outsideBoardTap=Os-Tap $void.x $void.y
    Start-Sleep -Milliseconds 500
    $outside=Fresh-Report 'AfterOutsideBoard';Require-FreshOpening $outside
    foreach($field in @('fingerprint','turn','moves','emeralds','violets','floor','coveredFloor','worldEmeraldRoots','emeraldMemberCells','sleevedEmeraldRoots','sleeveLayersRemaining','flowerCells','grassCells','regulars','powers','mainActions','fixtureActions','fullTurnSweepBridgeValidated')) {
        if($outside.$field -ne $before.$field) { throw ('Outside-board touch changed measured '+$field+'.') }
    }
    $receipt.outsideBoardConserved=$true
    $wrongFrom=Cell-Point $outside 0 10;$wrongTo=Cell-Point $outside 1 10
    $receipt.wrongSwipe=Os-Swipe $wrongFrom.x $wrongFrom.y $wrongTo.x $wrongTo.y
    Start-Sleep -Milliseconds 600
    $wrong=Fresh-Report 'AfterWrong';Require-FreshOpening $wrong
    foreach($field in @('fingerprint','turn','moves','emeralds','violets','floor','coveredFloor','worldEmeraldRoots','emeraldMemberCells','sleevedEmeraldRoots','sleeveLayersRemaining','flowerCells','grassCells','regulars','powers','mainActions','fixtureActions','fullTurnSweepBridgeValidated')) {
        if($wrong.$field -ne $before.$field) { throw ('The rejected non-guided swipe changed measured '+$field+'.') }
    }
    $receipt.wrongAfter=Measured-State $wrong;$receipt.wrongConserved=$true
    $receipt.screenshots+=Save-OsScreenshot 'AfterWrongOs'
    # Re-read after screenshot overhead and before the next gesture.
    $ready=Fresh-Report 'BeforeGuided';Require-FreshOpening $ready
    if($ready.mainActions -ne $before.mainActions -or $ready.fixtureActions -ne $before.fixtureActions -or $ready.fullTurnSweepBridgeValidated -ne $before.fullTurnSweepBridgeValidated) { throw 'Another action occurred between the two audit gestures.' }
    $receipt.guidedSwipe=Os-Swipe $ready.fromX $ready.fromY $ready.toX $ready.toY
    $wait=[Diagnostics.Stopwatch]::StartNew();$after=$null
    while($wait.Elapsed.TotalSeconds -lt $GuidedTimeoutSeconds) {
        Start-Sleep -Milliseconds 300
        $after=Fresh-Report 'GuidedObserved'
        if($after.turn -eq 1 -and $after.moves -eq $expectedMoves -and $after.fingerprint -eq $expectedAfter) { break }
        if($after.turn -gt 1 -or $after.moves -lt $expectedMoves) { throw 'More than one player command was charged; no automatic recovery was attempted.' }
    }
    if($null -eq $after -or $after.turn -ne 1 -or $after.moves -ne $expectedMoves -or $after.fingerprint -ne $expectedAfter) { throw 'Actual first OS action differs from fresh native first-action state.' }
    foreach($field in $expectedFields.Keys) { if($after.$field -ne $expectedFields[$field]) { throw ('Actual first OS action differs from native measured '+$field+'.') } }
    if($after.mainActions -ne $before.mainActions -or $after.fixtureActions -ne $before.fixtureActions -or $after.fullTurnSweepBridgeValidated -ne $before.fullTurnSweepBridgeValidated) { throw 'The guided gesture changed the frozen automated cohort counters.' }
    # Fingerprint is the settled model result, not a renderer Busy observation.
    # Preserve an additional bounded normal-speed interval for the OS screenshot.
    Start-Sleep -Seconds 8
    $final=Fresh-Report 'AfterGuided'
    foreach($field in @('fingerprint','turn','moves','emeralds','violets','floor','coveredFloor','worldEmeraldRoots','emeraldMemberCells','sleevedEmeraldRoots','sleeveLayersRemaining','flowerCells','grassCells','regulars','powers','mainActions','fixtureActions','fullTurnSweepBridgeValidated')) {
        if($final.$field -ne $after.$field) { throw ('The post-guide observation changed measured '+$field+'.') }
    }
    $receipt.screenshots+=Save-OsScreenshot 'AfterGuidedOs'
    $receipt.guidedAfter=Measured-State $final;$receipt.guidedMatchedNative=$true
    $receipt.status='PASS_LEVEL56_OS_WRONG_AND_GUIDED_INPUT';$receipt.finishedUtc=[DateTime]::UtcNow.ToString('o')
    Write-Json 'Receipt.json' $receipt
    Write-Output ('PASS: '+(Join-Path $outputPath 'Receipt.json'))
    Write-Output 'Level56 remains at turn1 for inspection. The existing Restart helper must be invoked separately to restore fresh manual56.'
} catch {
    $receipt.status='FAIL_LEVEL56_OS_WRONG_AND_GUIDED_INPUT';$receipt.error=$_.Exception.Message
    $receipt.finishedUtc=[DateTime]::UtcNow.ToString('o');Write-Json 'Receipt.json' $receipt
    throw
}
