$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$output = Join-Path $root 'Heart_of_the_Rain_RuStore_28s_Draft.mp4'

# Source times refer to unmodified Android screen recordings from the realme phone.
$segments = @(
    @{ File = 'Raw_Home_Realme_v173.mp4'; Start = '0.5'; Duration = '3.0' },
    @{ File = 'Raw_Journey_Realme_v173.mp4'; Start = '0.5'; Duration = '2.5' },
    @{ File = 'Raw_Story_Realme_v173.mp4'; Start = '0.5'; Duration = '2.5' },
    @{ File = 'Raw_Rankings_Realme_v173.mp4'; Start = '0.5'; Duration = '1.5' },
    @{ File = 'Raw_Gameplay_Rocket_Realme_v173.mp4'; Start = '0.0'; Duration = '2.0' },
    @{ File = 'Raw_Gameplay_Rocket_Realme_v173.mp4'; Start = '46.0'; Duration = '4.0' },
    @{ File = 'Raw_Gameplay_Boosters_Realme_v173.mp4'; Start = '1.5'; Duration = '2.5' },
    @{ File = 'Raw_Gameplay_Boosters_Realme_v173.mp4'; Start = '26.0'; Duration = '2.5' },
    @{ File = 'Raw_Gameplay_OrbCreation_Realme_v173.mp4'; Start = '1.0'; Duration = '3.5' },
    @{ File = 'Raw_Gameplay_OrbActivation_Realme_v173.mp4'; Start = '1.5'; Duration = '4.0' }
)

$inputs = @()
$filters = @()
for ($i = 0; $i -lt $segments.Count; $i++) {
    $segment = $segments[$i]
    $source = Join-Path $root $segment.File
    if (-not (Test-Path -LiteralPath $source)) { throw "Missing recording: $source" }
    $inputs += @('-i', $source)
    $filters += "[${i}:v]trim=start=$($segment.Start):duration=$($segment.Duration),setpts=PTS-STARTPTS,fps=30,scale=864:1920:flags=lanczos,pad=1080:1920:108:0:color=0x0d263c,setsar=1[v$i]"
}
$links = ((0..($segments.Count - 1)) | ForEach-Object { "[v$_]" }) -join ''
$graph = ($filters -join ';') + ";${links}concat=n=$($segments.Count):v=1:a=0[outv]"

& ffmpeg.exe -hide_banner -y @inputs -filter_complex $graph -map '[outv]' -an -c:v libx264 -preset medium -crf 19 -pix_fmt yuv420p -r 30 -movflags +faststart $output
if ($LASTEXITCODE -ne 0) { throw "ffmpeg failed with exit code $LASTEXITCODE" }
Write-Output $output
