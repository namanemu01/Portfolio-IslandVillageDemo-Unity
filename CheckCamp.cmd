@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 1
set "RESULT=1"
set "UNITY=%ProgramFiles%\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe"
if defined UNITY_EDITOR set "UNITY=%UNITY_EDITOR%"
if exist "%UNITY%" goto ready
echo Select Unity.exe inside the 6000.3.28f1 Editor folder.
set "UNITY="
set /p "UNITY=Paste full path to Unity.exe and press Enter: "
if not defined UNITY goto failed
set "UNITY=%UNITY:"=%"
if not exist "%UNITY%" goto failed
:ready
if not exist "Tests\CampSmoke.cs" goto failed
set "ID=CampCheck-%RANDOM%-%RANDOM%"
set "COPYDIR=%TEMP%\%ID%"
set "REPORT=%CD%\Logs\%ID%.log"
if not exist Logs mkdir Logs
if exist "%REPORT%" goto failed
mkdir "%COPYDIR%" || goto failed
echo Temporary copy: "%COPYDIR%"
echo Log: "%REPORT%"
for %%D in (Assets Packages ProjectSettings) do (
    if not exist "%%D\" goto failed
    robocopy "%%D" "%COPYDIR%\%%D" /E /XJ /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
    if errorlevel 8 goto failed
)
copy /Y "Tests\CampSmoke.cs" "%COPYDIR%\Assets\Editor\CampSmoke.cs" >nul || goto failed
copy /Y "Tests\HarvestCases.cs" "%COPYDIR%\Assets\Editor\HarvestCases.cs" >nul || goto failed
copy /Y "Prototypes\harvest.csv" "%COPYDIR%\harvest.csv" >nul || goto failed
copy /Y "Tests\SaveCases.cs" "%COPYDIR%\Assets\Editor\SaveCases.cs" >nul || goto failed
copy /Y "Tests\HousingCases.cs" "%COPYDIR%\Assets\Editor\HousingCases.cs" >nul || goto failed
echo Running Unity in the background. Please wait for the final result.
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $q=[char]34; $a='-batchmode -force-d3d11 -projectPath '+$q+$env:COPYDIR+$q+' -executeMethod CampSmoke.Run -logFile '+$q+$env:REPORT+$q; $p=Start-Process -FilePath $env:UNITY -ArgumentList $a -WindowStyle Hidden -PassThru; if(!$p.WaitForExit(1200000)){throw 'Timeout. Check the Unity process before retrying.'}; if($p.ExitCode -ne 0){throw ('Unity exit '+$p.ExitCode)}"
if errorlevel 1 goto failed
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $log=Get-Content -LiteralPath $env:REPORT -Raw; if($log -notmatch '6000\.3\.28f1'){throw 'Check Unity version'}; $actual=@([regex]::Matches($log,'(?m)^PASS ([^\r\n]+)') | ForEach-Object {$_.Groups[1].Value.Trim()}); $expected=@('harvest 31 rows and concurrent jobs','stable IDs and locked terms','configured reward and time jump','revised travel and cancellation','invalid harvest maps','independent saves and newest slot','interrupted write fallback','damaged slots preserved','failed write retry','future save protected','T7 hit','stable pick after rename','drag','fixed pan','no turn hotspot','fixed far zoom','rotate 0','rotate 1','rotate 2','rotate 3','return','fixed near zoom','axe outside','outside tap ignored','axe half clipped','axe returns','nearest and exclusive','busy','rock detour','no queue','dispatch','cancel'); for($j=0;$j -lt 5;$j++){$expected+=@('tree stays until fifth cut','retry')}; $expected+=@('fifth cut','stone depleted','grass cleared'); for($i=0;$i -lt $expected.Count;$i++){if($actual[$i] -ne $expected[$i]){throw ('Check log at '+$expected[$i])}}; if($actual.Count -ne $expected.Count){throw 'Unexpected extra checkpoints'}"
if errorlevel 1 goto failed
echo PASS - A3 camp - 45 checkpoints
set "RESULT=0"
goto done
:failed
echo CHECK FAILED - Please share this window or the log.
:done
popd
pause
exit /b %RESULT%
