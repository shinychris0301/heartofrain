param(
    [string]$ProjectRoot = 'E:\Projects\Heart_of_the_Rain',
    [string]$TracePath = '',
    [string]$Output = 'E:\Projects\Heart_of_the_Rain\Verification\Evidence\Review263\VioletSecondRefill_CurrentComparison.json'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
if (-not $Output.StartsWith('E:\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Review output must be on E:' }

$reference = Join-Path $ProjectRoot 'Verification\Evidence\MatchVillains237\ADBBlueStacks\Boot_0757f069-1bf9-4f4c-96b0-f49e651e01cc\Screens'
$first = Join-Path $reference '20261109T114257_168589000_BS_L007_R2_RootQ03_1_after.png'
$second = Join-Path $reference '20261109T114310_835515600_BS_L007_R2_RootQ03_2_after.png'
$third = Join-Path $reference '20261109T114323_434390000_BS_L007_R2_RootQ03_3_after.png'
$fourth = Join-Path $reference '20261109T114335_754504300_BS_L007_R2_RootQ03_4_after.png'
if ([string]::IsNullOrWhiteSpace($TracePath)) { $TracePath = Join-Path $ProjectRoot 'Verification\Evidence\Review263\VioletReferenceTrace_Checks.json' }

function Read-LowerRows([string]$Path, [int]$Top = 3) {
    $bitmap = [System.Drawing.Bitmap]::FromFile($Path)
    try {
        if ($bitmap.Width -ne 900 -or $bitmap.Height -ne 1600) { throw "Unexpected reference capture size: $Path" }
        $rows = New-Object System.Collections.Generic.List[string]
        for ($y = $Top; $y -ge 0; $y--) {
            $letters = New-Object char[] 9
            for ($x = 0; $x -lt 9; $x++) {
                $color = $bitmap.GetPixel((90 + 90 * $x), (1270 - 90 * $y))
                if ($color.R -gt 160 -and $color.G -lt 100) { $letters[$x] = 'R' }
                elseif ($color.R -gt 160 -and $color.G -gt 120) { $letters[$x] = 'Y' }
                elseif ($color.G -gt $color.R -and $color.G -gt $color.B) { $letters[$x] = 'G' }
                elseif ($color.B -gt 180 -and $color.G -gt 80 -and $color.R -lt 70) { $letters[$x] = 'B' }
                else { $letters[$x] = 'V' }
            }
            $rows.Add((-join $letters))
        }
        return ($rows -join '/')
    }
    finally { $bitmap.Dispose() }
}

$trace = Get-Content -LiteralPath $tracePath -Raw -Encoding utf8 | ConvertFrom-Json
$referenceFirst = Read-LowerRows $first
$referenceSecond = Read-LowerRows $second
$referenceThird = Read-LowerRows $third 9
$referenceFourth = Read-LowerRows $fourth 9
$candidateFirst = $trace.candidate.steps[0].lowerRows
$candidateSecond = $trace.candidate.steps[1].lowerRows
$left = $referenceSecond.Split('/')
$right = $candidateSecond.Split('/')
$differences = New-Object System.Collections.Generic.List[object]
for ($row = 0; $row -lt 4; $row++) {
    for ($x = 0; $x -lt 9; $x++) {
        if ($left[$row][$x] -ne $right[$row][$x]) {
            $differences.Add([pscustomobject]@{ x = $x; y = 3 - $row; reference = [string]$left[$row][$x]; candidate = [string]$right[$row][$x] })
        }
    }
}

$result = [pscustomobject]@{
    status = if ($referenceFirst -eq $candidateFirst -and @($differences | Where-Object x -ge 3).Count -eq 0) { 'PASS_LOCALIZED_SECOND_REFILL_DIFF' } else { 'REVIEW_REQUIRED' }
    scope = 'Reference capture center-pixel classification and native Unity candidate trace; no game rule changed.'
    referenceFirstSha256 = (Get-FileHash -LiteralPath $first -Algorithm SHA256).Hash
    referenceSecondSha256 = (Get-FileHash -LiteralPath $second -Algorithm SHA256).Hash
    referenceThirdSha256 = (Get-FileHash -LiteralPath $third -Algorithm SHA256).Hash
    referenceFourthSha256 = (Get-FileHash -LiteralPath $fourth -Algorithm SHA256).Hash
    referenceFirstRows = $referenceFirst
    candidateFirstRows = $candidateFirst
    referenceSecondRows = $referenceSecond
    candidateSecondRows = $candidateSecond
    referenceThirdBoard = $referenceThird
    referenceFourthBoard = $referenceFourth
    differences = $differences.ToArray()
}
New-Item -ItemType Directory -Path (Split-Path -Parent $Output) -Force | Out-Null
[System.IO.File]::WriteAllText($Output, ($result | ConvertTo-Json -Depth 5), [System.Text.UTF8Encoding]::new($false))
$result | Select-Object status,referenceFirstRows,referenceSecondRows,candidateSecondRows,@{Name='mismatchCount';Expression={$_.differences.Count}} | Format-List
if ($result.status -ne 'PASS_LOCALIZED_SECOND_REFILL_DIFF') { exit 1 }
