param([string]$Unity=$env:UNITY_EDITOR)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$project=Join-Path $root ("Logs/A4Build-"+[guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory $project | Out-Null
Write-Output $project
$archive=Join-Path $project 'source.zip'
git -C $root archive -o $archive HEAD Assets Packages ProjectSettings
if ($LASTEXITCODE) { throw 'Archive failed' }
Expand-Archive -LiteralPath $archive -DestinationPath $project
Copy-Item "$PSScriptRoot/A4PlayerBuild.cs" "$project/Assets/Editor"
$proc=Start-Process $Unity -ArgumentList "-batchmode -quit -force-d3d11 -projectPath `"$project`" -executeMethod A4PlayerBuild.Run -logFile `"$project/build.log`"" -WindowStyle Hidden -PassThru
if (!$proc.WaitForExit(1200000) -or $proc.ExitCode -ne 0 -or !(Select-String -Path "$project/build.log" -Pattern '^A4_PLAYER_OK')) { throw "Check $project/build.log" }
