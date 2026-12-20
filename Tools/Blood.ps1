param(
    [ValidateSet("Check","Build","Diagnostic","Smoke","ArtCheck","ArtImport")] [string]$Task = "Check",
    [string]$Editor, [string]$Source, [string]$Reference
)
$ErrorActionPreference = "Stop"
Set-Location (Split-Path $PSScriptRoot)
$root = (Get-Location).Path
$version = ((Get-Content ProjectSettings/ProjectVersion.txt -First 1) -split ' ')[1]
if (!$Editor) {
    $Editor = @($env:UNITY_EDITOR, "E:\unity\$version\Editor\Unity.exe", "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe") |
        Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) } | Select-Object -First 1
}
if (!$Editor) { throw "Use -Editor with Unity $version" }
if (((Get-Item -LiteralPath $Editor).VersionInfo.ProductVersion -split '_')[0] -ne $version) {
    throw "Editor version mismatch. Use Unity $version"
}
if (Test-Path Temp/UnityLockfile) {
    try { [IO.File]::Open("$root\Temp\UnityLockfile",'Open','ReadWrite','None').Dispose() }
    catch { throw "Unity project in use. Save and close the editor first." }
}
$rev = git rev-parse --short HEAD
if (!$rev) { throw "Cannot read Git revision" }
$id = "$(Get-Date -Format yyyyMMdd-HHmmss-fff)-$rev"
$log = "$root\Logs\PB-$id.log"
New-Item -ItemType Directory -Force Logs | Out-Null
$env:PB_OUTPUT = "$root\Build\$id"
$method = @{Check='Validate';Build='BuildWindows';ArtCheck='Inspect';ArtImport='Import'}[$Task]
$class = 'BloodAutomation'
if ($Task -eq 'Smoke') { $class = 'BloodSmoke'; $method = 'Run' }
if ($Task -eq 'Diagnostic') { $method = 'DiagnosticWindows'; $env:PB_OUTPUT += '-diagnostic' }
if ($Task -like 'Art*') {
    if (!$Source -or !$Reference) { throw 'Use -Source draft.png -Reference Assets/.../sample.png' }
    $env:PB_SOURCE = (Resolve-Path -LiteralPath $Source).Path
    $env:PB_REFERENCE = $Reference.Replace('\','/')
    $class = 'BloodArt'
}
$status = git status --porcelain -uall
Write-Output "Unity $Task log: $log"
$argsList = "-batchmode -quit -projectPath `"$root`" -buildTarget Win64 -executeMethod ProjectBlood.$class.$method -logFile `"$log`""
if ($Task -eq 'Smoke') { $argsList = $argsList.Replace('-quit ', '') }
$process = Start-Process -FilePath $Editor -ArgumentList $argsList -WindowStyle Hidden -PassThru
$process.WaitForExit()
$marker = @{Check='VALIDATED';Build='BUILT';Diagnostic='BUILT';Smoke='MENU READY';ArtCheck='INSPECTED';ArtImport='IMPORTED'}[$Task]
Select-String -LiteralPath $log -Pattern '^\[PB\]|error CS' | ForEach-Object Line
if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch "[PB] $marker" -Quiet)) {
    throw "Unity failed ($($process.ExitCode)). See $log"
}
if ($Task -in 'Build','Diagnostic') {
    $exe = Join-Path $env:PB_OUTPUT ProjectBlood.exe
    $manifest = [ordered]@{ id=$id; commit=(git rev-parse HEAD); unity=$version; version=((Select-String -Path ProjectSettings/ProjectSettings.asset -Pattern '^  bundleVersion:').Line.Trim()); changes=@($status); exeSha256=(Get-FileHash $exe).Hash }
    $manifest.task = $Task
    $manifest | ConvertTo-Json | Set-Content "$env:PB_OUTPUT\build-info.json" -Encoding utf8
    Write-Output $exe
}
