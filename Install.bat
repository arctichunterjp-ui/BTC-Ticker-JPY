@echo off
setlocal
set "SRC=%~dp0"
if "%PROCESSOR_ARCHITECTURE%"=="ARM64" (set "ARCH=arm64") else (set "ARCH=x64")
set "DEST=%LOCALAPPDATA%\BTCTicker"
if not exist "%SRC%%ARCH%\BTCTicker.exe" (
  echo ERROR: "%SRC%%ARCH%\BTCTicker.exe" was not found.
  echo Build the app first, or run this from the unzipped release package.
  pause
  exit /b 1
)
echo Installing BTC Ticker (%ARCH%) to %DEST% ...
mkdir "%DEST%" 2>nul
rem Stop a running copy first: Windows will not overwrite a running .exe.
taskkill /IM BTCTicker.exe /F >nul 2>&1
timeout /t 2 /nobreak >nul
copy /Y "%SRC%%ARCH%\*" "%DEST%\" >nul
if errorlevel 1 (
  echo ERROR: could not copy the files to %DEST%.
  echo Close BTC Ticker ^(right-click it, Exit ticker^) and run Install.bat again.
  pause
  exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -Command "$sh=New-Object -COM WScript.Shell; $s=$sh.CreateShortcut('%APPDATA%\Microsoft\Windows\Start Menu\Programs\BTC Ticker.lnk'); $s.TargetPath='%LOCALAPPDATA%\BTCTicker\BTCTicker.exe'; $s.WorkingDirectory='%LOCALAPPDATA%\BTCTicker'; $s.Save(); $s2=$sh.CreateShortcut('%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\BTC Ticker.lnk'); $s2.TargetPath='%LOCALAPPDATA%\BTCTicker\BTCTicker.exe'; $s2.WorkingDirectory='%LOCALAPPDATA%\BTCTicker'; $s2.Save()"
echo.
echo Done. BTC Ticker is installed:
echo  - Start Menu shortcut: BTC Ticker
echo  - It will also start automatically when Windows starts.
echo Starting it now...
start "" "%DEST%\BTCTicker.exe"
pause
