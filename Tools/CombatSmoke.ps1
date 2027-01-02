param([string]$Editor, [switch]$Clinic, [switch]$Traxus, [switch]$Arachne)
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
$version = ((Get-Content ProjectSettings/ProjectVersion.txt -First 1) -split ' ')[1]
if (!$Editor) {
    $Editor = @($env:UNITY_EDITOR, "E:\unity\$version\Editor\Unity.exe", "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe") |
        Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) } | Select-Object -First 1
}
if (!$Editor -or ((Get-Item -LiteralPath $Editor).VersionInfo.ProductVersion -split '_')[0] -ne $version) {
    throw "Use -Editor with Unity $version"
}
if (Test-Path Temp/UnityLockfile) {
    try { [IO.File]::Open("$PWD\Temp\UnityLockfile",'Open','ReadWrite','None').Dispose() }
    catch { throw "Unity project in use. Save and close the editor first." }
}
New-Item -ItemType Directory -Force Logs | Out-Null
$log="$PWD\Logs\PB-Combat-$(Get-Date -Format yyyyMMdd-HHmmss).log"
Write-Output $log
$route = if ($Clinic) { '-pbClinic' } elseif ($Traxus) { '-pbTraxus' } elseif ($Arachne) { '-pbArachne' } else { '' }
$process=Start-Process -FilePath $editor -ArgumentList "-batchmode -projectPath `"$PWD`" -buildTarget Win64 -pbCombatSmoke $route -executeMethod ProjectBlood.CombatSmoke.Run -logFile `"$log`"" -WindowStyle Hidden -PassThru
if (!$process.WaitForExit(360000)) {
    $process.Kill()
    throw "Unity timeout. See $log"
}
Select-String -LiteralPath $log -Pattern '^\[PB\]|error CS' | ForEach-Object Line
if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch '[PB] COMBAT PASSED' -Quiet)) {throw "Unity failed ($($process.ExitCode))"}
