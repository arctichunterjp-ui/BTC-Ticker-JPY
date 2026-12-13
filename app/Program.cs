using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BTCTicker
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // Leave a trace of every start, so a future launch problem can be
            // matched against error.log (Log never throws).
            Log.Write("Starting BTC Ticker JPY v" +
                (Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "?"));

            // Only one ticker at a time. The Store StartupTask and the Install.bat
            // Startup shortcut could otherwise launch two stacked copies.
            bool created;
            using (var mutex = new Mutex(true, @"Local\BTCTicker.SingleInstance", out created))
            {
                if (!created) return;

                // Log crashes instead of losing them.
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) => Log.Error("Unhandled (UI thread)", e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Error("Unhandled", e.ExceptionObject as Exception);

                // Last-resort catch: 1.2.0 failed Store certification with an
                // unhandled exception at launch, and the certification log did
                // not say which one. Nothing in startup may ever kill the app
                // silently again - log the exact exception and show it instead.
                try
                {
                    Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    // CI smoke test: construct the alert-price dialog (the
                    // exact control tree the menu opens) and force handle
                    // creation, so a constructor crash like the
                    // NumericUpDown one fixed in 1.4.0 fails the build
                    // instead of reaching a user's machine.
                    if (args.Length > 0 && args[0] == "--selftest-dialog")
                    {
                        try
                        {
                            // Construct the main form FIRST: its constructor
                            // runs ApplyFonts, exactly like a real launch.
                            // The old self-test built the dialog in isolation
                            // and so missed the disposed-DefaultFont bug that
                            // broke "Set alert price" on real machines - the
                            // dialog only fails when created AFTER ApplyFonts.
                            using (var form = new TickerForm())
                            {
                                var handle = form.Handle; // force handle creation
                                if (handle == IntPtr.Zero)
                                    throw new InvalidOperationException("form handle");
                                // The shared default font must still be alive:
                                // reading its height is what threw on users'
                                // machines after ApplyFonts disposed it.
                                if (Control.DefaultFont.Height <= 0)
                                    throw new InvalidOperationException("default font");
                                // Exercise the label MeasureText path that
                                // paint uses (GetPreferredSize ->
                                // TextRenderer -> FontCache -> SizeInPoints):
                                // pixel-unit label fonts threw here on CI
                                // Dec 13, 2026. Must never throw.
                                foreach (Control c in form.Controls)
                                    c.GetPreferredSize(Size.Empty);
                            }
                            TextBox input;
                            using (var dlg = TickerForm.CreateAlertPriceDialog(
                                       UiStrings.Get("en"), v => v, 9200000, out input))
                            {
                                dlg.Show();
                                dlg.Close();
                            }
                            // Same for the styled context menu (custom
                            // renderer + submenu + check + separator):
                            // construction must never throw either.
                            using (var menu = new ContextMenuStrip())
                            {
                                var sub = new ToolStripMenuItem("Display");
                                var radio = new ToolStripMenuItem("Dark");
                                radio.Checked = true;
                                sub.DropDownItems.Add(radio);
                                var sounds = new ToolStripMenuItem("Sounds");
                                var moveItem = new ToolStripMenuItem("Price up / down");
                                var targetItem = new ToolStripMenuItem("Target reached");
                                targetItem.Checked = true;
                                sounds.DropDownItems.Add(moveItem);
                                sounds.DropDownItems.Add(targetItem);
                                menu.Items.Add("Set alert price...");
                                menu.Items.Add(sub);
                                menu.Items.Add(sounds);
                                menu.Items.Add(new ToolStripSeparator());
                                menu.Items.Add("Exit ticker");
                                using (var menuFont = new Font("Segoe UI", 10f, FontStyle.Regular))
                                    TickerForm.StyleMenu(menu, Palette.For("dark"),
                                        v => v, menuFont);
                                var handle = menu.Handle; // force handle creation
                                if (handle == IntPtr.Zero)
                                    throw new InvalidOperationException("menu handle");
                            }
                            // The embedded sound WAVs must load (no
                            // playback in CI - just prove the resources
                            // are present and valid).
                            if (!TickerSounds.SelfTestLoad())
                                throw new InvalidOperationException("sound resources");
                        }
                        catch (Exception ex)
                        {
                            // No message box here: CI must fail fast with
                            // the stack in error.log, never hang on a dialog.
                            Log.Error("Set alert price dialog (self-test)", ex);
                            Environment.Exit(1);
                        }
                        Log.Write("Self-test dialog OK");
                        return;
                    }
                    Application.Run(new TickerForm());
                }
                catch (Exception ex)
                {
                    Log.Error("Fatal startup error", ex);
                    try
                    {
                        // Include the stack trace in the dialog itself: if this
                        // ever happens on a machine whose error.log we cannot
                        // read (e.g. a Store certification tester), their
                        // screenshot of this dialog is the crash report.
                        MessageBox.Show(
                            "BTC Ticker JPY could not start.\n\n" +
                            ex.ToString() +
                            "\n\nDetails were written to error.log in the BTCTicker settings folder.",
                            "BTC Ticker JPY", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    catch { }
                }
            }
        }
    }

    /// <summary>Colour palette for one theme.</summary>
    struct Palette
    {
        public Color Bg, Border, Price, Sub, Up, Down, Alert, Stale;

        public static Palette For(string theme)
        {
            if (theme == "light")
            {
                return new Palette
                {
                    Bg = Color.FromArgb(243, 243, 243),
                    Border = Color.FromArgb(205, 205, 205),
                    Price = Color.FromArgb(27, 27, 27),
                    Sub = Color.FromArgb(95, 95, 95),
                    Up = Color.FromArgb(14, 122, 13),
                    Down = Color.FromArgb(197, 43, 28),
                    Alert = Color.FromArgb(157, 109, 0),
                    Stale = Color.FromArgb(150, 150, 150),
                };
            }
            return new Palette
            {
                Bg = Color.FromArgb(32, 32, 32),
                Border = Color.FromArgb(62, 62, 62),
                Price = Color.White,
                Sub = Color.Silver,
                Up = Color.LightGreen,
                Down = Color.Salmon,
                Alert = Color.Gold,
                Stale = Color.Gray,
            };
        }
    }

    /// <summary>
    /// Context-menu colours matching the ticker window (Shah asked for a
    /// Windows 11 look instead of the classic light WinForms menu):
    /// charcoal background, light text, Bitcoin-orange hover accent.
    /// Theme-aware - the light theme gets the matching light menu.
    /// </summary>
    class TickerMenuColorTable : ProfessionalColorTable
    {
        readonly Palette pal;
        static readonly Color Orange = Color.FromArgb(247, 147, 26); // Bitcoin orange
        public TickerMenuColorTable(Palette palette) { pal = palette; UseSystemColors = false; }

        public override Color ToolStripDropDownBackground { get { return pal.Bg; } }
        public override Color MenuBorder { get { return pal.Border; } }
        public override Color MenuItemBorder { get { return Orange; } }
        public override Color MenuItemSelected { get { return Hover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Hover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Hover; } }
        public override Color MenuItemPressedGradientBegin { get { return Hover; } }
        public override Color MenuItemPressedGradientEnd { get { return Hover; } }
        public override Color ImageMarginGradientBegin { get { return pal.Bg; } }
        public override Color ImageMarginGradientMiddle { get { return pal.Bg; } }
        public override Color ImageMarginGradientEnd { get { return pal.Bg; } }
        public override Color SeparatorDark { get { return pal.Border; } }
        public override Color SeparatorLight { get { return pal.Bg; } }
        public override Color CheckBackground { get { return Hover; } }
        public override Color CheckSelectedBackground { get { return Orange; } }
        public override Color CheckPressedBackground { get { return Orange; } }

        Color Hover
        {
            get
            {
                // Blend the background toward orange for a warm hover tint.
                return Color.FromArgb(
                    pal.Bg.R + (Orange.R - pal.Bg.R) / 4,
                    pal.Bg.G + (Orange.G - pal.Bg.G) / 4,
                    pal.Bg.B + (Orange.B - pal.Bg.B) / 4);
            }
        }
    }

    class TickerMenuRenderer : ToolStripProfessionalRenderer
    {
        readonly Palette pal;
        static readonly Color Orange = Color.FromArgb(247, 147, 26);
        public TickerMenuRenderer(Palette palette)
            : base(new TickerMenuColorTable(palette)) { pal = palette; }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var item = e.Item;
            if (item.Selected && item.Enabled)
            {
                var rect = new Rectangle(Point.Empty, item.Size);
                using (var brush = new SolidBrush(ColorTable.MenuItemSelected))
                    e.Graphics.FillRectangle(brush, rect);
                // Orange accent bar down the left edge of the hovered item.
                using (var brush = new SolidBrush(Orange))
                    e.Graphics.FillRectangle(brush, new Rectangle(0, 0, 3, item.Height));
            }
            else
            {
                base.OnRenderMenuItemBackground(e);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? pal.Price : pal.Stale;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = pal.Sub;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            // Orange tick instead of the classic boxed check.
            var r = e.ImageRectangle;
            using (var pen = new Pen(Orange, 2f))
            {
                e.Graphics.DrawLines(pen, new[]
                {
                    new Point(r.Left + 2, r.Top + r.Height / 2),
                    new Point(r.Left + r.Width / 3, r.Bottom - 3),
                    new Point(r.Right - 2, r.Top + 3),
                });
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
        readonly MoveSoundTracker moveSounds = new MoveSoundTracker();       // core SoundLogic.cs
        readonly TargetCrossingTracker targetCrossing = new TargetCrossingTracker();
        readonly UiSettings ui;    // display preferences (ui.txt)
        UiStrings S;               // text in the current language
        Palette pal;               // colours in the current theme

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
                        // Clamp so a hand-edited value stays in the dialog's valid range.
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
        readonly NotifyIcon tray = new NotifyIcon();
        ContextMenuStrip menu;

        // Bit the mascot (see MascotBox / MoodAssets / core Mood.cs).
        readonly MascotBox mascot = new MascotBox();
        readonly MoodTracker moods = new MoodTracker();
        readonly System.Windows.Forms.Timer mascotTimer = new System.Windows.Forms.Timer();
        Icon appIcon;          // the classic coin icon, used when the mascot is off
        // The two label fonts WE created (and so may dispose). Never dispose a
        // font that was merely inherited: see ApplyFonts.
        Font priceFont;
        Font subFont;
        Font menuFont;        // font of the current menu
        Font olderMenuFont;   // font of the previous menu (see RebuildMenu)
        Icon shownTrayIcon;    // what the tray shows now (avoids redundant updates)
        Mood mood = Mood.Flat;
        int mascotFrame = 0;

        long lastPrice = 0;
        DateTime lastSuccess = DateTime.MinValue;
        bool updating = false;
        bool offline = false;
        bool uiReady = false;
        bool dragging = false;
        Point downScreen;
        Point downLoc;

        static HttpClient CreateHttp()
        {
            var h = new HttpClient();
            // Identify the app honestly instead of pretending to be Chrome.
            string ver = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
            h.DefaultRequestHeaders.UserAgent.ParseAdd("BTCTicker/" + ver);
            h.Timeout = TimeSpan.FromSeconds(10);
            return h;
        }

        static Icon LoadAppIcon()
        {
            try
            {
                using (var stream = Assembly.GetExecutingAssembly()
                        .GetManifestResourceStream("BTCTicker.BTCTicker.ico"))
                {
                    if (stream != null) return new Icon(stream);
                }
            }
            catch { }
            return SystemIcons.Application;
        }

        string FontFamily { get { return ui.ResolvedLanguage == "ja" ? "Yu Gothic UI" : "Segoe UI"; } }
        bool Large { get { return ui.Size == "large"; } }

        public TickerForm()
        {
            alert = new AlertState(LoadAlertPrice());
            ui = UiSettings.Load(SettingsDir);
            S = UiStrings.Get(ui.ResolvedLanguage);
            pal = Palette.For(ui.Theme);

            // NOTE: WinForms auto-scaling (AutoScaleMode.Dpi) must NOT be used
            // here. During layout it converts the default font to a Win32
            // logfont (Font.ToHfont -> Font.ToLogFont), which throws
            // ArgumentException "Parameter is not valid" when the app runs
            // without a full interactive desktop session - that is exactly
            // what failed Store certification in 1.2.0 and 1.2.1, reproduced
            // by the CI launch smoke test. ApplyLayout() instead scales by
            // DeviceDpi, a plain integer that is always safe to read.
            AutoScaleMode = AutoScaleMode.None;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = ui.TopMost;
            Opacity = ui.Opacity / 100.0;
            BackColor = pal.Bg;
            ShowInTaskbar = false;
            Text = "BTC Ticker JPY";
            appIcon = LoadAppIcon();
            // Assigning an icon can throw on some Windows builds (GDI+ rejects
            // the image with "Parameter is not valid") - that is the failure
            // that failed Store certification twice. The ticker must start
            // with or without an icon, so guard each assignment on its own.
            try { Icon = appIcon; }
            catch (Exception ex) { Log.Error("Form icon", ex); }

            priceLabel.ForeColor = pal.Price;
            priceLabel.AutoEllipsis = true;
            priceLabel.Text = "BTC  ---";
            Controls.Add(priceLabel);

            subLabel.ForeColor = pal.Sub;
            subLabel.AutoEllipsis = true;
            subLabel.Text = S.Connecting;
            Controls.Add(subLabel);

            mascot.BackColor = pal.Bg;
            Controls.Add(mascot);

            ApplyFonts();
            ApplyLayout();
            RebuildMenu();

            try { tray.Icon = appIcon; }
            catch (Exception ex) { Log.Error("Tray icon image", ex); }
            tray.Text = "BTC Ticker JPY";
            tray.ContextMenuStrip = menu;
            ApplyMood(Mood.Flat); // Bit's sleepy face until the first price arrives
            ShowTrayIcon();
            tray.MouseDoubleClick += (s, e) => ToggleVisible();

            foreach (Control c in new Control[] { this, priceLabel, subLabel, mascot })
            {
                c.MouseDown += OnDragDown;
                c.MouseMove += OnDragMove;
                c.MouseUp += OnDragUp;
            }

            timer.Interval = 15000;
            timer.Tick += async (s, e) => await UpdatePrice();

            mascotTimer.Interval = 450;
            mascotTimer.Tick += (s, e) => { mascotFrame ^= 1; mascot.Frame = mascotFrame; };
        }

        // Don't steal keyboard focus at sign-in or when the ticker appears.
        protected override bool ShowWithoutActivation { get { return true; } }

        // Tool window = hidden from Alt+Tab, like a real taskbar widget.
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

        bool trayShown = false;

        // The tray icon talks to the Windows shell. If the notification area is
        // not ready when the app starts (fresh sign-in, startup-task launch),
        // showing the icon can throw - that must never take the whole app down.
        // Failures are logged and retried after the first successful price update.
        void ShowTrayIcon()
        {
            if (trayShown) return;
            try
            {
                tray.Visible = true;
                trayShown = true;
            }
            catch (Exception ex) { Log.Error("Tray icon", ex); }
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // The handle exists now, so DeviceDpi is real: re-apply the
            // layout at the monitor's scale before positioning the window.
            ApplyFonts();  // re-apply now the real monitor DPI is known
            ApplyLayout();
            ApplyRoundedCorners();
            // Size is final (DPI-scaled) here, so place the window now.
            // OnLoad is async void, so an exception here would be unhandled -
            // keep the position restore guarded.
            try { Location = LoadPosition() ?? DefaultLocation(); }
            catch (Exception ex) { Log.Error("Restore position", ex); }
            uiReady = true;
            timer.Start();
            await UpdatePrice();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            timer.Stop();
            mascotTimer.Stop();
            tray.Visible = false;
            tray.Dispose();
            SavePosition();
            base.OnFormClosing(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(pal.Border))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        void ApplyRoundedCorners()
        {
            try
            {
                // Windows 11 rounded corners (DWMWA_WINDOW_CORNER_PREFERENCE = 33, ROUND = 2).
                if (Environment.OSVersion.Version.Build >= 22000)
                {
                    int pref = 2;
                    DwmSetWindowAttribute(Handle, 33, ref pref, sizeof(int));
                }
            }
            catch { }
        }

        void ApplyFonts()
        {
            try
            {
                // Create both first, so a failure leaves the labels unchanged.
                // Point sizes ONLY - never GraphicsUnit.Pixel. WinForms'
                // FontCache reads Font.SizeInPoints when measuring text
                // (Label paint); for a pixel-unit font that getter converts
                // via Font.GetHeight(desktop Graphics), which throws
                // ArgumentException "Parameter is not valid" in sessions
                // without a full interactive desktop - CI runners and Store
                // certification machines (smoke failure Dec 13, 2026, the
                // same session class that failed 1.2.0/1.2.1). A point-unit
                // font's SizeInPoints returns Size directly, no GDI+ call.
                // Under PerMonitorV2 the GDI text path scales point sizes by
                // the window's monitor DPI, keeping text in step with the
                // Px()-scaled layout; OnDpiChanged re-applies layout/menu.
                var newPrice = new Font(FontFamily, Large ? 24f : 17f, FontStyle.Bold);
                var newSub = new Font(FontFamily, Large ? 11.5f : 9f);
                priceLabel.Font = newPrice;
                subLabel.Font = newSub;

                // Dispose ONLY the fonts this method created earlier. Before
                // the first call the labels' Font is inherited from the
                // process-wide Control.DefaultFont; disposing THAT shared
                // font (as the old code did) breaks every control created
                // afterwards that reads its font height - TextBox,
                // NumericUpDown, ... - and made "Set alert price" fail with
                // "Parameter is not valid" (Font.GetHeight, see error.log).
                // Diagnosis and fix contributed by Shah, Dec 13, 2026.
                if (priceFont != null) priceFont.Dispose();
                if (subFont != null) subFont.Dispose();
                priceFont = newPrice;
                subFont = newSub;
            }
            catch (Exception ex)
            {
                // A font problem must never stop the ticker from starting;
                // the labels simply keep their current font.
                Log.Error("Apply fonts", ex);
            }
        }

        // Manual display scaling (125%/150%/200%): the layout numbers below
        // are 96-DPI pixels, multiplied by the monitor's real DPI factor.
        // DeviceDpi is only valid once the window handle exists, so OnLoad
        // calls ApplyLayout() again after the form is created; before that
        // it returns 96 and the scale is 1.
        int dpiOverride = 0; // set by OnDpiChanged to the new monitor's DPI
        float UiScale { get { return Math.Max(1f, (dpiOverride > 0 ? dpiOverride : DeviceDpi) / 96f); } }
        int Px(int v) { return (int)Math.Round(v * UiScale); }

        void ApplyLayout()
        {
            bool bit = MascotOn;
            // Room Bit takes at the left; the price text keeps its full width.
            int mw = bit ? Px(Large ? 92 : 66) : 0;
            mascot.Visible = bit;
            if (Large)
            {
                ClientSize = new Size(Px(452) + mw, Px(102));
                mascot.Bounds = new Rectangle(Px(10), Px(11), Px(80), Px(80));
                priceLabel.Location = new Point(Px(14) + mw, Px(10));
                priceLabel.Size = new Size(Px(424), Px(48));
                subLabel.Location = new Point(Px(16) + mw, Px(66));
                subLabel.Size = new Size(Px(424), Px(26));
            }
            else
            {
                ClientSize = new Size(Px(330) + mw, Px(74));
                mascot.Bounds = new Rectangle(Px(8), Px(9), Px(56), Px(56));
                priceLabel.Location = new Point(Px(10) + mw, Px(6));
                priceLabel.Size = new Size(Px(310), Px(34));
                subLabel.Location = new Point(Px(12) + mw, Px(44));
                subLabel.Size = new Size(Px(310), Px(22));
            }
        }

        // Dragging the ticker to a monitor with a different scale (e.g. 100% ->
        // 150%): AutoScaleMode.None means WinForms will not rescale anything,
        // so redo fonts, layout and menu padding for the new DPI ourselves.
        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            if (!uiReady) return;
            try
            {
                dpiOverride = e.DeviceDpiNew;
                ApplyFonts();
                ApplyLayout();
                RebuildMenu();
                ClampToScreen();
                Invalidate();
            }
            catch (Exception ex) { Log.Error("DPI change", ex); }
        }

        void ClampToScreen()
        {
            var area = Screen.FromControl(this).WorkingArea;
            int x = Math.Min(Math.Max(Location.X, area.Left), Math.Max(area.Left, area.Right - Width));
            int y = Math.Min(Math.Max(Location.Y, area.Top), Math.Max(area.Top, area.Bottom - Height));
            Location = new Point(x, y);
        }

        /// <summary>Re-apply language, theme, size, opacity and topmost after a change.</summary>
        void ApplyUi()
        {
            S = UiStrings.Get(ui.ResolvedLanguage);
            pal = Palette.For(ui.Theme);
            BackColor = pal.Bg;
            mascot.BackColor = pal.Bg;
            TopMost = ui.TopMost;
            Opacity = ui.Opacity / 100.0;
            ApplyFonts();
            // Keep the bottom-right corner planted across size changes
            // (Compact <-> Large, mascot on/off): ApplyLayout resizes from
            // the top-left corner, so growing used to push the window away
            // from the screen corner via ClampToScreen and shrinking never
            // moved it back - the ticker drifted and stayed drifted.
            int oldRight = Right, oldBottom = Bottom;
            ApplyLayout();
            if (uiReady)
                Location = new Point(oldRight - Width, oldBottom - Height);
            ApplyMood(mood); // mascot on/off also switches the tray icon
            ClampToScreen();
            Invalidate();
            RebuildMenu();
            if (uiReady) _ = UpdatePrice(); // re-render all text in the new language/colours
        }

        void ChangeUi(Action change)
        {
            change();
            ui.Save(SettingsDir);
            ApplyUi();
            SavePosition();
        }

        static ToolStripMenuItem Radio(string text, bool isChecked, Action onClick)
        {
            var item = new ToolStripMenuItem(text);
            item.Checked = isChecked;
            item.Click += (s, e) => onClick();
            return item;
        }

        static ToolStripMenuItem SubMenu(string text, params ToolStripItem[] items)
        {
            var item = new ToolStripMenuItem(text);
            item.DropDownItems.AddRange(items);
            return item;
        }

        // Applies the ticker look to a menu and all its submenus.
        // Guarded end to end: styling must never break the menu itself -
        // on any failure the classic default renderer stays.
        internal static void StyleMenu(ToolStripDropDown menu, Palette palette,
            Func<int, int> px, Font font)
        {
            try
            {
                menu.Renderer = new TickerMenuRenderer(palette);
                menu.BackColor = palette.Bg;
                menu.ForeColor = palette.Price;
                // One shared font for the menu and all submenus (the owner
                // disposes it); a null font just keeps the default one.
                if (font != null) { try { menu.Font = font; } catch { } }
                foreach (ToolStripItem item in menu.Items)
                {
                    item.ForeColor = palette.Price;
                    item.Padding = new Padding(px(6), px(5), px(6), px(5));
                    var sub = item as ToolStripMenuItem;
                    if (sub != null && sub.HasDropDownItems)
                        StyleMenu(sub.DropDown, palette, px, font);
                }
            }
            catch (Exception ex) { Log.Error("Style menu", ex); }
        }

        void RebuildMenu()
        {
            var old = menu;
            menu = new ContextMenuStrip();

            menu.Items.Add(S.MenuSetAlert, null, (s, e) => ShowAlertPriceDialog());

            var language = SubMenu(S.MenuLanguage,
                Radio(S.MenuLangAuto, ui.Language == "auto", () => ChangeUi(() => ui.Language = "auto")),
                Radio(S.MenuLangEn, ui.Language == "en", () => ChangeUi(() => ui.Language = "en")),
                Radio(S.MenuLangJa, ui.Language == "ja", () => ChangeUi(() => ui.Language = "ja")));
            var theme = SubMenu(S.MenuTheme,
                Radio(S.MenuThemeDark, ui.Theme == "dark", () => ChangeUi(() => ui.Theme = "dark")),
                Radio(S.MenuThemeLight, ui.Theme == "light", () => ChangeUi(() => ui.Theme = "light")));
            var size = SubMenu(S.MenuSize,
                Radio(S.MenuSizeCompact, ui.Size == "compact", () => ChangeUi(() => ui.Size = "compact")),
                Radio(S.MenuSizeLarge, ui.Size == "large", () => ChangeUi(() => ui.Size = "large")));
            var opacity = SubMenu(S.MenuOpacity,
                Radio("100%", ui.Opacity == 100, () => ChangeUi(() => ui.Opacity = 100)),
                Radio("90%", ui.Opacity == 90, () => ChangeUi(() => ui.Opacity = 90)),
                Radio("75%", ui.Opacity == 75, () => ChangeUi(() => ui.Opacity = 75)),
                Radio("50%", ui.Opacity == 50, () => ChangeUi(() => ui.Opacity = 50)));
            var topMost = new ToolStripMenuItem(S.MenuAlwaysOnTop);
            topMost.Checked = ui.TopMost;
            topMost.Click += (s, e) => ChangeUi(() => ui.TopMost = !ui.TopMost);

            var mascotItem = new ToolStripMenuItem(S.MenuMascot);
            mascotItem.Checked = ui.Mascot;
            mascotItem.Enabled = MoodAssets.Available;
            mascotItem.Click += (s, e) => ChangeUi(() => ui.Mascot = !ui.Mascot);

            menu.Items.Add(SubMenu(S.MenuDisplay, language, theme, size, opacity, topMost, mascotItem));

            var soundMove = new ToolStripMenuItem(S.MenuSoundMove);
            soundMove.Checked = ui.SoundMove;
            soundMove.Click += (s, e) =>
            {
                ChangeUi(() => ui.SoundMove = !ui.SoundMove);
                if (ui.SoundMove) TickerSounds.PlayUp(); // preview what you just enabled
            };
            var soundTarget = new ToolStripMenuItem(S.MenuSoundTarget);
            soundTarget.Checked = ui.SoundTarget;
            soundTarget.Click += (s, e) =>
            {
                ChangeUi(() => ui.SoundTarget = !ui.SoundTarget);
                if (ui.SoundTarget) TickerSounds.PlayTarget(); // preview
            };
            menu.Items.Add(SubMenu(S.MenuSounds, soundMove, soundTarget));
            menu.Items.Add(S.MenuShowHide, null, (s, e) => ToggleVisible());
            menu.Items.Add(S.MenuResetPosition, null, (s, e) => { Location = DefaultLocation(); SavePosition(); });
            menu.Items.Add(S.MenuAbout, null, (s, e) => ShowAbout());
            menu.Items.Add(S.MenuOpenLog, null, (s, e) => OpenLogFolder());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(S.MenuExit, null, (s, e) => Close());

            Font newMenuFont = null;
            // Point size only - pixel-unit fonts throw in Font.SizeInPoints
            // on non-interactive sessions (see ApplyFonts).
            try { newMenuFont = new Font(FontFamily, 10f, FontStyle.Regular); }
            catch (Exception ex) { Log.Error("Menu font", ex); }
            StyleMenu(menu, pal, Px, newMenuFont);

            ContextMenuStrip = menu;
            priceLabel.ContextMenuStrip = menu;
            subLabel.ContextMenuStrip = menu;
            mascot.ContextMenuStrip = menu;
            tray.ContextMenuStrip = menu;
            if (old != null) old.Dispose();

            // The old menu may still be mid-click (this runs from its own
            // item's Click handler), so its font must outlive this call:
            // keep the previous font one more generation, dispose the one
            // before that. Never dispose a font a live menu is using.
            if (olderMenuFont != null) olderMenuFont.Dispose();
            olderMenuFont = menuFont;
            menuFont = newMenuFont;
        }

        // ---- Bit the mascot -------------------------------------------------

        /// <summary>Bit is shown when it is switched on AND its pictures loaded.</summary>
        bool MascotOn { get { return ui.Mascot && MoodAssets.Available; } }

        static bool AnimationsAllowed()
        {
            // Respect Windows "Show animations" (accessibility / reduced motion).
            try { return SystemInformation.UIEffectsEnabled; }
            catch { return true; }
        }

        void ApplyMood(Mood m)
        {
            mood = m;
            try
            {
                if (MascotOn)
                {
                    mascot.Mood = m;
                    mascot.SetFace(MoodAssets.Face(m));
                }
            }
            catch (Exception ex) { Log.Error("Apply mood", ex); }
            ApplyTrayIcon(m);
            UpdateMascotAnimation();
        }

        // The tray icon follows the mood too. With the mascot off (or its icons
        // missing) it falls back to the classic coin icon.
        void ApplyTrayIcon(Mood m)
        {
            try
            {
                Icon wanted = ui.Mascot ? MoodAssets.TrayIcon(m) : null;
                if (wanted == null) wanted = appIcon;
                if (wanted == null || ReferenceEquals(wanted, shownTrayIcon)) return;
                tray.Icon = wanted;
                shownTrayIcon = wanted;
            }
            catch (Exception ex) { Log.Error("Tray mood icon", ex); }
        }

        // Only animate while it can be seen: ticker visible, a lively mood,
        // and Windows animations switched on.
        void UpdateMascotAnimation()
        {
            try
            {
                bool moving = MascotOn && Visible && AnimationsAllowed() &&
                    (mood == Mood.Up || mood == Mood.Near || mood == Mood.Alert);
                mascotTimer.Enabled = moving;
                if (!moving && mascotFrame != 0)
                {
                    mascotFrame = 0;
                    mascot.Frame = 0;
                }
            }
            catch (Exception ex) { Log.Error("Mascot animation", ex); }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateMascotAnimation();
        }

        void ToggleVisible()
        {
            if (Visible) Hide();
            else { Show(); _ = UpdatePrice(); }
        }

        Point DefaultLocation()
        {
            try
            {
                var primary = Screen.PrimaryScreen;
                if (primary != null)
                {
                    var area = primary.WorkingArea;
                    int margin = LogicalToDeviceUnits(10);
                    return new Point(area.Right - Width - margin, area.Bottom - Height - margin);
                }
            }
            catch (Exception ex) { Log.Error("Default location", ex); }
            return new Point(100, 100);
        }

        // Remember where the user dragged it, but only restore a spot that is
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
            // The timer, startup and the alert dialog could start overlapping requests.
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
                    Color color = pal.Price;
                    if (lastPrice > 0)
                    {
                        if (price > lastPrice) { arrow = " ▲"; color = pal.Up; }
                        else if (price < lastPrice) { arrow = " ▼"; color = pal.Down; }
                    }
                    priceLabel.ForeColor = color;
                    lastPrice = price;
                    lastSuccess = DateTime.Now;
                    ShowTrayIcon(); // in case the shell was not ready at startup
                    if (offline) { Log.Write("Price update: connection restored"); offline = false; }
                    string priceText = "BTC  ¥" + price.ToString("N0") + arrow;
                    priceLabel.Text = priceText;
                    try { tray.Text = priceText.Length > 63 ? priceText.Substring(0, 63) : priceText; }
                    catch { }

                    var result = alert.Evaluate(price);
                    ApplyMood(moods.Update(price, result));

                    // Optional sounds (right-click -> Sounds). The target
                    // chime fires once when the price crosses the alert
                    // price in either direction (re-arms 0.5% away), and
                    // also when the classic alert first fires - e.g. the
                    // app starts with the price already at the alert.
                    // The up/down chimes need a 0.10% move since the last
                    // reference price, so they never chirp every poll.
                    // Rules live in core SoundLogic.cs (unit-tested);
                    // playback is guarded in TickerSounds.
                    bool crossedTarget = targetCrossing.Update(price, alert.AlertPrice);
                    MoveSound move = moveSounds.Update(price);
                    bool targetChimed = false;
                    if ((crossedTarget || result.ShouldBeep) && ui.SoundTarget)
                    {
                        TickerSounds.PlayTarget();
                        targetChimed = true;
                    }
                    if (!targetChimed && ui.SoundMove)
                    {
                        if (move == MoveSound.Up) TickerSounds.PlayUp();
                        else if (move == MoveSound.Down) TickerSounds.PlayDown();
                    }

                    if (result.AtAlert)
                    {
                        subLabel.ForeColor = pal.Alert;
                        subLabel.Text = S.AtAlert;
                        if (result.ShouldBeep)
                            ShowBalloon(price);
                    }
                    else
                    {
                        subLabel.ForeColor = pal.Sub;
                        subLabel.Text = string.Format(S.SpotBelowFormat,
                            alert.AlertPrice.ToString("N0"), result.PercentAbove.ToString("0.0"));
                    }
                }
            }
            catch (Exception ex)
            {
                // Log only the first failure of an outage, not one line every 15 seconds.
                if (!offline) Log.Error("Price update", ex);
                offline = true;
                ApplyMood(Mood.Flat); // Bit dozes off while the price is stale

                // Make it obvious the shown price is stale instead of silently keeping it.
                subLabel.ForeColor = pal.Sub;
                if (lastPrice > 0)
                {
                    priceLabel.ForeColor = pal.Stale;
                    int mins = (int)(DateTime.Now - lastSuccess).TotalMinutes;
                    subLabel.Text = mins < 1
                        ? S.OfflineRetrying
                        : string.Format(S.OfflineLastUpdateFormat, mins);
                }
                else
                {
                    subLabel.Text = S.Retrying;
                }
            }
            finally
            {
                updating = false;
            }
        }

        void ShowBalloon(long price)
        {
            try
            {
                tray.ShowBalloonTip(5000, "BTC Ticker JPY",
                    string.Format(S.BalloonTextFormat, price.ToString("N0")), ToolTipIcon.Info);
            }
            catch { }
        }

        // Builds the alert-price dialog. Kept separate from
        // ShowAlertPriceDialog so the CI smoke test (--selftest-dialog)
        // constructs the exact same control tree.
        //
        // The price box is a plain TextBox, NOT a NumericUpDown: the
        // NumericUpDown constructor measures the font height
        // (UpDownBase.PreferredHeight -> Font.GetHeight) and that threw
        // ArgumentException "Parameter is not valid" on Shah's Surface,
        // so "Set alert price..." never opened (error.log, Dec 11-12
        // 2026; broken since 1.2.2, surfaced by 1.3.0's error dialog).
        // A TextBox has no such constructor measurement.
        internal static Form CreateAlertPriceDialog(UiStrings strings,
            Func<int, int> px, long currentPrice, out TextBox input)
        {
            var dlg = new Form();
            // No AutoScaleMode here either - see the TickerForm
            // constructor for why (logfont conversion can throw).
            // The layout numbers are 96-DPI pixels scaled manually
            // with px(), exactly like the main window; without this
            // the dialog renders tiny at 150%/200% display scaling.
            // No dlg.Font either: it was the only Form.Font assignment
            // in the app, and font handling is exactly what throws on
            // some machines - the default font is proven (v1.0).
            dlg.AutoScaleMode = AutoScaleMode.None;
            dlg.Text = strings.DialogTitle;
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
            dlg.StartPosition = FormStartPosition.CenterScreen;
            dlg.ClientSize = new Size(px(290), px(120));
            dlg.MaximizeBox = false;
            dlg.MinimizeBox = false;
            dlg.ShowInTaskbar = false;
            dlg.TopMost = true;

            var label = new Label();
            label.Text = strings.DialogLabel;
            label.Location = new Point(px(16), px(14));
            label.Size = new Size(px(260), px(20));
            dlg.Controls.Add(label);

            input = new TextBox();
            input.Location = new Point(px(16), px(40));
            input.Size = new Size(px(180), px(26));
            input.Text = Math.Min(Math.Max(currentPrice, MinAlertPrice), MaxAlertPrice)
                .ToString("N0", CultureInfo.InvariantCulture);
            dlg.Controls.Add(input);

            var yen = new Label();
            yen.Text = "\u00a5";
            yen.Location = new Point(px(202), px(43));
            yen.Size = new Size(px(30), px(20));
            dlg.Controls.Add(yen);

            var ok = new Button();
            ok.Text = "OK";
            ok.Location = new Point(px(104), px(80));
            ok.Size = new Size(px(80), px(28));
            dlg.Controls.Add(ok);

            var cancel = new Button();
            cancel.Text = strings.Cancel;
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Location = new Point(px(192), px(80));
            cancel.Size = new Size(px(80), px(28));
            dlg.Controls.Add(cancel);

            dlg.AcceptButton = ok;
            dlg.CancelButton = cancel;

            // Validate on OK instead of trusting a spinner control:
            // accept digits with optional commas / yen sign / spaces,
            // keep the dialog open with a gentle message if invalid.
            var box = input;
            ok.Click += (s, e) =>
            {
                long value;
                if (TryParseAlertPrice(box.Text, out value))
                {
                    dlg.Tag = value;
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                }
                else
                {
                    MessageBox.Show(dlg, strings.DialogInvalidPrice,
                        strings.DialogTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    box.Focus();
                    box.SelectAll();
                }
            };

            return dlg;
        }

        internal static bool TryParseAlertPrice(string text, out long value)
        {
            // Shared, unit-tested parser (core/PriceParser.cs): also accepts the
            // full-width digits, comma and yen sign a Japanese IME types.
            return PriceParser.TryParse(text, MinAlertPrice, MaxAlertPrice, out value);
        }

        void ShowAlertPriceDialog()
        {
            // Never fail silently: an exception here used to be swallowed by
            // Application.ThreadException, so the menu item looked dead.
            try
            {
                if (!Visible) Show();
                TextBox input;
                using (var dlg = CreateAlertPriceDialog(S, Px, alert.AlertPrice, out input))
                {
                    // The owner is a ShowWithoutActivation tool window and
                    // this is often invoked from the tray menu, so the
                    // dialog could open unseen/unfocused. Force it to the
                    // front and put the caret in the price box.
                    dlg.Shown += (s, e) =>
                    {
                        dlg.Activate();
                        dlg.BringToFront();
                        input.Focus();
                        input.SelectAll();
                    };

                    if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Tag is long)
                    {
                        alert.SetAlertPrice((long)dlg.Tag);
                        targetCrossing.Reset();
                        SaveAlertPrice();
                        _ = UpdatePrice();
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("Set alert price dialog", ex);
                try
                {
                    MessageBox.Show(this,
                        "Could not open the alert price dialog.\n\n" + ex.Message +
                        "\n\nDetails were written to error.log in the BTCTicker settings folder.",
                        "BTC Ticker JPY", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
            }
        }

        void ShowAbout()
        {
            string ver = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
            var r = MessageBox.Show(this,
                string.Format(S.AboutBodyFormat, ver),
                S.AboutTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Information);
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

    }
}
