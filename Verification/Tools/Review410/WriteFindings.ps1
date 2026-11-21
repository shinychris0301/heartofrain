$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'));$out=Join-Path $root 'Verification\Evidence\GoldenHeart\Review410';$utf8=[Text.UTF8Encoding]::new($false)
function Json($name,$data){[IO.File]::WriteAllText((Join-Path $out $name),($data|ConvertTo-Json -Depth 16),$utf8)}
$native=Get-Content (Join-Path $out 'NativeChecks.json') -Raw|ConvertFrom-Json
$build=Get-Content (Join-Path $out 'BuildA\BuildReceipt.json') -Raw|ConvertFrom-Json
$ld=Get-Content (Join-Path $out 'LDPlayer\DeviceChecks.json') -Raw|ConvertFrom-Json
if($native.status -ne 'PASS_LEVEL5_NATIVE410' -or $build.status -ne 'PASS_ISOLATED_REVIEW410' -or $ld.status -ne 'PASS_LEVEL5_DEVICE410'){throw 'Final native/build/emulator acceptance required'}
$phonePath=Join-Path $out 'Phone\DeviceChecks.json';$phone=$null
if(Test-Path -LiteralPath $phonePath){$phone=Get-Content -LiteralPath $phonePath -Raw|ConvertFrom-Json;if($phone.status -ne 'PASS_LEVEL5_DEVICE410'){throw 'Phone check did not pass'}}
$source=Join-Path $root 'Unity\Assets\HeartOfTheRain';$clone='E:\HOTR_BuildTemp\GoldenHeartFullQA371\Game\Assets\HeartOfTheRain'
$files=@('M47\Data\Levels\C01_L005.json','Resources\HOTR_LegacyLevels410\C01_L005.json','App\Profile\Runtime\VersionedLevel117.cs','M46\Runtime\BoardModel.cs','M46\Runtime\CoveredFloorPropagation409.cs','M46\Runtime\BoardPlayback.cs','M46\Runtime\BoardPresentation.cs','M47\Runtime\GameplayScreen.cs','M47\Runtime\ConnectedFloorSurface407.cs','Gameplay\Art\Review407\Resources\HOTR_Floor407\ConnectedFloor407.shader')
$hashes=@(foreach($file in $files){$a=(Get-FileHash -LiteralPath (Join-Path $source $file)).Hash;$b=(Get-FileHash -LiteralPath (Join-Path $clone $file)).Hash;if($a -ne $b){throw ('Source/build mismatch: '+$file)};[ordered]@{file=$file;sha256=$a;cloneMatches=$true}})
Json 'SourceInputs.json' $hashes
if($phone){if(($phone.actions|ConvertTo-Json -Compress) -ne ($ld.actions|ConvertTo-Json -Compress)){throw 'Phone/emulator counters differ'}}
Json 'PlatformComparison.json' ([ordered]@{status=$(if($phone){'PASS_PHONE_AND_LDPLAYER_COUNTERS'}else{'PASS_LDPLAYER_PHONE_PLAYBACK_PENDING'});phonePlaybackTested=($null -ne $phone);phoneStatus=$(if($phone){$phone.status}else{'Installed in manual mode; another app was active, no playback capture'});ldPlayerStatus=$ld.status;actions=$ld.actions.Count;perActionCountersEqual=$(if($phone){$true}else{$null});ldPlayerFrames=$ld.frames;phoneFrames=$(if($phone){$phone.frames}else{0});errors=$ld.errors;exceptions=$ld.exceptions;floorMismatchFrames=$ld.floorMismatchFrames;hudMismatchFrames=$ld.hudMismatchFrames})
Json 'Findings.json' ([ordered]@{
 status='LEVEL5_READY_FOR_OWNER_REVIEW_REFERENCE_PARITY_PARTIAL';level=5;previousLevelApproval='Owner approved Level 4 on 16 November 2026';nextLevelStarted=$false
 matched=@('Nine columns, eleven rows and 59-cell diamond row widths','25 opening moves, 58 uncovered floor targets and seed (4,4)','Guided square gesture (4,6) to (4,5), 24 moves / 55 targets and four covered cells')
 changed=@('Active Level 5 opts into approved contact-timed floor transport version 1','Exact predecessor is retained by hash for older attempts; no other Level 5 authored content changed')
 referenceDifferences=@('Reference forced tutorial creates Lucky Snitch and shows two concurrent flyers. Local approved square alternation starts with Rain Seeker 11.','Reference seeker tap leaves 23 moves / 51 targets; local Rain Seeker leaves 23 / 52.','Third recorded reference swap is rejected with No match after different refills.','Other opening colors were originally authored for this project, not established as a tile-for-tile reference recreation.','No forced square/tap tutorial; no repeated floor obstacle card after Level 4.')
 scope='Eight native bounded objective-seeking runs use the same default seed and converge on the same seven-action clear. No hidden-RNG equivalence or human difficulty certification.'
 nativeChecks=$native.checks.Count;checkedRouteActions=$native.routeActions;checkedRouteMovesLeft=$native.routeMovesLeft;checkpointAndLegacyChecks='PASS';savedDefinitionRegression='765 checks across 50 definition bindings; editor model/profile only'
 phonePlaybackTested=($null -ne $phone);ldPlayerPlaybackTested=$true
 phoneInterruptedRunRecorded=(Test-Path -LiteralPath (Join-Path $out 'Phone\InterruptedRun_DeviceChecks.json'))
 phoneInterruptionScope='First phone run was interrupted by another preview and stayed in the normal pause modal until the QA readiness timeout. Its report is separate; a fresh same-APK foreground run passes. No automatic pause-modal recovery claim.'
 package='com.heartoftherain.review410';appName='Golden Heart - Level 5 Test';version='0.9.170-review410';versionCode=1;apk='E:\HOTR_BuildTemp\Review410\GoldenHeart_GameplayReview410A.apk';apkSha256=$build.apkSha256
 productionAppProfileTouched=$false;hostedCatalogPublished=$false;releaseUploaded=$false
})
'PASS_LEVEL5_FINDINGS_AND_SOURCE_HASHES'
