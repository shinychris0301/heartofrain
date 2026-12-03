# Historical G3 auxiliary attempt. It safely declined an empty window-focus
# result and supplied no one-cell motion proof. G4 uses the main controller's
# mandatory before-input handshake for each one-cell case; do not run this.
$ErrorActionPreference='Stop'
$taskRoot='E:\Projects\Heart_of_the_Rain\Verification\Campaign\Chapter2Reference\Level51Review\Turtle51\Device\Build051G3'
$taskAdb='E:\AndroidDev\Sdk\platform-tools\adb.exe'
$taskPkg='com.hotr.chaptertwo20261123'
$taskRun='97fed330ccad45b6b86a03559ce09601'
$taskCommand='acaf309770ce496d8e58bd39ebddb103'
$taskName='OneCell_BothDirections_Context'
$taskRemote='/sdcard/Level51QA_'+$taskCommand+'_'+$taskName+'.mp4'
$taskPid=$null;$taskRecorder=$null;$taskReceipt=$null
function Current-Report {
    try{return (Get-Content -LiteralPath ($taskRoot+'\ChapterTwoAndroid.json') -Raw -Encoding UTF8|ConvertFrom-Json)}catch{return $null}
}
$taskDeadline=[DateTime]::UtcNow.AddMinutes(28)
try {
    do {
        Start-Sleep -Milliseconds 500;$taskReport=Current-Report
        if(-not $taskReport -or $taskReport.runId -ne $taskRun -or $taskReport.commandId -ne $taskCommand){continue}
        if($taskReport.error){throw 'Main controller failed before one-cell recording; no recorder started.'}
        if($taskReport.activeFixture -match '^Competing_PriorFall_') {break}
    }while([DateTime]::UtcNow -lt $taskDeadline)
    if(-not $taskReport -or $taskReport.activeFixture -notmatch '^Competing_PriorFall_'){throw 'Qualified pre-one-cell context did not arrive.'}
    if($taskReport.package -ne $taskPkg -or $taskReport.revision -ne 'level51-turtle-power-v3' -or $taskReport.currentLevel -ne 51){throw 'Wrong isolated review scope.'}
    $taskExisting=((& $taskAdb -s emulator-5554 shell pidof screenrecord 2>$null)-join '').Trim()
    if($taskExisting){throw 'Another actual recorder is active; preserved without interference.'}
    $taskFocus=((& $taskAdb -s emulator-5554 shell dumpsys window windows|Select-String 'mCurrentFocus='|Select-Object -First 1).Line)
    if($taskFocus -notmatch 'com\.hotr\.chaptertwo20261123/'){throw 'QA app is not foreground; no recorder started.'}
    $taskRecorder=Start-Process -FilePath $taskAdb -ArgumentList @('-s','emulator-5554','shell','screenrecord','--bit-rate','4000000','--size','720x1280','--time-limit','180',$taskRemote) -PassThru -WindowStyle Hidden -RedirectStandardOutput ($taskRoot+'\'+$taskName+'.record.stdout.txt') -RedirectStandardError ($taskRoot+'\'+$taskName+'.record.stderr.txt')
    Start-Sleep -Milliseconds 700;$taskPid=((& $taskAdb -s emulator-5554 shell pidof screenrecord)-join '').Trim()
    if($taskPid -notmatch '^\d+$'){throw 'One new actual recorder PID required.'}
    $taskReceipt=[pscustomobject]@{name=$taskName;runId=$taskRun;commandId=$taskCommand;revision=$taskReport.revision;serial='emulator-5554';devicePid=[int]$taskPid;hostPid=$taskRecorder.Id;remote=$taskRemote;startedUtc=[DateTime]::UtcNow.ToString('o');firstContext=$taskReport.activeFixture;expectedComponents=@('OneCell_Item_Left','OneCell_Item_Right');scope='Actual normal-speed Android context clip, beginning before both explicitly labelled one-cell components. No board/input/profile mutation; not a natural-route claim.'}
    Write-Output ('Started one-cell context recording at '+$taskReport.activeFixture)
    $taskStop=[DateTime]::UtcNow.AddSeconds(170)
    do {
        Start-Sleep -Milliseconds 500;$taskReport=Current-Report
        if($taskReport.error){break}
        if(@($taskReport.fixtures|Where-Object {$_.name -eq 'OneCell_Item_Right'}).Count -gt 0){break}
    }while([DateTime]::UtcNow -lt $taskStop)
} finally {
    if($taskPid){
        $taskActive=((& $taskAdb -s emulator-5554 shell pidof screenrecord 2>$null)-join '').Trim()
        if($taskActive -eq $taskPid){& $taskAdb -s emulator-5554 shell kill -2 $taskPid|Out-Null}
        if($taskRecorder){$null=$taskRecorder.WaitForExit(5000)}
        Start-Sleep -Milliseconds 300
        $taskLocal=$taskRoot+'\'+$taskName+'.mp4'; & $taskAdb -s emulator-5554 pull $taskRemote $taskLocal|Out-Null
        if($LASTEXITCODE -ne 0){throw 'One-cell actual video download failed.'}
        $taskReceipt|Add-Member -NotePropertyName stoppedUtc -NotePropertyValue ([DateTime]::UtcNow.ToString('o'))
        $taskReceipt|Add-Member -NotePropertyName sha256 -NotePropertyValue ((Get-FileHash -LiteralPath $taskLocal -Algorithm SHA256).Hash.ToLowerInvariant())
        $taskReceipt|Add-Member -NotePropertyName completedComponents -NotePropertyValue @($taskReport.fixtures|Where-Object {$_.name -in @('OneCell_Item_Left','OneCell_Item_Right')}|ForEach-Object {$_.name})
        $taskReceipt|Add-Member -NotePropertyName mainStatusAtStop -NotePropertyValue $taskReport.status
        [IO.File]::WriteAllText(($taskRoot+'\'+$taskName+'.record.json'),($taskReceipt|ConvertTo-Json -Depth 5),[Text.UTF8Encoding]::new($false))
        Write-Output ('Preserved one-cell context video: '+$taskLocal)
    }
}
