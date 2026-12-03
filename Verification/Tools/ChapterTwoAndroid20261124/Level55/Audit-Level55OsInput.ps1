# Staged verification tool. Parsing this file does not execute ADB.
# Run only after the Level55 controller has explicitly released its ADB lease.
# Uses real OS input plus the existing status55 readback protocol; no reset,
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
$revision='level55-vault-turtles-v1'
$definitionPath=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../../Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L055.json'))
$definition=Get-Content -LiteralPath $definitionPath -Raw -Encoding UTF8|ConvertFrom-Json
if($definition.globalLevel -ne 55 -or $definition.turtleRollVersion -ne 1 -or $definition.movesProposal -ne 21 -or
    $definition.columns -ne 9 -or $definition.rows -ne 10 -or @($definition.activeCells).Count -ne 90 -or
    @($definition.obstacles|Where-Object {$_.family -eq 'millcart'}).Count -ne 0 -or
    @($definition.obstacles|Where-Object {$_.family -eq 'egg' -and $_.hp -eq 1}).Count -ne 44 -or
    $definition.referenceVault.width -ne 5 -or $definition.referenceVault.height -ne 6 -or
    @($definition.referenceVault.payload).Count -ne 30 -or
    @($definition.referenceVault.payload|Where-Object {$_.family -eq 'millcart'}).Count -ne 2 -or
    @($definition.referenceVault.payload|Where-Object {$_.family -eq 'crate' -and $_.hp -eq 3}).Count -ne 10 -or
    @($definition.referenceVault.payload|Where-Object {$_.family -eq 'coin'}).Count -ne 18) { throw 'Expected the qualified90-cell Level55 definition with44eggs and its30-cell deferred Safe payload.' }
$definitionSha=(Get-FileHash -LiteralPath $definitionPath -Algorithm SHA256).Hash.ToLowerInvariant()
$utf8=[Text.UTF8Encoding]::new($false)
$auditId=[Guid]::NewGuid().ToString('N')
if([string]::IsNullOrWhiteSpace($NativeReplays)) {
    $NativeReplays=Join-Path $PSScriptRoot '../../../Campaign/Chapter2Reference/Level55Review/Native/CurrentReplays.json'
}
if([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory=Join-Path $PSScriptRoot ('../../../Campaign/Chapter2Reference/Level55Review/Device/Build055A/OsInput_'+[DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ')+'_'+$auditId.Substring(0,8))
}
$outputPath=[IO.Path]::GetFullPath($OutputDirectory)
$adbPath=[IO.Path]::GetFullPath($Adb)
$nativePath=[IO.Path]::GetFullPath($NativeReplays)
foreach($path in @($outputPath,$adbPath,$nativePath)) {
    if(-not [IO.Path]::GetPathRoot($path).Equals('E:\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Source, output and ADB paths must remain on E:.' }
}
if(-not(Test-Path -LiteralPath $adbPath -PathType Leaf)) { throw 'The requested E: ADB executable is missing.' }
if(-not(Test-Path -LiteralPath $nativePath -PathType Leaf)) { throw 'The current native Level55 replay bundle is missing.' }
if(Test-Path -LiteralPath $outputPath) { throw 'Use a new output directory; this audit never overwrites an earlier review.' }

# Pin the expected real first command to the current native source bundle.
$runs=@((Get-Content -Raw -LiteralPath $nativePath -Encoding UTF8|ConvertFrom-Json).runs|Where-Object {$_.level -eq 55 -and $_.seed -eq 67335})
if($runs.Count -ne 1 -or $runs[0].budget -ne 21 -or @($runs[0].actions).Count -lt 1) { throw 'One current authored-seed Level55 route is required.' }
$first=$runs[0].actions[0]
if($first.kind -ne 'swap' -or [Math]::Abs($first.ax-$first.bx)+[Math]::Abs($first.ay-$first.by) -ne 1 -or
    $first.before -notmatch '^[0-9a-f]{16}$' -or $first.after -notmatch '^[0-9a-f]{16}$') {
    throw 'The authored no-starter Level55 route must begin with a qualified adjacent swap.'
}
$openingFingerprint=[string]$first.before
$firstAuditPath=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../Campaign/Chapter2Reference/Level55Review/Native/FirstActionAudit.json'))
$firstAudit=Get-Content -LiteralPath $firstAuditPath -Raw -Encoding UTF8|ConvertFrom-Json
if($firstAudit.status -ne 'PASS' -or $firstAudit.seed -ne 67335 -or $firstAudit.before -ne $first.before -or $firstAudit.after -ne $first.after) { throw 'Fresh native first-action state audit required.' }
foreach($field in @('coins','crates','eggs','turtles','moves','worldTurtles','deferredTurtles','worldCoins','deferredCoins','worldCrates','deferredCrates','vaultMembers')) { if(-not $firstAudit.PSObject.Properties[$field]) { throw ('Missing currentnative first-action field: '+$field) } }
$expectedFields=@{coins=[int]$firstAudit.coins;crates=[int]$firstAudit.crates;eggs=[int]$firstAudit.eggs;carts=[int]$firstAudit.turtles;
    worldTurtles=[int]$firstAudit.worldTurtles;deferredTurtles=[int]$firstAudit.deferredTurtles;worldCoins=[int]$firstAudit.worldCoins;deferredCoins=[int]$firstAudit.deferredCoins;
    worldCrates=[int]$firstAudit.worldCrates;deferredCrates=[int]$firstAudit.deferredCrates;vaultMembers=[int]$firstAudit.vaultMembers}
$expectedMoves=[int]$firstAudit.moves
if($expectedMoves -ne 20) { throw 'The first native accepted action must cost exactlyone of21moves.' }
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
    if($focus.Count -ne 1 -or $focus[0] -notmatch 'com\.hotr\.chaptertwo20261123/') { throw 'The isolated Level55 activity is not foreground; no gesture was sent.' }
    return $focus[0].Trim()
}
function Require-DeviceIdle {
    $active=(Adb-Text @('shell','pidof','screenrecord','com.android.commands.monkey','uiautomator','scrcpy') -AllowMissing).text.Trim()
    if($active) { throw 'A device recorder or automation process is active; it was preserved.' }
    $pending=Adb-Text @('shell','run-as',$package,'test','-e','files/Level55Command.json') -AllowMissing
    if($pending.exitCode -eq 0) { throw 'A Level55 QA command is already pending; it was preserved.' }
}
function Validate-Report($value,[switch]$OwnPending) {
    $required=@('package','revision','currentLevel','mode','status','error','errors','exceptions','turn','moves','coins','crates','eggs','carts','worldTurtles','deferredTurtles','worldCoins','deferredCoins','worldCrates','deferredCrates','vaultMembers','width','height','columns','rows','activeCells','boardFirstCellX','boardFirstCellY','boardColumnDX','boardColumnDY','boardRowDX','boardRowDY','cellCenters','fromX','fromY','toX','toY','fingerprint','authoredOpening','manualFresh','runId','commandId','commandState','reportWrites','manualActions','automationActions','configSHA256')
    foreach($name in $required) { if($null -eq $value -or -not $value.PSObject.Properties[$name]) { throw ('Missing measured report field: '+$name) } }
    if($value.package -ne $package -or $value.revision -ne $revision -or $value.currentLevel -ne 55 -or $value.mode -ne 'manual' -or $value.configSHA256 -ne $definitionSha) { throw 'Expected the current authored Level55 power-item QA app in manual mode.' }
    if($value.error -or $value.errors -ne 0 -or $value.exceptions -ne 0 -or $value.status -like 'FAIL*') { throw 'The app reports a runtime failure; preserve its evidence before further input.' }
    if($value.width -ne 900 -or $value.height -ne 1600 -or $value.columns -ne 9 -or $value.rows -ne 10 -or $value.activeCells -ne 90 -or @($value.cellCenters).Count -ne 90) { throw 'Expected measured900x1600 9x10/90-cell Level55 projection.' }
    if([Math]::Abs($value.boardColumnDY) -gt .1 -or [Math]::Abs($value.boardRowDX) -gt .1 -or $value.boardColumnDX -lt 45 -or $value.boardRowDY -lt 45 -or [Math]::Abs($value.boardColumnDX-$value.boardRowDY) -gt .1) { throw 'The measured board basis is not the qualified square-cell projection.' }
    foreach($pair in @(@($first.ax,$first.ay,$value.fromX,$value.fromY),@($first.bx,$first.by,$value.toX,$value.toY))) {
        $point=Cell-Point $value $pair[0] $pair[1]
        if([Math]::Abs($point.x-$pair[2]) -gt 1 -or [Math]::Abs($point.y-$pair[3]) -gt 1) { throw 'First native action differs from the actual projected endpoints.' }
    }
    if(@($value.cellCenters|Where-Object {$_.x -lt 0 -or $_.x -ge 9 -or $_.y -lt 0 -or $_.y -ge 10}).Count -ne 0 -or @($value.cellCenters|ForEach-Object { [string]$_.x+','+[string]$_.y }|Select-Object -Unique).Count -ne 90) { throw 'All90 distinct full-board source cells must be measured.' }
    if($value.authoredOpening -ne $openingFingerprint) { throw 'The reported authored opening is not the reviewed native board.' }
    if(-not $OwnPending -and $value.commandState -notin @('','DONE')) { throw 'A QA command is running or rejected; no manual gesture may compete with it.' }
}
function Read-Report {
    $read=Adb-Text @('shell','run-as',$package,'cat','files/ChapterTwoAndroid.json')
    try { return ($read.text|ConvertFrom-Json) } catch { return $null }
}
function Fresh-Report([string]$stage) {
    Require-HostIdle;Require-DeviceIdle
    $old=Read-Report;Validate-Report $old
    $id=[Guid]::NewGuid().ToString('N')
    $command=@{id=$id;command='status55'}|ConvertTo-Json -Compress
    $payload=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($command))
    # Only the existing, no-gameplay status55 protocol in this private package.
    $remote="run-as $package sh -c 'printf %s $payload | base64 -d > files/Level55OsStatus_$id.tmp && mv files/Level55OsStatus_$id.tmp files/Level55Command.json'"
    $null=Adb-Text @('shell',$remote)
    $until=[Diagnostics.Stopwatch]::StartNew();$latest=$null
    while($until.Elapsed.TotalSeconds -lt 9) {
        Start-Sleep -Milliseconds 150
        $latest=Read-Report
        if($null -eq $latest) { continue }
        Validate-Report $latest -OwnPending
        if($latest.runId -ne $old.runId) { throw 'The QA app restarted during readback; do not retry either gesture.' }
        if($latest.commandId -eq $id -and $latest.commandState -eq 'DONE' -and $latest.reportWrites -gt $old.reportWrites) {
            Write-Json ($stage+'.json') $latest
            return $latest
        }
        if($latest.commandId -ne $old.commandId -and $latest.commandId -ne $id) { throw 'Another QA controller acquired the command file during this audit.' }
    }
    throw ('Timed out waiting for a fresh measured '+$stage+' report; no automatic reset or gesture retry was sent.')
}
function Require-FreshOpening($value) {
    Validate-Report $value
    if(-not $value.manualFresh -or $value.turn -ne 0 -or $value.moves -ne 21 -or $value.coins -ne 18 -or $value.crates -ne 10 -or $value.eggs -ne 44 -or $value.carts -ne 2 -or $value.worldTurtles -ne 0 -or $value.deferredTurtles -ne 2 -or $value.worldCoins -ne 0 -or $value.deferredCoins -ne 18 -or $value.worldCrates -ne 0 -or $value.deferredCrates -ne 10 -or $value.vaultMembers -ne 30 -or $value.fingerprint -ne $openingFingerprint) { throw 'The app is not at the untouched authored manual Level55 opening.' }
}
function Save-OsScreenshot([string]$name) {
    $null=Require-Foreground
    $remote='/sdcard/Level55OsInput_'+$auditId+'_'+$name+'.png'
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
    $row=9-$y
    return [pscustomobject]@{x=[int][Math]::Round($report.boardFirstCellX+$x*$report.boardColumnDX+$row*$report.boardRowDX);y=[int][Math]::Round($report.boardFirstCellY+$x*$report.boardColumnDY+$row*$report.boardRowDY)}
}
function Require-ScreenPoint([int]$x,[int]$y) {
    if($script:measuredWidth -le 0 -or $script:measuredHeight -le 0 -or $x -lt 0 -or $x -ge $script:measuredWidth -or $y -lt 0 -or $y -ge $script:measuredHeight) { throw 'The requested OS point is outside the actual measured display; no ignored off-screen input may qualify this audit.' }
}
function Outside-BoardPoint($report) {
    $a=[double]$report.boardColumnDX;$b=[double]$report.boardColumnDY;$c=[double]$report.boardRowDX;$d=[double]$report.boardRowDY
    $det=$a*$d-$b*$c
    if([Math]::Abs($det) -lt .0001) { throw 'The measured board basis is singular.' }
    $originX=[double]$report.boardFirstCellX;$originY=[double]$report.boardFirstCellY
    $row=5.0;$y=[int][Math]::Round($originY+$row*$d)
    $right=$originX+8.5*$a+$row*$c;$left=$originX-.5*$a+$row*$c
    $top=$originY+4*$b-.5*$d
    $candidates=@()
    if($right -lt $report.width-1) { $candidates+=@{x=[int][Math]::Ceiling(($right+$report.width-1)*.5);y=$y;edge='right'} }
    if($left -gt 0) { $candidates+=@{x=[int][Math]::Floor($left*.5);y=$y;edge='left'} }
    if($top -gt 2) { $candidates+=@{x=[int][Math]::Round($originX+4*$a);y=[int][Math]::Floor($top-2);edge='top'} }
    foreach($point in $candidates) {
        if($point.x -lt 0 -or $point.x -ge $report.width -or $point.y -lt 0 -or $point.y -ge $report.height) { continue }
        $dx=$point.x-$originX;$dy=$point.y-$originY
        $virtualX=($dx*$d-$dy*$c)/$det;$virtualY=9-($dy*$a-$dx*$b)/$det
        $cellX=[int][Math]::Round($virtualX);$cellY=[int][Math]::Round($virtualY)
        if($cellX -ge 0 -and $cellX -lt 9 -and $cellY -ge 0 -and $cellY -lt 10) { continue }
        return [pscustomobject]@{x=$point.x;y=$point.y;edge=$point.edge;virtualX=$virtualX;virtualY=$virtualY;roundedCellX=$cellX;roundedCellY=$cellY}
    }
    throw 'No in-screen point outside the actual measured board was established; no outside gesture was sent.'
}
function Os-Tap([int]$x,[int]$y) {
    Require-ScreenPoint $x $y
    Require-HostIdle;Require-DeviceIdle
    $focus=Require-Foreground
    $started=[DateTime]::UtcNow.ToString('o')
    $null=Adb-Text @('shell','input','tap',[string]$x,[string]$y)
    return [ordered]@{point=@($x,$y);startedUtc=$started;foreground=$focus}
}
function Measured-State($value) {
    return [ordered]@{fingerprint=$value.fingerprint;turn=$value.turn;moves=$value.moves;coins=$value.coins;crates=$value.crates;eggs=$value.eggs;carts=$value.carts;worldTurtles=$value.worldTurtles;deferredTurtles=$value.deferredTurtles;worldCoins=$value.worldCoins;deferredCoins=$value.deferredCoins;worldCrates=$value.worldCrates;deferredCrates=$value.deferredCrates;vaultMembers=$value.vaultMembers;manualActions=$value.manualActions;automationActions=$value.automationActions;reportWrites=$value.reportWrites}
}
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
    status='RUNNING';scope='Level55 only; actual OS wrong and guided swipes plus freshly measured model report fields. No checkpoint/power injection, reset, RNG, renderer-idle, profile, approval or Level56 claim.'
    auditId=$auditId;createdUtc=[DateTime]::UtcNow.ToString('o');package=$package;revision=$revision;serial=$Serial
    nativeReplays=$nativePath;nativeReplaySHA256=$nativeSha;definitionSHA256=$definitionSha;firstAuditSHA256=(Get-FileHash -LiteralPath $firstAuditPath -Algorithm SHA256).Hash.ToLowerInvariant();expectedOpening=$openingFingerprint;expectedFirstAfter=$expectedAfter
    idleObservationSeconds=2;normalSpeedObservationSeconds=8;outsideBoardTap=$null;wrongSwipe=$null;guidedSwipe=$null;screenshots=@();error=''
}
try {
    Require-DeviceIdle;$null=Require-Foreground
    $size=(Adb-Text @('shell','wm','size')).text
    $sizes=[regex]::Matches($size,'(?m)(?:Physical|Override) size:\s*(\d+)x(\d+)')
    if($sizes.Count -eq 0 -or $sizes[$sizes.Count-1].Groups[1].Value -ne '900' -or $sizes[$sizes.Count-1].Groups[2].Value -ne '1600') { throw 'Actual Android display size must be 900x1600.' }
    $initial=Fresh-Report 'Initial';Require-FreshOpening $initial
    $script:measuredWidth=[int]$initial.width;$script:measuredHeight=[int]$initial.height
    # The established Safe/Turtle introduction policy is not modified by this audit. This bounded idle wait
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
    foreach($field in @('fingerprint','turn','moves','coins','crates','eggs','carts','worldTurtles','deferredTurtles','worldCoins','deferredCoins','worldCrates','deferredCrates','vaultMembers','manualActions','automationActions')) {
        if($outside.$field -ne $before.$field) { throw ('Outside-board touch changed measured '+$field+'.') }
    }
    $receipt.outsideBoardConserved=$true
    $wrongFrom=Cell-Point $outside 5 9;$wrongTo=Cell-Point $outside 6 9
    $receipt.wrongSwipe=Os-Swipe $wrongFrom.x $wrongFrom.y $wrongTo.x $wrongTo.y
    Start-Sleep -Milliseconds 600
    $wrong=Fresh-Report 'AfterWrong';Require-FreshOpening $wrong
    foreach($field in @('fingerprint','turn','moves','coins','crates','eggs','carts','worldTurtles','deferredTurtles','worldCoins','deferredCoins','worldCrates','deferredCrates','vaultMembers','manualActions','automationActions')) {
        if($wrong.$field -ne $before.$field) { throw ('The rejected non-guided swipe changed measured '+$field+'.') }
    }
    $receipt.wrongAfter=Measured-State $wrong;$receipt.wrongConserved=$true
    $receipt.screenshots+=Save-OsScreenshot 'AfterWrongOs'
    # Re-read after screenshot overhead and before the next gesture.
    $ready=Fresh-Report 'BeforeGuided';Require-FreshOpening $ready
    if($ready.manualActions -ne $before.manualActions -or $ready.automationActions -ne $before.automationActions) { throw 'Another action occurred between the two audit gestures.' }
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
    if($after.manualActions -ne $before.manualActions+1 -or $after.automationActions -ne $before.automationActions) { throw 'The guided gesture must charge exactly one manual action and no automation action.' }
    # Fingerprint is the settled model result, not a renderer Busy observation.
    # Preserve an additional bounded normal-speed interval for the OS screenshot.
    Start-Sleep -Seconds 8
    $final=Fresh-Report 'AfterGuided'
    foreach($field in @('fingerprint','turn','moves','coins','crates','eggs','carts','worldTurtles','deferredTurtles','worldCoins','deferredCoins','worldCrates','deferredCrates','vaultMembers','manualActions','automationActions')) {
        if($final.$field -ne $after.$field) { throw ('The post-guide observation changed measured '+$field+'.') }
    }
    $receipt.screenshots+=Save-OsScreenshot 'AfterGuidedOs'
    $receipt.guidedAfter=Measured-State $final;$receipt.guidedMatchedNative=$true
    $receipt.status='PASS_LEVEL55_OS_WRONG_AND_GUIDED_INPUT';$receipt.finishedUtc=[DateTime]::UtcNow.ToString('o')
    Write-Json 'Receipt.json' $receipt
    Write-Output ('PASS: '+(Join-Path $outputPath 'Receipt.json'))
    Write-Output 'Level55 remains at turn1 for inspection. The existing Restart helper must be invoked separately to restore fresh manual55.'
} catch {
    $receipt.status='FAIL_LEVEL55_OS_WRONG_AND_GUIDED_INPUT';$receipt.error=$_.Exception.Message
    $receipt.finishedUtc=[DateTime]::UtcNow.ToString('o');Write-Json 'Receipt.json' $receipt
    throw
}
