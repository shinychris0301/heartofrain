param(
    [ValidateSet('Status','Run','Restart','Capture','Collect')][string]$Action='Status',
    [ValidatePattern('^[A-Za-z0-9.:-]+$')][string]$Serial='emulator-5554',
    [string]$Adb='E:/AndroidDev/Sdk/platform-tools/adb.exe',
    [string]$OutputDirectory='E:/Projects/Heart_of_the_Rain/Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/Device/Build051G4',
    [switch]$PerformFirstSwipe,
    [switch]$RecordAuthoredPlayback,
    [ValidateRange(10,2400)][int]$TimeoutSeconds=1800
)
$ErrorActionPreference='Stop'
$package='com.hotr.chaptertwo20261123'
if ($PerformFirstSwipe -and $Action -ne 'Run') { throw 'PerformFirstSwipe applies only to the explicit Run action.' }
$outputPath=[IO.Path]::GetFullPath($OutputDirectory)
if (-not $outputPath.StartsWith('E:\',[StringComparison]::OrdinalIgnoreCase)) { throw 'QA output must stay on E:.' }
if (-not (Test-Path -LiteralPath $Adb -PathType Leaf)) { throw 'Pass the installed E: adb path with -Adb.' }
New-Item -ItemType Directory -Path $outputPath -Force | Out-Null

function Read-Report {
    $raw=(& $Adb -s $Serial shell run-as $package cat files/ChapterTwoAndroid.json 2>$null) -join "`n"
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($raw)) { return $null }
    try { return ($raw | ConvertFrom-Json) } catch { return $null }
}
function Check-Report($report) {
    if (-not $report -or $report.package -ne $package -or $report.currentLevel -ne 51 -or $report.revision -ne 'level51-turtle-power-v3') { throw 'Expected the new Turtle power-item Level51 QA package; Build051D/E/F2 reports are historical baselines.' }
    if ($report.error -or $report.status -eq 'FAIL_LEVEL51_ANDROID' -or $report.errors -gt 0 -or $report.exceptions -gt 0) {
        [IO.File]::WriteAllText((Join-Path $outputPath 'FailedReport.json'),($report|ConvertTo-Json -Depth 25),[Text.UTF8Encoding]::new($false))
        throw "Level51 QA failed: $($report.error)"
    }
}
function Save-Report($report) {
    [IO.File]::WriteAllText((Join-Path $outputPath 'ChapterTwoAndroid.json'),($report|ConvertTo-Json -Depth 25),[Text.UTF8Encoding]::new($false))
}
function Screenshot-Os([string]$name) {
    $remote='/sdcard/Level51QA_'+$name+'.png'
    & $Adb -s $Serial shell screencap -p $remote | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Independent Android screenshot failed.' }
    & $Adb -s $Serial pull $remote (Join-Path $outputPath ($name+'.png')) | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Independent Android screenshot download failed.' }
}
function Require-QaForeground {
    $focus=(& $Adb -s $Serial shell dumpsys window windows | Select-String 'mCurrentFocus=' | Select-Object -First 1).Line
    if ([string]::IsNullOrWhiteSpace($focus)) {
        $focus=(& $Adb -s $Serial shell dumpsys activity activities | Select-String 'topResumedActivity=|mResumedActivity:' | Select-Object -First 1).Line
    }
    if ($focus -notmatch 'com\.hotr\.chaptertwo20261123/') {
        throw 'The isolated Level51 app is not in the foreground; no Android input was sent.'
    }
}
function Start-QaRecording([string]$name,$report) {
    $throughFixture=if($report.activeFixture -eq 'Queued_21_Left'){'Multiple_4_5_21_Left'}else{''}
    if($throughFixture){$name+='_AndMultipleLeft'}
    if($name -notmatch '^[A-Za-z0-9_]+$'){throw 'Safe QA recording basename required.'}
    Require-QaForeground
    $existing=((& $Adb -s $Serial shell pidof screenrecord 2>$null)-join '').Trim()
    if($existing){throw 'Another device screen recording exists; it was preserved.'}
    $remote='/sdcard/Level51QA_'+$id+'_'+$name+'.mp4'
    $process=Start-Process -FilePath $Adb -ArgumentList @('-s',$Serial,'shell','screenrecord','--bit-rate','4000000','--size','720x1280','--time-limit','180',$remote) -PassThru -WindowStyle Hidden -RedirectStandardOutput (Join-Path $outputPath ($name+'.record.stdout.txt')) -RedirectStandardError (Join-Path $outputPath ($name+'.record.stderr.txt'))
    Start-Sleep -Milliseconds 700
    $devicePid=((& $Adb -s $Serial shell pidof screenrecord)-join '').Trim()
    if($devicePid -notmatch '^\d+$'){throw 'One actual QA recorder PID required.'}
    return [pscustomobject]@{name=$name;remote=$remote;devicePid=[int]$devicePid;hostPid=$process.Id;startedUtc=[DateTime]::UtcNow.ToString('o');runId=$report.runId;commandId=$id;fixture=$report.activeFixture;throughFixture=$throughFixture;revision=$report.revision;scope='Actual normal-speed Android recording. When throughFixture is set, the same recorder spans the following named components before stopping. Recorder overhead is separate from unrecorded cases.'}
}
function Stop-QaRecording($recording,$report) {
    $active=((& $Adb -s $Serial shell pidof screenrecord 2>$null)-join '').Trim()
    if($active -eq [string]$recording.devicePid){& $Adb -s $Serial shell kill -2 $recording.devicePid|Out-Null}
    $process=Get-Process -Id $recording.hostPid -ErrorAction SilentlyContinue
    if($process){$null=$process.WaitForExit(5000)}
    Start-Sleep -Milliseconds 300
    $local=Join-Path $outputPath ($recording.name+'.mp4')
    & $Adb -s $Serial pull $recording.remote $local|Out-Null
    if($LASTEXITCODE -ne 0 -or -not(Test-Path -LiteralPath $local)){throw 'QA recording retrieval failed.'}
    $recording|Add-Member -NotePropertyName stoppedUtc -NotePropertyValue ([DateTime]::UtcNow.ToString('o'))
    $recording|Add-Member -NotePropertyName sha256 -NotePropertyValue ((Get-FileHash -LiteralPath $local).Hash.ToLowerInvariant())
    $recording|Add-Member -NotePropertyName automationActionsAtStop -NotePropertyValue $report.automationActions
    $recording|Add-Member -NotePropertyName chronologyValidatedAtStop -NotePropertyValue $report.chronologyValidated
    $recording|Add-Member -NotePropertyName powerItemsValidatedAtStop -NotePropertyValue $report.powerItemsValidated
    $completedNames=[string[]]@($report.fixtures|ForEach-Object {$_.name})
    $firstSpan=[Array]::IndexOf($completedNames,[string]$recording.fixture)
    $lastSpan=if($recording.throughFixture){[Array]::IndexOf($completedNames,[string]$recording.throughFixture)}else{$firstSpan}
    $spanned=if($firstSpan -ge 0 -and $lastSpan -ge $firstSpan){@($completedNames[$firstSpan..$lastSpan])}else{@()}
    $recording|Add-Member -NotePropertyName completedComponentSpan -NotePropertyValue $spanned
    [IO.File]::WriteAllText((Join-Path $outputPath ($recording.name+'.record.json')),($recording|ConvertTo-Json -Depth 5),[Text.UTF8Encoding]::new($false))
}
function Collect-Report($report) {
    Save-Report $report
    if ($Action -eq 'Run' -and $report.automationPassed -and $report.runId -match '^[A-Za-z0-9]+$' -and $report.commandId -match '^[A-Za-z0-9]+$') {
        $runName='Level51Device_'+$report.runId+'_'+$report.commandId+'.json'
        $runJson=(& $Adb -s $Serial shell run-as $package cat ('files/'+$runName) 2>$null) -join "`n"
        if ($LASTEXITCODE -eq 0 -and $runJson) {
            [IO.File]::WriteAllText((Join-Path $outputPath $runName),$runJson,[Text.UTF8Encoding]::new($false))
        }
    }
    # Direct native stdout redirection preserves PNG bytes in Windows PowerShell.
    foreach ($name in @($report.screenshots)) {
        if ($name -notmatch '^[A-Za-z0-9_.-]+\.png$') { throw 'Unexpected QA screenshot basename.' }
        $arguments=@('-s',$Serial,'exec-out','run-as',$package,'cat',('files/'+$name))
        $transfer=Start-Process -FilePath $Adb -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden `
            -RedirectStandardOutput (Join-Path $outputPath $name) -RedirectStandardError (Join-Path $outputPath ($name+'.transfer.txt'))
        if ($transfer.ExitCode -ne 0) { throw "Unable to collect QA screenshot $name" }
    }
}

$report=Read-Report
Check-Report $report
if ($Action -eq 'Status') { Save-Report $report; $report|ConvertTo-Json -Depth 25; exit }
if ($Action -eq 'Collect') { Collect-Report $report; Screenshot-Os 'CurrentOs'; $report|ConvertTo-Json -Depth 25; exit }
if ($report.commandState -in @('RUNNING','WAIT_FIRST_OS51','WAIT_CHRONOLOGY_VIDEO','WAIT_POWER_ITEM_VIDEO')) { throw 'An explicit QA command is already running; use Status to inspect it.' }

$id=[Guid]::NewGuid().ToString('N')
[IO.File]::WriteAllText((Join-Path $outputPath ('HostInvocation_'+$id+'.json')),(@{controller=$PSCommandPath;controllerSHA256=(Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant();action=$Action;revision='level51-turtle-power-v3';allowedLevel=51;utc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json),[Text.UTF8Encoding]::new($false))
if($Action -eq 'Run'){Copy-Item -LiteralPath $PSCommandPath -Destination (Join-Path $outputPath ('HostController_'+$id+'.ps1'))}
$verb=@{Run='run51';Restart='restart51';Capture='capture51'}[$Action]
$command=@{id=$id;command=$verb}|ConvertTo-Json -Compress
$encoded=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($command))
# The fixed private package path is the only command target. The payload is base64.
$remoteCommand="run-as $package sh -c 'printf %s $encoded | base64 -d > files/Level51Command.tmp && mv files/Level51Command.tmp files/Level51Command.json'"
& $Adb -s $Serial shell $remoteCommand | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Unable to submit the isolated Level51 command.' }
[IO.File]::WriteAllText((Join-Path $outputPath ('Command_'+$id+'.json')),$command,[Text.UTF8Encoding]::new($false))
$deadline=[DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
$swiped=$false
$recording=$null
$videoAcknowledged=@{}
try {
while ([DateTime]::UtcNow -lt $deadline) {
    Start-Sleep -Milliseconds 500
    $report=Read-Report
    if (-not $report) { continue }
    Check-Report $report
    Save-Report $report
    if ($report.commandId -ne $id) { continue }
    if($recording -and (($recording.name -eq 'Authored_NormalSpeed' -and @($report.routes).Count -ge 1) -or
        ($recording.name -like 'Component_*' -and $report.chronologyValidated -gt 0) -or
        ($recording.name -like 'PowerItem_*' -and @($report.powerItems|Where-Object {$_.fixture -eq $recording.fixture -and $_.posePassed}).Count -gt 0 -and
            (-not $recording.throughFixture -or @($report.fixtures|Where-Object {$_.name -eq $recording.throughFixture}).Count -gt 0)))) {
        Stop-QaRecording $recording $report;$recording=$null
    }
    if ($report.commandState -eq 'WAIT_FIRST_OS51' -and -not $swiped) {
        if ($report.turn -ne 0 -or $report.moves -ne 23 -or -not $report.authoredOpening -or $report.fingerprint -ne $report.authoredOpening -or
            $report.fromX -lt 0 -or $report.toX -ge $report.width -or $report.fromY -lt 0 -or $report.toY -ge $report.height) {
            throw 'First OS swipe readiness or published coordinates differ from Level51.'
        }
        Screenshot-Os ('BeforeFirstOs_'+$id)
        if($RecordAuthoredPlayback){$recording=Start-QaRecording 'Authored_NormalSpeed' $report}
        if (-not $PerformFirstSwipe) {
            Write-Output "WAIT_FIRST_OS51 id=$id; adb -s $Serial shell input swipe $($report.fromX) $($report.fromY) $($report.toX) $($report.toY) 250"
            Write-Output 'The controller keeps watching; perform the actual OS swipe manually.'
            $swiped=$true
            continue
        }
        $swipe="input swipe $($report.fromX) $($report.fromY) $($report.toX) $($report.toY) 250"
        Require-QaForeground
        & $Adb -s $Serial shell input swipe $report.fromX $report.fromY $report.toX $report.toY 250 | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'The actual OS guided swipe failed.' }
        [IO.File]::WriteAllText((Join-Path $outputPath ('FirstOsSwipe_'+$id+'.txt')),$swipe,[Text.UTF8Encoding]::new($false))
        $swiped=$true
    }
    if($report.commandState -eq 'WAIT_CHRONOLOGY_VIDEO' -and -not $videoAcknowledged.ContainsKey($report.activeFixture)) {
        if($recording){throw 'Chronology recorder must be separate from the natural route recording.'}
        $recording=Start-QaRecording ('Component_'+$report.activeFixture) $report
        $ready=@{runId=$report.runId;commandId=$id;fixture=$report.activeFixture}|ConvertTo-Json -Compress
        $readyBase64=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($ready))
        & $Adb -s $Serial shell "run-as $package sh -c 'printf %s $readyBase64 | base64 -d > files/ChronologyVideoReady.tmp && mv files/ChronologyVideoReady.tmp files/ChronologyVideoReady.json'"|Out-Null
        if($LASTEXITCODE -ne 0){throw 'Unable to acknowledge actual chronology recording.'}
        $videoAcknowledged[$report.activeFixture]=$true
    }
    if($report.commandState -eq 'WAIT_POWER_ITEM_VIDEO' -and -not $videoAcknowledged.ContainsKey($report.activeFixture)) {
        if($recording){throw 'Each power-item component requires its own isolated actual recording.'}
        $recording=Start-QaRecording ('PowerItem_'+$report.activeFixture) $report
        $ready=@{runId=$report.runId;commandId=$id;fixture=$report.activeFixture}|ConvertTo-Json -Compress
        $readyBase64=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($ready))
        & $Adb -s $Serial shell "run-as $package sh -c 'printf %s $readyBase64 | base64 -d > files/PowerItemVideoReady.tmp && mv files/PowerItemVideoReady.tmp files/PowerItemVideoReady.json'"|Out-Null
        if($LASTEXITCODE -ne 0){throw 'Unable to acknowledge actual power-item component recording.'}
        $videoAcknowledged[$report.activeFixture]=$true
    }
    if ($report.commandState -eq 'DONE') {
        if ($Action -eq 'Run' -and (-not $report.automationPassed -or -not $report.firstOsSwipePassed -or
            -not $report.retryPassed -or -not $report.continueStayed51 -or -not $report.manualFresh -or $report.turn -ne 0 -or
            @($report.routes).Count -ne 3 -or $report.expectedActions -le 0 -or @($report.actions).Count -ne $report.expectedActions -or
            -not $report.turtleCoveragePassed -or -not $report.lowerRowMatchPassed -or -not $report.directPowerBodyPassed -or -not $report.naturalDirectPowerBodyPassed -or
            -not $report.leftRollPassed -or -not $report.rightRollPassed -or -not $report.shellArtPassed -or
            -not $report.oneCellComponentPassed -or
            $report.poseValidatedActivations -ne @($report.turtleRolls).Count -or
            $report.fixtureCases -le 0 -or @($report.fixtures).Count -ne $report.fixtureCases -or
            $report.naturalRepresentativeCaptures -ne 3 -or $report.barrierRepresentativeCaptures -lt 9)) { throw 'Revised Level51 clears, distinct Turtle contacts/poses, representative captures, component contracts or manual-restoration evidence is incomplete.' }
        if($Action -eq 'Run' -and ($report.chronologyRequired -le 0 -or $report.chronologyValidated -ne $report.chronologyRequired)) {throw 'Actual existing-gem fall/rehit chronology component evidence is incomplete.'}
        if($Action -eq 'Run' -and ($report.powerItemsRequired -le 0 -or $report.powerItemsValidated -ne $report.powerItemsRequired -or $report.powerItemVideos -lt 6 -or
            @($report.powerItems|Where-Object {-not $_.posePassed}).Count -gt 0)) {throw 'Exact consumed power-item contacts, detached activations, continued visible rolls or six representative videos are incomplete.'}
        if($Action -eq 'Run' -and ($report.itemPrefixDeferrals -le 0 -or $report.itemFullQueueChecks -ne $report.powerItemsRequired)){throw 'Actual swap-prefix deferral/full item-queue validation coverage is incomplete.'}
        if($Action -eq 'Run' -and ($report.oneCellVideoHandshakes -ne 2 -or $report.reportWritesDuringCommand -ne 0 -or
            @($report.captures|Where-Object {-not $_.encodedAfterCommand}).Count -gt 0)){throw 'Both before-input one-cell recordings and deferred diagnostic persistence are required.'}
        if($Action -eq 'Run' -and @($report.powerItems|Where-Object {$_.payloadHoldFor -gt .045 -and $_.seenHeldStartup -and $_.seenResumedPayload -and $_.videoRecorded}).Count -eq 0) {throw 'Actual held-charge/resumed-payload component video evidence is incomplete.'}
        Collect-Report $report
        Screenshot-Os ('After'+$Action+'_'+$id)
        Write-Output "$($report.status) currentLevel=$($report.currentLevel) manualFresh=$($report.manualFresh) frames=$($report.frames)"
        exit
    }
}
throw 'The explicit Level51 QA command timed out; the installed QA app and all evidence were preserved.'
} finally {
    if($recording){Stop-QaRecording $recording $report}
}
