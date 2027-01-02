param([string]$Unity=$env:UNITY_EDITOR, [switch]$B1, [switch]$B2, [switch]$Rescue)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
if (($B1 -and $B2) -or ($Rescue -and ($B1 -or $B2))) { throw 'Select one edition' }
$edition=if ($Rescue) { 'Rescue' } elseif ($B2) { 'B2' } elseif ($B1) { 'B1' } else { 'A4' }
$project=Join-Path $root ("Logs/"+$edition+"Build-"+[guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory $project | Out-Null
Write-Output $project
$archive=Join-Path $project 'source.zip'
git -C $root archive -o $archive HEAD Assets Packages ProjectSettings
if ($LASTEXITCODE) { throw 'Archive failed' }
Expand-Archive -LiteralPath $archive -DestinationPath $project
Copy-Item "$PSScriptRoot/A4PlayerBuild.cs" "$project/Assets/Editor"
$proc=Start-Process $Unity -ArgumentList "-batchmode -quit -force-d3d11 -projectPath `"$project`" -executeMethod A4PlayerBuild.Run -islandEdition$edition -logFile `"$project/build.log`"" -WindowStyle Hidden -PassThru
if (!$proc.WaitForExit(1200000) -or $proc.ExitCode -ne 0 -or !(Select-String -Path "$project/build.log" -Pattern "^$($edition)_PLAYER_OK")) { throw "Check $project/build.log" }
$info=Get-Content -LiteralPath "$project/Player/IslandVillage_Data/app.info"
if ($info[0] -ne 'IslandVillage' -or $info[1] -ne "IslandVillage-$edition") { throw 'Unexpected save identity' }
