param(
    [Parameter(Mandatory=$true)] [string]$Destination,
    [int[]]$Levels = (151..300),
    [switch]$StandardOnly,
    [string]$Prefix = 'Level'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead("$PSScriptRoot/CurrentRoutes.zip")
try {
    foreach ($entry in $zip.Entries) {
        if ($entry.FullName -notmatch '^Level(\d{3})(-\d+)?\.json$') { throw "Unexpected replay entry $($entry.FullName)" }
        $number = [int]$Matches[1]
        if ($number -notin $Levels -or ($StandardOnly -and $Matches[2])) { continue }
        $target = Join-Path $Destination ($Prefix + $entry.Name.Substring(5))
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$target,$true)
    }
} finally { $zip.Dispose() }
