@echo off
taskkill /IM BTCTicker.exe /F 2>nul
del "%APPDATA%\Microsoft\Windows\Start Menu\Programs\BTC Ticker.lnk" 2>nul
del "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\BTC Ticker.lnk" 2>nul
rmdir /S /Q "%LOCALAPPDATA%\BTCTicker"
echo BTC Ticker has been removed.
pause
