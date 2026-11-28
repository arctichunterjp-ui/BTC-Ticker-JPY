BTC Ticker - the APP version (Windows, ARM64 + x64)
====================================================

What it is
----------
A real Windows app (BTCTicker.exe) that shows the live BTC/JPY spot
price from bitFlyer in a small always-on-top window above the
taskbar, updating every 15 seconds.

- Green up arrow / red down arrow when the price moves.
- Second line shows how far the price is above your alert price
  (default 9,200,000 yen).
- SOUND: when the price reaches your alert price, it plays the Windows
  alert sound 3 times (once per approach) and the line changes to
  "AT YOUR ORDER PRICE - check bitFlyer HISTORY".
- Drag it anywhere. Right-click -> "Set alert price..." to change the
  alert price (saved automatically), or "Exit ticker" to close.
- Read-only: no login, no account access, cannot trade.

Install (your Surface = ARM64)
------------------------------
1. Unzip this package.
2. Double-click Install.bat.
   It copies the app to your user folder, adds a Start Menu
   shortcut called "BTC Ticker", sets it to start with Windows,
   and launches it.
3. If SmartScreen asks (the app is unsigned for now), choose
   "More info" -> "Run anyway". Once it is published through the
   Microsoft Store, this warning disappears.

To remove it: double-click Uninstall.bat.

Files
-----
arm64\  - app build for Snapdragon / ARM64 Windows (Surface Pro 11)
x64\    - app build for Intel/AMD Windows (only in the full package)
Keep the .dll files next to BTCTicker.exe - the app needs them.
