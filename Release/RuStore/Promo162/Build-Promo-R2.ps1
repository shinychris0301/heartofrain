$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = (Resolve-Path (Join-Path $root '../../..')).Path
$cache = Join-Path $project '.verification-cache/Promo162/EditR2'
New-Item -ItemType Directory -Force -Path $cache | Out-Null
$silent = Join-Path $cache 'R2_Silent.mp4'
$sound = Join-Path $cache 'R2_Sound.m4a'
$output = Join-Path $root 'Heart_of_the_Rain_RuStore_29s_R2.mp4'
$endCard = Join-Path $root 'EndCard_R2.mp4'

$openingArt = Join-Path $project 'Unity/Assets/HeartOfTheRain/App/Launch/Art/Opening_Key_Art_R1.png'
$russianLogo = Join-Path $project 'Unity/Assets/HeartOfTheRain/App/Launch/Art/Title_Logo_RU_R1.png'
$cardGraph = "[0:v]scale=1080:1920:flags=lanczos,zoompan=z='min(zoom+0.0005,1.02)':d=1:s=1080x1920:fps=30[bg];[1:v]scale=750:-1:flags=lanczos[logo];[bg][logo]overlay=(W-w)/2:20:shortest=1,fade=t=out:st=1.2:d=0.3,format=yuv420p[card]"
& ffmpeg.exe -hide_banner -loglevel error -y -loop 1 -t 1.5 -i $openingArt -loop 1 -t 1.5 -i $russianLogo -filter_complex $cardGraph -map '[card]' -frames:v 45 -c:v libx264 -preset medium -crf 18 -pix_fmt yuv420p $endCard
if ($LASTEXITCODE -ne 0) { throw "End card failed: $LASTEXITCODE" }

# Source cuts are native Android gameplay, with a short real-device celebration
# from the earlier v159 capture. No board state or rank is synthesized in post.
$segments = @(
    @{ File = 'Raw_Journey_LDPlayer_v173.mp4'; Start = '0.4'; Duration = '1.5'; Style = 'art' },
    @{ File = 'Raw_Story_LDPlayer_v173.mp4'; Start = '0.2'; Duration = '1.0'; Style = 'art' },
    @{ File = 'Raw_Combo_RocketBomb_LDPlayer_v173.mp4'; Start = '4.2'; Duration = '5.5'; Style = 'game' },
    @{ File = 'Raw_RamBooster_LDPlayer_v173.mp4'; Start = '1.8'; Duration = '2.0'; Style = 'game' },
    @{ File = 'Raw_RainbowOrb_Cascade_LDPlayer_v173.mp4'; Start = '1.7'; Duration = '4.5'; Style = 'game' },
    @{ File = 'Raw_GoldSeeker_LDPlayer_v173.mp4'; Start = '1.7'; Duration = '2.5'; Style = 'game' },
    @{ File = 'Raw_SecondCombo_LDPlayer_v173.mp4'; Start = '2.2'; Duration = '3.5'; Style = 'game' },
    @{ File = 'Raw_WinChain_LDPlayer_v173.mp4'; Start = '1.7'; Duration = '3.5'; Style = 'game' },
    @{ File = '../../../Verification/Evidence/Review147/Level2VictoryTransition159.mp4'; Start = '1.4'; Duration = '2.5'; Style = 'victory' },
    @{ File = 'Raw_Home_AfterWin_LDPlayer_v173.mp4'; Start = '0.4'; Duration = '1.0'; Style = 'game' },
    @{ File = 'EndCard_R2.mp4'; Start = '0.0'; Duration = '1.5'; Style = 'game' }
)

$inputs = @()
$filters = @()
for ($i = 0; $i -lt $segments.Count; $i++) {
    $segment = $segments[$i]
    $source = Join-Path $root $segment.File
    if (-not (Test-Path -LiteralPath $source)) { throw "Missing recording: $source" }
    $inputs += @('-i', $source)
    $base = "[${i}:v]trim=start=$($segment.Start):duration=$($segment.Duration),setpts=PTS-STARTPTS,fps=30"
    if ($segment.Style -eq 'victory') { $base += ',crop=720:1280:0:160' }
    $base += ',scale=1080:1920:flags=lanczos'
    if ($segment.Style -eq 'art') { $base += ",zoompan=z='min(zoom+0.0008,1.04)':d=1:s=1080x1920:fps=30" }
    $filters += $base + ",setsar=1[v$i]"
}
$links = ((0..($segments.Count - 1)) | ForEach-Object { "[v$_]" }) -join ''
$graph = ($filters -join ';') + ";${links}concat=n=$($segments.Count):v=1:a=0[outv]"
& ffmpeg.exe -hide_banner -loglevel error -y @inputs -filter_complex $graph -map '[outv]' -an -frames:v 870 -c:v libx264 -preset medium -crf 18 -pix_fmt yuv420p -r 30 $silent
if ($LASTEXITCODE -ne 0) { throw "Video edit failed: $LASTEXITCODE" }

$music = Join-Path $project 'Unity/Assets/HeartOfTheRain/App/Settings/Audio/Village_Settings_Review_Loop.wav'
$audioRoot = Join-Path $project 'Unity/Assets/HeartOfTheRain/M47/Audio'
$cues = @(
    @{ File = 'combo_merge.wav'; Ms = 3200; Gain = '0.7' },
    @{ File = 'combo_blast.wav'; Ms = 4200; Gain = '0.8' },
    @{ File = 'wood_break.wav'; Ms = 4900; Gain = '0.6' },
    @{ File = 'ram_charge.wav'; Ms = 8400; Gain = '0.7' },
    @{ File = 'ram_hit.wav'; Ms = 9200; Gain = '0.8' },
    @{ File = 'orb_spin.wav'; Ms = 10400; Gain = '0.7' },
    @{ File = 'orb_beam.wav'; Ms = 11200; Gain = '0.85' },
    @{ File = 'seeker_launch.wav'; Ms = 15000; Gain = '0.8' },
    @{ File = 'seeker_hit.wav'; Ms = 15900; Gain = '0.7' },
    @{ File = 'combo_merge.wav'; Ms = 17600; Gain = '0.7' },
    @{ File = 'combo_blast.wav'; Ms = 18300; Gain = '0.8' },
    @{ File = 'seeker_launch.wav'; Ms = 20900; Gain = '0.75' },
    @{ File = 'wood_break.wav'; Ms = 22100; Gain = '0.65' },
    @{ File = '../M68Celebration/Audio/Celebration_Win.wav'; Ms = 24000; Gain = '0.75' }
)
$audioInputs = @('-i', $music)
$audioFilters = @('[0:a]atrim=duration=29,asetpts=PTS-STARTPTS,volume=0.32,afade=t=in:st=0:d=0.4,afade=t=out:st=27.8:d=1.2[bed]')
$audioLinks = '[bed]'
for ($i = 0; $i -lt $cues.Count; $i++) {
    $cue = $cues[$i]
    $file = if ($cue.File.StartsWith('../')) { Join-Path $project 'Unity/Assets/HeartOfTheRain/M68Celebration/Audio/Celebration_Win.wav' } else { Join-Path $audioRoot $cue.File }
    if (-not (Test-Path -LiteralPath $file)) { throw "Missing sound cue: $file" }
    $audioInputs += @('-i', $file)
    $index = $i + 1
    $audioFilters += "[${index}:a]aresample=48000,aformat=channel_layouts=stereo,volume=$($cue.Gain),adelay=$($cue.Ms)|$($cue.Ms)[s$i]"
    $audioLinks += "[s$i]"
}
$audioGraph = ($audioFilters -join ';') + ";${audioLinks}amix=inputs=$($cues.Count + 1):duration=first:dropout_transition=0,alimiter=limit=0.92,loudnorm=I=-18:TP=-2:LRA=9[outa]"
& ffmpeg.exe -hide_banner -loglevel error -y @audioInputs -filter_complex $audioGraph -map '[outa]' -t 29 -c:a aac -b:a 192k $sound
if ($LASTEXITCODE -ne 0) { throw "Audio edit failed: $LASTEXITCODE" }

& ffmpeg.exe -hide_banner -loglevel error -y -i $silent -i $sound -map 0:v:0 -map 1:a:0 -c:v copy -c:a copy -movflags +faststart -t 29 $output
if ($LASTEXITCODE -ne 0) { throw "Mux failed: $LASTEXITCODE" }
Write-Output $output
