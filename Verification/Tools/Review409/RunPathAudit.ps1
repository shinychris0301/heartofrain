$ErrorActionPreference='Stop'
foreach($phase in @('FloorReference409Audit','ReferenceLevel4Path258Verification')){
 $out=$env:HOTR_REVIEW409_OUTPUT
 $args='-batchmode -nographics -quit -projectPath "E:\Projects\Heart_of_the_Rain\Unity" -giCustomCacheLocation "E:\HOTR_BuildTemp\Review409\GiCache" -executeMethod HeartOfTheRain.Verification.'+$phase+'.Run -logFile "'+$out+'\'+$phase+'.log"'
 $p=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' -ArgumentList $args -Wait -PassThru -WindowStyle Hidden
 if($p.ExitCode -ne 0){throw ('Native phase failed: '+$phase)}
 'PASS: '+$phase
}