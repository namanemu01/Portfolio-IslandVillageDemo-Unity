param([string]$Unity = $env:UNITY_EDITOR, [switch]$Hud)
$ErrorActionPreference = 'Stop'
if (!$Unity -or !(Test-Path -LiteralPath $Unity)) { throw 'Set UNITY_EDITOR to Unity.exe' }
$root = Split-Path $PSScriptRoot
$project = Join-Path $root ("Logs/SaveProbe-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $project | Out-Null
Write-Output $project
foreach ($folder in 'Assets','Packages','ProjectSettings') {
    Copy-Item -LiteralPath (Join-Path $root $folder) -Destination $project -Recurse
}
Copy-Item "$PSScriptRoot/SaveProbe.cs" "$project/Assets"
Copy-Item "$PSScriptRoot/SaveProbeBuild.cs" "$project/Assets/Editor"
function Invoke-CampProbeProcess($exe, $arguments, $timeoutSeconds) {
    $proc = Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Hidden -PassThru -WorkingDirectory $project
    if (!$proc.WaitForExit($timeoutSeconds * 1000) -or $proc.ExitCode -ne 0) {
        throw "Probe failed or timed out. See $project for logs."
    }
}
Invoke-CampProbeProcess $Unity "-batchmode -quit -force-d3d11 -projectPath `"$project`" -executeMethod SaveProbeBuild.Run -logFile `"$project/build.log`"" 1200
$index = 0
$ack = if ($Hud) { 'hud' } else { 'ack' }
foreach ($stage in 'walk','four','five','read','read','gather','verify','start','restart','restart',$ack,'quiet') {
    $index++
    $log = "$project/$index-$stage.log"
    $mode = if ($stage -eq 'hud') { '-screen-fullscreen 0 -screen-width 960 -screen-height 540' } else { '-batchmode' }
    Invoke-CampProbeProcess "$project/Player/Probe.exe" "$mode -force-d3d11 -probe $stage -logFile `"$log`"" 60
    $line = Select-String -LiteralPath $log -Pattern "^PROBE $stage .*ok=True"
    if (!$line) { throw "Missing result in $log" }
    Write-Output $line.Line
    if ($stage -eq 'start') { Start-Sleep -Seconds 7 }
    if ($stage -eq 'walk') { Start-Sleep -Seconds 4 }
    if ($stage -eq 'five') { Start-Sleep -Seconds 3 }
}
