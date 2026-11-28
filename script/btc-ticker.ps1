# BTC/JPY live ticker - bitFlyer spot price, always on top.
# Shows the exact price from bitFlyer's public ticker API (no login needed).
# Refresh: every 15 seconds. Drag with the mouse to move. Right-click to exit.

[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$SETTINGS = Join-Path $env:LOCALAPPDATA "BTCTicker\settings.txt"
$script:alertPrice = 9200000   # default alert price (JPY); change via right-click menu
if (Test-Path $SETTINGS) {
    $v = 0L
    if ([long]::TryParse((Get-Content $SETTINGS -Raw).Trim(), [ref]$v) -and $v -gt 0) { $script:alertPrice = $v }
}
function Save-AlertPrice {
    try {
        $dir = Split-Path $SETTINGS
        if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
        Set-Content -Path $SETTINGS -Value $script:alertPrice.ToString() -Encoding ASCII
    } catch { }
}
$API = "https://api.bitflyer.com/v1/ticker?product_code=BTC_JPY"
$UA  = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36"

$form = New-Object System.Windows.Forms.Form
$form.FormBorderStyle = "None"
$form.StartPosition   = "Manual"
$form.Size            = New-Object System.Drawing.Size(330, 74)
$form.TopMost         = $true
$form.BackColor       = [System.Drawing.Color]::FromArgb(32, 32, 32)
$form.ShowInTaskbar   = $false

# Park it just above the taskbar, right side, on first run
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
$form.Location = New-Object System.Drawing.Point(($screen.Right - 350), ($screen.Bottom - 84))

$priceLabel = New-Object System.Windows.Forms.Label
$priceLabel.Location = New-Object System.Drawing.Point(10, 6)
$priceLabel.Size     = New-Object System.Drawing.Size(310, 34)
$priceLabel.Font     = New-Object System.Drawing.Font("Segoe UI", 17, [System.Drawing.FontStyle]::Bold)
$priceLabel.ForeColor = [System.Drawing.Color]::White
$priceLabel.Text     = "BTC  ---"
$form.Controls.Add($priceLabel)

$subLabel = New-Object System.Windows.Forms.Label
$subLabel.Location = New-Object System.Drawing.Point(12, 44)
$subLabel.Size     = New-Object System.Drawing.Size(310, 22)
$subLabel.Font     = New-Object System.Drawing.Font("Segoe UI", 9)
$subLabel.ForeColor = [System.Drawing.Color]::Silver
$subLabel.Text     = "bitFlyer - connecting..."
$form.Controls.Add($subLabel)

# Right-click menu: set alert price / exit
$menu = New-Object System.Windows.Forms.ContextMenuStrip
$setItem = $menu.Items.Add("Set alert price...")
$setItem.add_Click({ Show-AlertPriceDialog })
[void]$menu.Items.Add((New-Object System.Windows.Forms.ToolStripSeparator))
$exitItem = $menu.Items.Add("Exit ticker")
$exitItem.add_Click({ $form.Close() })
$form.ContextMenuStrip = $menu
$priceLabel.ContextMenuStrip = $menu
$subLabel.ContextMenuStrip = $menu

# Drag to move (borderless window). Uses screen coordinates, like the app, so the
# window doesn't jump when the drag starts and works from either line of text.
$script:dragging = $false
$script:downScreen = $null
$script:downLoc = $null
foreach ($c in @($form, $priceLabel, $subLabel)) {
    $c.add_MouseDown({ param($s, $e)
        if ($e.Button -eq "Left") {
            $script:dragging = $true
            $script:downScreen = [System.Windows.Forms.Cursor]::Position
            $script:downLoc = $form.Location
        } })
    $c.add_MouseMove({
        if ($script:dragging) {
            $p = [System.Windows.Forms.Cursor]::Position
            $form.Location = New-Object System.Drawing.Point(
                ($script:downLoc.X + $p.X - $script:downScreen.X),
                ($script:downLoc.Y + $p.Y - $script:downScreen.Y))
        } })
    $c.add_MouseUp({ $script:dragging = $false })
}

$script:lastPrice = 0
$script:alerted = $false

function Show-AlertPriceDialog {
    $dlg = New-Object System.Windows.Forms.Form
    $dlg.Text = "Set alert price"
    $dlg.FormBorderStyle = "FixedDialog"
    $dlg.StartPosition = "CenterScreen"
    $dlg.Size = New-Object System.Drawing.Size(300, 150)
    $dlg.MaximizeBox = $false
    $dlg.MinimizeBox = $false
    $dlg.TopMost = $true

    $label = New-Object System.Windows.Forms.Label
    $label.Text = "Alert me when BTC/JPY falls to:"
    $label.Location = New-Object System.Drawing.Point(16, 14)
    $label.Size = New-Object System.Drawing.Size(260, 20)
    $dlg.Controls.Add($label)

    $num = New-Object System.Windows.Forms.NumericUpDown
    $num.Location = New-Object System.Drawing.Point(16, 40)
    $num.Size = New-Object System.Drawing.Size(180, 26)
    $num.Minimum = 1
    $num.Maximum = 1000000000
    $num.Increment = 10000
    $num.ThousandsSeparator = $true
    $num.Value = $script:alertPrice
    $dlg.Controls.Add($num)

    $yenLabel = New-Object System.Windows.Forms.Label
    $yenLabel.Text = [string][char]0x00A5
    $yenLabel.Location = New-Object System.Drawing.Point(202, 43)
    $yenLabel.Size = New-Object System.Drawing.Size(30, 20)
    $dlg.Controls.Add($yenLabel)

    $ok = New-Object System.Windows.Forms.Button
    $ok.Text = "OK"
    $ok.DialogResult = "OK"
    $ok.Location = New-Object System.Drawing.Point(104, 78)
    $ok.Size = New-Object System.Drawing.Size(80, 28)
    $dlg.Controls.Add($ok)

    $cancel = New-Object System.Windows.Forms.Button
    $cancel.Text = "Cancel"
    $cancel.DialogResult = "Cancel"
    $cancel.Location = New-Object System.Drawing.Point(192, 78)
    $cancel.Size = New-Object System.Drawing.Size(80, 28)
    $dlg.Controls.Add($cancel)

    $dlg.AcceptButton = $ok
    $dlg.CancelButton = $cancel

    if ($dlg.ShowDialog() -eq "OK") {
        $script:alertPrice = [long]$num.Value
        $script:alerted = $false
        Save-AlertPrice
        Update-Price
    }
    $dlg.Dispose()
}

# Play the alert sound 3 times, 700 ms apart, without freezing the window
# (Start-Sleep here used to block the UI for about 2 seconds).
$script:beepsLeft = 0
$beepTimer = New-Object System.Windows.Forms.Timer
$beepTimer.Interval = 700
$beepTimer.add_Tick({
    [System.Media.SystemSounds]::Exclamation.Play()
    $script:beepsLeft--
    if ($script:beepsLeft -le 0) { $beepTimer.Stop() }
})
function Play-Alert {
    [System.Media.SystemSounds]::Exclamation.Play()
    $script:beepsLeft = 2
    $beepTimer.Start()
}

function Update-Price {
    try {
        $r = Invoke-RestMethod -Uri $API -Headers @{ "User-Agent" = $UA } -TimeoutSec 10
        $p = [int]$r.ltp
        $yen = [string][char]0x00A5
        $arrow = ""
        if ($script:lastPrice -gt 0) {
            if ($p -gt $script:lastPrice) { $arrow = " " + [char]0x25B2; $priceLabel.ForeColor = [System.Drawing.Color]::LightGreen }
            elseif ($p -lt $script:lastPrice) { $arrow = " " + [char]0x25BC; $priceLabel.ForeColor = [System.Drawing.Color]::Salmon }
            else { $priceLabel.ForeColor = [System.Drawing.Color]::White }
        }
        $script:lastPrice = $p
        $priceLabel.Text = "BTC  $yen" + $p.ToString("N0") + $arrow
        $pct = [math]::Round((($p - $script:alertPrice) / $p) * 100, 1)
        if ($p -le $script:alertPrice) {
            $subLabel.Text = "AT YOUR ALERT PRICE - check bitFlyer"
            if (-not $script:alerted) { $script:alerted = $true; Play-Alert }
        } else {
            # Re-arm only after the price rises 0.5% above the alert, so a price
            # bouncing around the alert level doesn't beep on every refresh.
            if ($p -gt $script:alertPrice * 1.005) { $script:alerted = $false }
            $subLabel.Text = "bitFlyer spot - alert $yen" + $script:alertPrice.ToString("N0") + " is $pct% below"
        }
    } catch {
        $subLabel.Text = "bitFlyer - connection retrying..."
    }
}

$timer = New-Object System.Windows.Forms.Timer
$timer.Interval = 15000
$timer.add_Tick({ Update-Price })
$timer.Start()

Update-Price
[void]$form.ShowDialog()
