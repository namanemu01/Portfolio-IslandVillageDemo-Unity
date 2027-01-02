param([string]$Unity = $env:UNITY_EDITOR, [switch]$Hud, [switch]$VisibleHud)
$ErrorActionPreference = 'Stop'
if (!$Unity -or !(Test-Path -LiteralPath $Unity)) { throw 'Set UNITY_EDITOR to Unity.exe' }
$root = Split-Path $PSScriptRoot
$project = Join-Path $root ("Logs/SaveProbe-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $project | Out-Null
Write-Output $project
foreach ($folder in 'Assets','Packages','ProjectSettings') {
    Copy-Item -LiteralPath (Join-Path $root $folder) -Destination $project -Recurse
}
$manifest = "$project/Packages/manifest.json"
$config = Get-Content $manifest -Raw | ConvertFrom-Json
$config.dependencies | Add-Member -NotePropertyName "com.unity.modules.screencapture" -NotePropertyValue "1.0.0" -Force
$config | ConvertTo-Json -Depth 8 | Set-Content $manifest
Copy-Item "$PSScriptRoot/SaveProbe.cs" "$project/Assets"
Copy-Item "$PSScriptRoot/SaveProbeBuild.cs" "$project/Assets/Editor"
function Invoke-CampProbeProcess($exe, $arguments, $timeoutSeconds) {
    $style = if ($VisibleHud -and $arguments.Contains('-captureHud')) { 'Normal' } else { 'Hidden' }
    $proc = Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle $style -PassThru -WorkingDirectory $project
    if (!$proc.WaitForExit($timeoutSeconds * 1000) -or $proc.ExitCode -ne 0) {
        if (!$proc.HasExited -and $style -eq "Normal") { $proc.Kill() }
        throw "Probe failed or timed out. See $project for logs."
    }
}
Invoke-CampProbeProcess $Unity "-batchmode -quit -force-d3d11 -projectPath `"$project`" -executeMethod SaveProbeBuild.Run -logFile `"$project/build.log`"" 1200
$index = 0
$ack = if ($Hud -or $VisibleHud) { 'hud' } else { 'ack' }
$stages = @('walk','four','five','read','read')
if ($ack -eq 'hud') { $stages += @('rescueUI','rescueReload','rescueReload') }
$stages += @('gather','verify')
$combined = @('simultaneous','preview','restored','seedMove','readMove','readMove',
    'returnHome','detour','detourDone','detourDone','pairMove','redispatch','pairDone','pairDone')
$custom = @('customStart','customResume','customDone','customDone')
$natural = @('naturalStart','naturalDone','naturalDone')
$staff = @('seedOld','old2','old4','walkSite','walkResume','busyBuild','staffStart','staffExit')
$housing = @('rescueWait','waitBuild','waitConstruction','waitAdmit','occupiedMove','readOccupant',
    'emptyHut','hutRescue','hutAdmit','readAfter','thirdSend','thirdWalk','thirdDone','thirdDone')
if ($ack -eq 'hud') { $stages = $natural + $stages + $housing + $staff + $custom + $combined }
$stages += @('start','restart','restart')
if ($ack -eq 'hud') { $stages = @('selection') + $stages + @('default-hud','default-quiet') }
foreach ($case in ($stages + @($ack,'quiet'))) {
    $stage = $case -replace '^default-', ''
    $index++
    $log = "$project/$index-$case.log"
    $render = $stage -in 'hud','selection','simultaneous','preview','customStart','naturalStart','staffStart','rescueUI' -or ($ack -eq 'hud' -and $stage -in 'four','gather')
    $mode = if ($render) { '-screen-fullscreen 0 -screen-width 960 -screen-height 540' } else { '-batchmode' }
    if ($VisibleHud -and $render) { $mode += ' -captureHud' }
    if ($case -like 'default-*') { $mode += ' -defaultView' }
    if ($stage -in $combined) { $mode += ' -combined' }
    if ($stage -in $custom) { $mode += ' -customSite' }
    if ($stage -in $natural) { $mode += ' -naturalSite' }
    if ($stage -in $staff) { $mode += ' -staff' }
    Invoke-CampProbeProcess "$project/Player/Probe.exe" "$mode -force-d3d11 -probe $stage -logFile `"$log`"" 60
    $line = Select-String -LiteralPath $log -Pattern "^PROBE $stage .*ok=True"
    if (!$line) { throw "Missing result in $log" }
    Write-Output $line.Line
    if ($stage -eq 'rescueUI') { Start-Sleep -Seconds 9 }
    if ($stage -in $custom) {
        $stamp = Select-String -LiteralPath $log -Pattern '^CUSTOM start=([0-9]+) '
        if (!$stamp) { throw "Missing construction start in $log" }
        $value = $stamp.Matches[0].Groups[1].Value
        if ($stage -eq 'customStart') { $started = $value }
        if ($value -ne $started) { throw "Construction clock changed in $log" }
    }
    if ($stage -in 'customResume','naturalStart') { Start-Sleep -Seconds 14 }
    if ($stage -eq 'busyBuild') { Start-Sleep -Seconds 8 }
    if ($stage -eq 'start') { Start-Sleep -Seconds 10 }
    if ($stage -eq 'walk') { Start-Sleep -Seconds 4 }
    if ($stage -in 'detour','pairMove') { Start-Sleep -Seconds 7 }
    if ($stage -eq 'redispatch') { Start-Sleep -Seconds 3 }
    if ($stage -eq 'five') { Start-Sleep -Seconds 3 }
}
