param(
    [ValidateSet('Status','Run','Restart','Capture','Collect')][string]$Action='Status',
    [ValidatePattern('^[A-Za-z0-9.:-]+$')][string]$Serial='emulator-5554',
    [string]$Adb='E:/AndroidDev/Sdk/platform-tools/adb.exe',
    [string]$OutputDirectory='E:/Projects/Heart_of_the_Rain/Verification/Campaign/Chapter2Reference/Level55Review/Device/Build055B',
    [switch]$PerformFirstSwipe,
    [switch]$RecordAuthoredPlayback,
    [ValidatePattern('^(Natural_[0-9]+)?$')][string]$RecordNaturalFixture='',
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
    if (-not $report -or $report.package -ne $package -or $report.currentLevel -ne 55 -or $report.revision -ne 'level55-vault-turtles-v1') { throw 'Expected the isolated Level55 Vault/Turtle QA package and current revision.' }
    if ($report.error -or $report.status -eq 'FAIL_LEVEL55_ANDROID' -or $report.errors -gt 0 -or $report.exceptions -gt 0) {
        [IO.File]::WriteAllText((Join-Path $outputPath 'FailedReport.json'),($report|ConvertTo-Json -Depth 25),[Text.UTF8Encoding]::new($false))
        throw "Level55 QA failed: $($report.error)"
    }
}
function Save-Report($report) {
    [IO.File]::WriteAllText((Join-Path $outputPath 'ChapterTwoAndroid.json'),($report|ConvertTo-Json -Depth 25),[Text.UTF8Encoding]::new($false))
}
function Screenshot-Os([string]$name) {
    $remote='/sdcard/Level55QA_'+$name+'.png'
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
        throw 'The isolated Level55 app is not in the foreground; no Android input was sent.'
    }
}
function Start-QaRecording([string]$name,$report) {
    $throughFixture=if($report.activeFixture -eq 'Queued_21_Left'){'Multiple_4_5_21_Left'}else{''}
    if($throughFixture){$name+='_AndMultipleLeft'}
    if($name -notmatch '^[A-Za-z0-9_]+$'){throw 'Safe QA recording basename required.'}
    Require-QaForeground
    $existing=((& $Adb -s $Serial shell pidof screenrecord 2>$null)-join '').Trim()
    if($existing){throw 'Another device screen recording exists; it was preserved.'}
    $remote='/sdcard/Level55QA_'+$id+'_'+$name+'.mp4'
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
        $runName='Level55Device_'+$report.runId+'_'+$report.commandId+'.json'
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
if ($report.commandState -in @('RUNNING','WAIT_FIRST_OS55','WAIT_TURTLE_VIDEO','WAIT_CHRONOLOGY_VIDEO','WAIT_POWER_ITEM_VIDEO')) { throw 'An explicit QA command is already running; use Status to inspect it.' }

$id=[Guid]::NewGuid().ToString('N')
[IO.File]::WriteAllText((Join-Path $outputPath ('HostInvocation_'+$id+'.json')),(@{controller=$PSCommandPath;controllerSHA256=(Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant();action=$Action;revision='level55-vault-turtles-v1';allowedLevel=55;utc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json),[Text.UTF8Encoding]::new($false))
if($Action -eq 'Run'){Copy-Item -LiteralPath $PSCommandPath -Destination (Join-Path $outputPath ('HostController_'+$id+'.ps1'))}
$verb=@{Run='run55';Restart='restart55';Capture='capture55'}[$Action]
$command=@{id=$id;command=$verb}|ConvertTo-Json -Compress
$encoded=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($command))
# The fixed private package path is the only command target. The payload is base64.
$remoteCommand="run-as $package sh -c 'printf %s $encoded | base64 -d > files/Level55Command.tmp && mv files/Level55Command.tmp files/Level55Command.json'"
& $Adb -s $Serial shell $remoteCommand | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Unable to submit the isolated Level55 command.' }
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
        (($recording.name -like 'TurtleComponent_*' -or $recording.name -like 'Coverage_*') -and @($report.fixtures|Where-Object {$_.name -eq $recording.fixture}).Count -gt 0) -or
        ($recording.name -like 'PowerItem_*' -and @($report.powerItems|Where-Object {$_.fixture -eq $recording.fixture -and $_.posePassed}).Count -gt 0 -and
            (-not $recording.throughFixture -or @($report.fixtures|Where-Object {$_.name -eq $recording.throughFixture}).Count -gt 0)))) {
        Stop-QaRecording $recording $report;$recording=$null
    }
    if($RecordNaturalFixture -and $Action -eq 'Run' -and -not $recording -and $report.commandState -eq 'RUNNING' -and $report.activeFixture -eq $RecordNaturalFixture -and -not $videoAcknowledged.ContainsKey($RecordNaturalFixture) -and
        -not $videoAcknowledged.ContainsKey('Observed_'+$RecordNaturalFixture) -and @($report.fixtures|Where-Object {$_.name -eq $RecordNaturalFixture}).Count -eq 0) {
        $recording=Start-QaRecording ('Coverage_'+$RecordNaturalFixture+'_ObservedPrefix') $report
        $recording.scope+=' This optional recording starts after the host observes this natural fixture; it is not a before-input/full-route guarantee.'
        $seen=@($report.turtleRolls|Where-Object {$_.fixture -eq $RecordNaturalFixture})
        $recording|Add-Member -NotePropertyName highestObservedActionIndexAtStart -NotePropertyValue $(if($seen.Count){($seen|Measure-Object actionIndex -Maximum).Maximum}else{-1})
        $videoAcknowledged['Observed_'+$RecordNaturalFixture]=$true
    }
    if ($report.commandState -eq 'WAIT_FIRST_OS55' -and -not $swiped) {
        if ($report.turn -ne 0 -or $report.moves -ne 21 -or -not $report.authoredOpening -or $report.fingerprint -ne $report.authoredOpening -or
            $report.fromX -lt 0 -or $report.toX -ge $report.width -or $report.fromY -lt 0 -or $report.toY -ge $report.height) {
            throw 'First OS swipe readiness or published coordinates differ from Level55.'
        }
        Screenshot-Os ('BeforeFirstOs_'+$id)
        if($RecordAuthoredPlayback){$recording=Start-QaRecording 'Authored_NormalSpeed' $report}
        if (-not $PerformFirstSwipe) {
            Write-Output "WAIT_FIRST_OS55 id=$id; adb -s $Serial shell input swipe $($report.fromX) $($report.fromY) $($report.toX) $($report.toY) 250"
            Write-Output 'The controller keeps watching; perform the actual OS swipe manually.'
            $swiped=$true
            continue
        }
        Require-QaForeground
        if($report.firstActionKind -eq 'swap') {
            $touch="input swipe $($report.fromX) $($report.fromY) $($report.toX) $($report.toY) 250"
            & $Adb -s $Serial shell input swipe $report.fromX $report.fromY $report.toX $report.toY 250 | Out-Null
        } elseif($report.firstActionKind -eq 'tap') {
            $touch="input tap $($report.fromX) $($report.fromY)"
            & $Adb -s $Serial shell input tap $report.fromX $report.fromY | Out-Null
        } else {throw 'Native first action must be a real swap or tap.'}
        if($LASTEXITCODE -ne 0){throw 'Actual OS first touch failed.'}
        [IO.File]::WriteAllText((Join-Path $outputPath ('FirstOsTouch_'+$id+'.txt')),$touch,[Text.UTF8Encoding]::new($false))
        $swiped=$true
    }
    if($report.commandState -eq 'WAIT_TURTLE_VIDEO' -and -not $videoAcknowledged.ContainsKey($report.activeFixture)) {
        if($recording){throw 'A labelled Turtle component needs its own recorder.'}
        $recordName=if($report.activeFixture -like 'Natural_*'){'Coverage_'+$report.activeFixture}else{'TurtleComponent_'+$report.activeFixture}
        $recording=Start-QaRecording $recordName $report
        $ready=@{runId=$report.runId;commandId=$id;fixture=$report.activeFixture}|ConvertTo-Json -Compress
        $readyBase64=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($ready))
        & $Adb -s $Serial shell "run-as $package sh -c 'printf %s $readyBase64 | base64 -d > files/TurtleVideoReady.tmp && mv files/TurtleVideoReady.tmp files/TurtleVideoReady.json'"|Out-Null
        if($LASTEXITCODE -ne 0){throw 'Unable to acknowledge actual Turtle component recording.'}
        $videoAcknowledged[$report.activeFixture]=$true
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
        if($Action -eq 'Run' -and (-not $report.automationPassed -or -not $report.firstOsTouchPassed -or
            -not $report.retryPassed -or -not $report.continueStayed55 -or -not $report.manualFresh -or
            $report.turn -ne 0 -or $report.moves -ne 21 -or $report.coins -ne 18 -or $report.crates -ne 10 -or $report.eggs -ne 44 -or $report.carts -ne 2 -or $report.worldTurtles -ne 0 -or $report.deferredTurtles -ne 2 -or $report.worldCoins -ne 0 -or $report.deferredCoins -ne 18 -or $report.worldCrates -ne 0 -or $report.deferredCrates -ne 10 -or
            -not $report.multiActorPassed -or $report.turtlePairSamples -le 0 -or $report.turtlePairFaults -ne 0 -or @($report.routes).Count -ne 3 -or
            -not $report.siblingNoStrikePassed -or @($report.siblingStops).Count -ne $report.siblingStopExecutions -or
            @($report.routes|Where-Object {-not $_.won}).Count -gt 0 -or
            $report.expectedActions -le 0 -or @($report.actions).Count -ne $report.expectedActions -or
            -not $report.turtleCoveragePassed -or -not $report.shellArtPassed -or
            $report.expectedFixtureCases -le 0 -or $report.fixtureCases -ne $report.expectedFixtureCases -or @($report.fixtures).Count -ne $report.fixtureCases -or
            @($report.actorDeliveries).Count -ne $report.expectedMainDeliveries -or
            @($report.turtleClocks).Count -ne $report.requiredTurtleExpectations -or
            @($report.turtleClocks|Where-Object {-not $_.passed}).Count -gt 0 -or
            $report.poseValidatedActivations -ne @($report.turtleRolls).Count -or
            $report.powerItemsRequired -ne $report.expectedItemContacts -or $report.powerItemsValidated -ne $report.powerItemsRequired -or $report.itemFullQueueChecks -ne $report.expectedItemContacts -or
            $report.recordedFixtures.Count -ne $report.expectedVideoFixtures -or
            $report.eggWitnessesRequired -ne $report.expectedEggWitnesses -or $report.eggWitnessesValidated -ne $report.expectedEggWitnesses -or
            $report.motionWitnessesRequired -ne $report.expectedMotionWitnesses -or $report.motionWitnessesValidated -ne $report.expectedMotionWitnesses -or
            $report.gapBirthsRequired -ne $report.expectedGapBirths -or $report.gapBirthsValidated -ne $report.expectedGapBirths -or
            ($report.gapLowerMovingValidated+$report.gapLowerEndpointValidated) -ne $report.gapBirthsValidated -or
            @($report.powerItems|Where-Object {-not $_.posePassed}).Count -gt 0 -or
            $report.cabinetContactsValidated -ne $report.cabinetContactsRequired -or
            $report.cabinetNoHitsValidated -ne $report.cabinetNoHitsRequired -or
            $report.renderWindowsValidated -ne $report.renderWindowsRequired -or
            $report.renderBeforeValidated -ne $report.renderBeforeRequired -or $report.renderAfterValidated -ne $report.renderAfterRequired -or
            $report.cornerRequired -ne $report.expectedCornerWitnesses -or $report.cornerValidated -ne $report.cornerRequired -or ($report.expectedCornerWitnesses -gt 0 -and $report.cornerPairSamples -le 0) -or $report.cornerFaults -ne 0 -or
            $report.chronologyValidated -ne $report.chronologyRequired -or
            $report.powerWorldMotionRequired -ne $report.expectedPowerWorldMotions -or $report.powerWorldMotionValidated -ne $report.powerWorldMotionRequired -or @($report.itemCreationWitnesses).Count -ne $report.expectedItemCreationFacts -or @($report.itemCreationWitnesses|Where-Object {-not $_.rawPassed -or -not $_.compiledPassed}).Count -ne 0 -or $report.vaultFactsRequired -ne $report.expectedVaultFacts -or $report.vaultFactsValidated -ne $report.vaultFactsRequired -or $report.vaultWindowsRequired -ne $report.expectedVaultWindows -or $report.vaultWindowsValidated -ne $report.vaultWindowsRequired -or $report.vaultBeforeValidated -ne $report.vaultBeforeRequired -or $report.vaultAfterValidated -ne $report.vaultAfterRequired -or $report.vaultDoorOpenRequired -ne $report.vaultDoorOpenValidated -or $report.vaultNoHitsRequired -ne $report.vaultNoHitsValidated -or $report.safeMeshSamples -le 0 -or $report.safeRetentionFaults -ne 0 -or $report.reportWritesDuringCommand -ne 0 -or
            @($report.captures|Where-Object {-not $_.encodedAfterCommand -or -not $_.encodedAfterRequiredObservations}).Count -gt 0)) {
            throw 'Current55 clears, independent actors, eggs, source/pose/render contracts or fresh manual restoration are incomplete.'
        }
        Collect-Report $report
        Screenshot-Os ('After'+$Action+'_'+$id)
        Write-Output "$($report.status) currentLevel=$($report.currentLevel) manualFresh=$($report.manualFresh) frames=$($report.frames)"
        exit
    }
}
throw 'The explicit Level55 QA command timed out; the installed QA app and all evidence were preserved.'
} finally {
    if($recording){Stop-QaRecording $recording $report}
}
