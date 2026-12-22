param([Parameter(Mandatory=$true)][string]$ManifestPath)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null=[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]
$null=[Windows.Storage.Streams.IRandomAccessStreamWithContentType,Windows.Storage.Streams,ContentType=WindowsRuntime]
$null=[Windows.Graphics.Imaging.BitmapDecoder,Windows.Graphics.Imaging,ContentType=WindowsRuntime]
$null=[Windows.Graphics.Imaging.SoftwareBitmap,Windows.Graphics.Imaging,ContentType=WindowsRuntime]
$null=[Windows.Media.Ocr.OcrEngine,Windows.Foundation,ContentType=WindowsRuntime]
$null=[Windows.Media.Ocr.OcrResult,Windows.Foundation,ContentType=WindowsRuntime]
$null=[Windows.Globalization.Language,Windows.Globalization,ContentType=WindowsRuntime]
$asyncMethod = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.IsGenericMethod -and $_.GetGenericArguments().Count -eq 1 -and
    $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
} | Select-Object -First 1
function Await-Result($Operation, [Type]$ResultType) {
    $task = $asyncMethod.MakeGenericMethod($ResultType).Invoke($null,@($Operation))
    $task.Wait()
    return $task.Result
}
$manifest = Get-Content -LiteralPath $ManifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage([Windows.Globalization.Language]::new('en-US'))
if ($null -eq $engine) { throw 'Local English OCR unavailable' }
$destination = Join-Path (Split-Path -Parent $ManifestPath) 'LevelMarkerOCR.jsonl'
if (Test-Path -LiteralPath $destination) { throw 'Preserve the existing OCR report' }
$writer = [System.IO.StreamWriter]::new($destination,$false,[System.Text.UTF8Encoding]::new($false))
$count = 0
$hits = 0
try {
    foreach ($source in $manifest.sources) {
        foreach ($frame in $source.frames) {
            $file = Await-Result ([Windows.Storage.StorageFile]::GetFileFromPathAsync($frame.absolute_file)) ([Windows.Storage.StorageFile])
            $stream = Await-Result ($file.OpenReadAsync()) ([Windows.Storage.Streams.IRandomAccessStreamWithContentType])
            $bitmap = $null
            try {
                $decoder = Await-Result ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
                $bitmap = Await-Result ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
                $recognized = Await-Result ($engine.RecognizeAsync($bitmap)) ([Windows.Media.Ocr.OcrResult])
                # Persist only level-marker matches, never unrelated desktop text.
                $found = @([regex]::Matches($recognized.Text,'(?i)\b(?:level|lvl)\s*[:#-]?\s*(\d{1,4})\b') | ForEach-Object {
                    [int]$_.Groups[1].Value
                } | Sort-Object -Unique)
                $record = [ordered]@{source=$source.file;frame=$frame.file;index=$frame.index;position_kind=$source.position_kind;level_markers=$found}
                $writer.WriteLine(($record | ConvertTo-Json -Compress -Depth 5))
                $count++
                if ($found.Count -gt 0) { $hits++ }
                if (($count % 50) -eq 0) {
                    $writer.Flush()
                    [pscustomobject]@{phase='local_level_marker_scan';frames=$count;frames_with_markers=$hits} | ConvertTo-Json -Compress
                }
            } finally {
                if ($null -ne $bitmap) { $bitmap.Dispose() }
                $stream.Dispose()
            }
        }
    }
} finally { $writer.Dispose() }
[pscustomobject]@{phase='complete';frames=$count;frames_with_markers=$hits;report=$destination} | ConvertTo-Json -Compress
