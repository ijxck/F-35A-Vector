@echo off
setlocal
cd /d "%~dp0"
set "VECTOR_SRC=%~dp0F35A.Vector.dll"
set "VECTOR_DST=C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\BepInEx\plugins\F35A.Vector.dll"

tasklist /FI "IMAGENAME eq NuclearOption.exe" 2>nul | find /I "NuclearOption.exe" >nul
if not errorlevel 1 goto running
if not exist "%~dp0Airframe.bin" goto missing
if not exist "%~dp0Lod.bin" goto missing
if not exist "%~dp0Icon.png" goto missing
if not exist "%~dp0BootJet.png" goto missing
where dotnet >nul 2>nul
if errorlevel 1 goto nosdk

echo Building Vector 0.98.34...
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" > "%~dp0build.log" 2>&1
set "BUILD_RESULT=%errorlevel%"
type "%~dp0build.log"
if not "%BUILD_RESULT%"=="0" goto failed

echo Installing...
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $s=$env:VECTOR_SRC; $d=$env:VECTOR_DST; if(Test-Path -LiteralPath $d){Copy-Item -LiteralPath $d -Destination ($d+'.'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'.backup')}; Copy-Item -LiteralPath $s -Destination $d -Force; if((Get-FileHash -LiteralPath $d).Hash -ne (Get-FileHash -LiteralPath $s).Hash){throw 'Verification failed'}"
if errorlevel 1 goto failed
xcopy "%~dp0VectorLiveries" "C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\BepInEx\plugins\VectorLiveries" /e /i /y >nul
if errorlevel 1 goto failed
rem The BDF and PALA liveries were removed: delete the copies an older version installed.
for %%L in ("BDF Low-Vis" "BDF Navy" "PALA Desert" "PALA Night") do if exist "C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\BepInEx\plugins\VectorLiveries\%%~L" rmdir /s /q "C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\BepInEx\plugins\VectorLiveries\%%~L"
rem The AWACS add-on was removed: delete the copy an older version installed.
if exist "C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\BepInEx\plugins\F35A.Awacs.dll" del "C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\BepInEx\plugins\F35A.Awacs.dll"
if exist "C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\BepInEx\plugins\F35A.Awacs.dll" goto failed
if not exist "%~dp0F35A.Wingman.dll" goto nowing
copy /y "%~dp0F35A.Wingman.dll" "C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\BepInEx\plugins\F35A.Wingman.dll" >nul
if errorlevel 1 goto failed
echo Installed Vector 0.98.34. Test in single player.
goto done
:nowing
if exist "C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\BepInEx\plugins\F35A.Wingman.dll" del "C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option\BepInEx\plugins\F35A.Wingman.dll"
echo Installed the F-35 only. The wingman did not build: send build.log.
goto done

:running
echo Close Nuclear Option first.
goto done
:missing
echo A model file is missing. Extract the whole ZIP first.
goto done
:nosdk
echo The .NET SDK was not found. Install it, then run this again.
goto done
:failed
echo Installation failed. See the message above.
:done
pause
