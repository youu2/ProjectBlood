param([string]$Editor)
$ErrorActionPreference = 'Stop'
if ((git branch --show-current) -ne 'Al-autonomous-development') { throw 'Wrong development branch' }

$root = Get-Item -LiteralPath (Split-Path $PSScriptRoot)
$build = Join-Path $root.FullName 'Build'
function Get-DemoPackages {
    foreach ($dir in Get-ChildItem -LiteralPath $build -Directory) {
        if ($dir.Name -notmatch '^\d{8}-\d{6}-\d{3}-[a-f0-9]{7,40}$' -or
            ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)) { continue }
        $manifest = Join-Path $dir.FullName 'build-info.json'
        $exe = Join-Path $dir.FullName 'ProjectBlood.exe'
        if (!(Test-Path -LiteralPath $manifest -PathType Leaf) -or !(Test-Path -LiteralPath $exe -PathType Leaf)) { continue }
        try { $info = Get-Content -LiteralPath $manifest -Raw -Encoding UTF8 | ConvertFrom-Json }
        catch { Write-Warning "Skipping unreadable manifest: $manifest"; continue }
        if ($info.task -eq 'Build' -and $info.id -eq $dir.Name -and
            $info.exeSha256 -eq (Get-FileHash -LiteralPath $exe).Hash) { $dir }
    }
}

& "$PSScriptRoot\Blood.ps1" -Task Build -Editor $Editor | Tee-Object -Variable output
if ((Get-Item -LiteralPath $build).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Linked Build directory: cleanup skipped' }
$packages = @(Get-DemoPackages | Sort-Object Name -Descending)
if (!$packages.Count -or $output[-1] -ne (Join-Path $packages[0].FullName 'ProjectBlood.exe')) {
    throw 'New build not verified as latest: cleanup skipped'
}
# Optional fixed-route entry uses the same executable with a separate save profile.
$clinic = Join-Path $packages[0].FullName 'Clinic01.cmd'
@('@echo off', 'start "" /D "%~dp0" "%~dp0ProjectBlood.exe" -pbClinic') | Set-Content -LiteralPath $clinic -Encoding ASCII
$traxus = Join-Path $packages[0].FullName 'Traxus02.cmd'
@('@echo off', 'start "" /D "%~dp0" "%~dp0ProjectBlood.exe" -pbTraxus') | Set-Content -LiteralPath $traxus -Encoding ASCII
$arachne = Join-Path $packages[0].FullName 'Arachne03.cmd'
@('@echo off', 'start "" /D "%~dp0" "%~dp0ProjectBlood.exe" -pbArachne') | Set-Content -LiteralPath $arachne -Encoding ASCII
foreach ($old in ($packages | Select-Object -Skip 5)) {
    $target = Get-Item -LiteralPath $old.FullName
    if ($target.Parent.FullName -ne $build -or ($target.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
        (Get-ChildItem -LiteralPath $target.FullName -Force -Recurse -Attributes ReparsePoint | Select-Object -First 1)) {
        Write-Warning "Skipping unsafe path: $target"
        continue
    }
    if ((git branch --show-current) -ne 'Al-autonomous-development') { throw 'Branch changed' }
    Remove-Item -LiteralPath $target.FullName -Recurse -Force
    Write-Output "Removed old demo: $($target.Name)"
}
