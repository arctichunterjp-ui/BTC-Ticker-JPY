BTC Ticker for Windows - bitFlyer price in YEN
================================================

What it does
------------
A small always-on-top window that shows the live BTC/JPY spot price
from bitFlyer (the same price Rio's dip watch uses), updating every
15 seconds. The second line shows how far the price is above your
alert price (default 9,200,000 yen, changeable by right-click).

Sound alert (v2)
----------------
When the bitFlyer price reaches your alert price, the
ticker plays the Windows alert sound 3 times and the second line
changes to "AT YOUR ORDER PRICE - check bitFlyer HISTORY".
It sounds once per approach - if the price goes back above your
alert price, the alert resets and will sound again on the next drop.

How to run it
-------------
1. Copy BOTH files (btc-ticker.ps1 and Start-BTC-Ticker.bat) to your
   Surface, keeping them in the same folder.
2. Double-click Start-BTC-Ticker.bat.
3. The ticker appears just above the taskbar on the right side.
   - Drag it with the mouse to move it anywhere.
   - Green + up arrow = price rose since the last check.
     Red + down arrow = price fell.
   - Right-click the ticker: "Set alert price..." changes the alert price,
   "Exit ticker" closes it. The alert price is saved and shared with the app.

Notes
-----
- No install, no login, no account needed. It only reads bitFlyer's
  public price - it cannot trade or touch your account.
- If Windows SmartScreen asks the first time, choose "More info" ->
  "Run anyway" (it is a plain text script; you can open
  btc-ticker.ps1 in Notepad and read every line).
- To make it start automatically with Windows: press Win+R, type
  shell:startup, press Enter, and put a SHORTCUT to
  Start-BTC-Ticker.bat in that folder.
