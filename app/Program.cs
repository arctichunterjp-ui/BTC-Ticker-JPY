using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Media;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BTCTicker
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // FIX: only one ticker at a time. The Store StartupTask and the Install.bat
            // Startup shortcut could otherwise launch two stacked copies.
            bool created;
            using (var mutex = new Mutex(true, @"Local\BTCTicker.SingleInstance", out created))
            {
                if (!created) return;

                // Log crashes instead of losing them.
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) => Log.Error("Unhandled (UI thread)", e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Error("Unhandled", e.ExceptionObject as Exception);

                Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TickerForm());
            }
        }
    }

    class TickerForm : Form
    {
        const long DefaultAlertPrice = 9200000; // JPY; user can change it via the right-click menu
        const long MinAlertPrice = 1;
        const long MaxAlertPrice = 1000000000;
        const string ApiUrl = "https://api.bitflyer.com/v1/ticker?product_code=BTC_JPY";
        const string PrivacyUrl = "https://sites.google.com/view/btcticker-privacy";

        readonly AlertState alert; // alert rules live in AlertLogic.cs (unit-tested)

        static string SettingsDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BTCTicker");
            }
        }

        // settings.txt keeps its original one-number format so the PowerShell script can still read it.
        static string SettingsPath { get { return Path.Combine(SettingsDir, "settings.txt"); } }
        static string PositionPath { get { return Path.Combine(SettingsDir, "position.txt"); } }

        static long LoadAlertPrice()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    long v;
                    if (long.TryParse(File.ReadAllText(SettingsPath).Trim(), NumberStyles.Integer,
                            CultureInfo.InvariantCulture, out v) && v > 0)
                        // FIX: clamp so a hand-edited value can't crash the NumericUpDown later.
                        return Math.Min(Math.Max(v, MinAlertPrice), MaxAlertPrice);
                }
            }
            catch (Exception ex) { Log.Error("Load settings", ex); }
            return DefaultAlertPrice;
        }

        void SaveAlertPrice()
        {
            try
            {
                Directory.CreateDirectory(SettingsDir);
                File.WriteAllText(SettingsPath, alert.AlertPrice.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception ex) { Log.Error("Save settings", ex); }
        }

        static readonly HttpClient Http = CreateHttp();

        readonly Label priceLabel = new Label();
        readonly Label subLabel = new Label();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

        long lastPrice = 0;
        DateTime lastSuccess = DateTime.MinValue;
        bool updating = false;
        bool offline = false;
        bool dragging = false;
        Point downScreen;
        Point downLoc;

        static HttpClient CreateHttp()
        {
            var h = new HttpClient();
            // FIX: identify the app honestly instead of pretending to be Chrome.
            string ver = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
            h.DefaultRequestHeaders.UserAgent.ParseAdd("BTCTicker/" + ver);
            h.Timeout = TimeSpan.FromSeconds(10);
            return h;
        }

        public TickerForm()
        {
            alert = new AlertState(LoadAlertPrice());

            SuspendLayout();

            // FIX: scale the layout with Windows display scaling (125%/150%/200%).
            // Before, the fonts grew but the window and labels did not, so text got clipped.
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(330, 74);
            TopMost = true;
            BackColor = Color.FromArgb(32, 32, 32);
            ShowInTaskbar = false;
            Text = "BTC Ticker";

            priceLabel.Location = new Point(10, 6);
            priceLabel.Size = new Size(310, 34);
            priceLabel.Font = new Font("Segoe UI", 17f, FontStyle.Bold);
            priceLabel.ForeColor = Color.White;
            priceLabel.AutoEllipsis = true;
            priceLabel.Text = "BTC  ---";
            Controls.Add(priceLabel);

            subLabel.Location = new Point(12, 44);
            subLabel.Size = new Size(310, 22);
            subLabel.Font = new Font("Segoe UI", 9f);
            subLabel.ForeColor = Color.Silver;
            subLabel.AutoEllipsis = true;
            subLabel.Text = "bitFlyer - connecting...";
            Controls.Add(subLabel);

            var menu = new ContextMenuStrip();
            menu.Items.Add("Set alert price...", null, (s, e) => ShowAlertPriceDialog());
            menu.Items.Add("Reset position", null, (s, e) => { Location = DefaultLocation(); SavePosition(); });
            menu.Items.Add("About...", null, (s, e) => ShowAbout());
            menu.Items.Add("Open log folder", null, (s, e) => OpenLogFolder());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit ticker", null, (s, e) => Close());
            ContextMenuStrip = menu;
            priceLabel.ContextMenuStrip = menu;
            subLabel.ContextMenuStrip = menu;

            foreach (Control c in new Control[] { this, priceLabel, subLabel })
            {
                c.MouseDown += OnDragDown;
                c.MouseMove += OnDragMove;
                c.MouseUp += OnDragUp;
            }

            ResumeLayout(false);

            timer.Interval = 15000;
            timer.Tick += async (s, e) => await UpdatePrice();
        }

        // FIX: don't steal keyboard focus at sign-in or when the ticker appears.
        protected override bool ShowWithoutActivation { get { return true; } }

        // FIX: tool window = hidden from Alt+Tab, like a real taskbar widget.
        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TOOLWINDOW = 0x00000080;
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Size is final (DPI-scaled) here, so place the window now.
            Location = LoadPosition() ?? DefaultLocation();
            timer.Start();
            await UpdatePrice();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            timer.Stop();
            SavePosition();
            base.OnFormClosing(e);
        }

        Point DefaultLocation()
        {
            var area = Screen.PrimaryScreen.WorkingArea;
            int margin = LogicalToDeviceUnits(10);
            return new Point(area.Right - Width - margin, area.Bottom - Height - margin);
        }

        // FIX: remember where the user dragged it, but only restore a spot that is
        // still on a connected monitor (e.g. after unplugging an external display).
        Point? LoadPosition()
        {
            try
            {
                if (!File.Exists(PositionPath)) return null;
                var parts = File.ReadAllText(PositionPath).Trim().Split(',');
                int x, y;
                if (parts.Length == 2 &&
                    int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out x) &&
                    int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out y))
                {
                    var r = new Rectangle(x, y, Width, Height);
                    foreach (var s in Screen.AllScreens)
                    {
                        var overlap = Rectangle.Intersect(s.WorkingArea, r);
                        if (overlap.Width >= Width / 2 && overlap.Height >= Height / 2)
                            return new Point(x, y);
                    }
                }
            }
            catch { }
            return null;
        }

        void SavePosition()
        {
            try
            {
                Directory.CreateDirectory(SettingsDir);
                File.WriteAllText(PositionPath,
                    Location.X.ToString(CultureInfo.InvariantCulture) + "," +
                    Location.Y.ToString(CultureInfo.InvariantCulture));
            }
            catch { }
        }

        void OnDragDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                dragging = true;
                downScreen = Cursor.Position;
                downLoc = Location;
            }
        }

        void OnDragMove(object sender, MouseEventArgs e)
        {
            if (dragging)
            {
                Location = new Point(
                    downLoc.X + Cursor.Position.X - downScreen.X,
                    downLoc.Y + Cursor.Position.Y - downScreen.Y);
            }
        }

        void OnDragUp(object sender, MouseEventArgs e)
        {
            if (dragging)
            {
                dragging = false;
                SavePosition();
            }
        }

        async Task UpdatePrice()
        {
            // FIX: the timer, startup and the alert dialog could start overlapping requests.
            if (updating) return;
            updating = true;
            try
            {
                string json = await Http.GetStringAsync(ApiUrl);
                using (var doc = JsonDocument.Parse(json))
                {
                    long price = (long)doc.RootElement.GetProperty("ltp").GetDouble();
                    if (price <= 0) throw new InvalidDataException("bad price");

                    string arrow = "";
                    Color color = Color.White;
                    if (lastPrice > 0)
                    {
                        if (price > lastPrice) { arrow = " ▲"; color = Color.LightGreen; }
                        else if (price < lastPrice) { arrow = " ▼"; color = Color.Salmon; }
                    }
                    priceLabel.ForeColor = color;
                    lastPrice = price;
                    lastSuccess = DateTime.Now;
                    if (offline) { Log.Write("Price update: connection restored"); offline = false; }
                    priceLabel.Text = "BTC  ¥" + price.ToString("N0") + arrow;

                    var result = alert.Evaluate(price);
                    if (result.AtAlert)
                    {
                        subLabel.ForeColor = Color.Gold;
                        subLabel.Text = "AT YOUR ALERT PRICE - check bitFlyer";
                        if (result.ShouldBeep) PlayAlert();
                    }
                    else
                    {
                        subLabel.ForeColor = Color.Silver;
                        subLabel.Text = "bitFlyer spot - alert ¥" + alert.AlertPrice.ToString("N0") +
                                        " is " + result.PercentAbove.ToString("0.0") + "% below";
                    }
                }
            }
            catch (Exception ex)
            {
                // Log only the first failure of an outage, not one line every 15 seconds.
                if (!offline) Log.Error("Price update", ex);
                offline = true;

                // FIX: make it obvious the shown price is stale instead of silently keeping it.
                subLabel.ForeColor = Color.Silver;
                if (lastPrice > 0)
                {
                    priceLabel.ForeColor = Color.Gray;
                    int mins = (int)(DateTime.Now - lastSuccess).TotalMinutes;
                    subLabel.Text = mins < 1
                        ? "Offline - retrying... (price may be stale)"
                        : "Offline - last update " + mins + " min ago, retrying...";
                }
                else
                {
                    subLabel.Text = "bitFlyer - connection retrying...";
                }
            }
            finally
            {
                updating = false;
            }
        }

        void ShowAlertPriceDialog()
        {
            using (var dlg = new Form())
            {
                dlg.SuspendLayout();
                dlg.AutoScaleDimensions = new SizeF(96F, 96F);
                dlg.AutoScaleMode = AutoScaleMode.Dpi;
                dlg.Text = "Set alert price";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.ClientSize = new Size(290, 120);
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ShowInTaskbar = false;
                dlg.TopMost = true;

                var label = new Label();
                label.Text = "Alert me when BTC/JPY falls to:";
                label.Location = new Point(16, 14);
                label.Size = new Size(260, 20);
                dlg.Controls.Add(label);

                var num = new NumericUpDown();
                num.Location = new Point(16, 40);
                num.Size = new Size(180, 26);
                num.Minimum = MinAlertPrice;
                num.Maximum = MaxAlertPrice;
                num.Increment = 10000;
                num.ThousandsSeparator = true;
                num.Value = Math.Min(Math.Max(alert.AlertPrice, MinAlertPrice), MaxAlertPrice);
                dlg.Controls.Add(num);

                var yen = new Label();
                yen.Text = "¥";
                yen.Location = new Point(202, 43);
                yen.Size = new Size(30, 20);
                dlg.Controls.Add(yen);

                var ok = new Button();
                ok.Text = "OK";
                ok.DialogResult = DialogResult.OK;
                ok.Location = new Point(104, 80);
                ok.Size = new Size(80, 28);
                dlg.Controls.Add(ok);

                var cancel = new Button();
                cancel.Text = "Cancel";
                cancel.DialogResult = DialogResult.Cancel;
                cancel.Location = new Point(192, 80);
                cancel.Size = new Size(80, 28);
                dlg.Controls.Add(cancel);

                dlg.AcceptButton = ok;
                dlg.CancelButton = cancel;
                dlg.ResumeLayout(false);

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    alert.SetAlertPrice((long)num.Value);
                    SaveAlertPrice();
                    _ = UpdatePrice();
                }
            }
        }

        void ShowAbout()
        {
            string ver = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
            var r = MessageBox.Show(this,
                "BTC Ticker JPY  v" + ver + "\n\n" +
                "Live BTC/JPY price from the public bitFlyer API.\n" +
                "Not affiliated with bitFlyer. Prices may be delayed; not financial advice.\n" +
                "No account, no tracking.\n\n" +
                "Open the privacy policy?",
                "About BTC Ticker", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (r == DialogResult.Yes)
            {
                try { Process.Start(new ProcessStartInfo(PrivacyUrl) { UseShellExecute = true }); }
                catch { }
            }
        }

        void OpenLogFolder()
        {
            try
            {
                Directory.CreateDirectory(Log.Folder);
                Process.Start(new ProcessStartInfo(Log.Folder) { UseShellExecute = true });
            }
            catch (Exception ex) { Log.Error("Open log folder", ex); }
        }

        void PlayAlert()
        {
            Task.Run(() =>
            {
                for (int i = 0; i < 3; i++)
                {
                    SystemSounds.Exclamation.Play();
                    Thread.Sleep(700);
                }
            });
        }
    }
}
