using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;

namespace BTCTicker.LinuxApp
{
    /// <summary>Colour palette for one theme (same values as the Windows app).</summary>
    struct Palette
    {
        public Color Bg, Border, Price, Sub, Up, Down, Alert, Stale;

        public static Palette For(string theme)
        {
            if (theme == "light")
            {
                return new Palette
                {
                    Bg = Color.Parse("#F3F3F3"), Border = Color.Parse("#CDCDCD"),
                    Price = Color.Parse("#1B1B1B"), Sub = Color.Parse("#5F5F5F"),
                    Up = Color.Parse("#0E7A0D"), Down = Color.Parse("#C52B1C"),
                    Alert = Color.Parse("#9D6D00"), Stale = Color.Parse("#969696"),
                };
            }
            return new Palette
            {
                Bg = Color.Parse("#202020"), Border = Color.Parse("#3E3E3E"),
                Price = Color.Parse("#FFFFFF"), Sub = Color.Parse("#C0C0C0"),
                Up = Color.Parse("#90EE90"), Down = Color.Parse("#FA8072"),
                Alert = Color.Parse("#FFD700"), Stale = Color.Parse("#808080"),
            };
        }
    }

    class MainWindow : Window
    {
        const long DefaultAlertPrice = 9200000;
        const long MinAlertPrice = 1;
        const long MaxAlertPrice = 1000000000;
        const string ApiUrl = "https://api.bitflyer.com/v1/ticker?product_code=BTC_JPY";
        const string PrivacyUrl = "https://sites.google.com/view/btcticker-privacy";

        readonly BTCTicker.AlertState alert;
        readonly BTCTicker.UiSettings ui;
        BTCTicker.UiStrings S;
        Palette pal;

        static string SettingsDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BTCTicker");
            }
        }

        // Same files as the Windows app: settings.txt (alert price), position.txt, ui.txt.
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
                        return Math.Min(Math.Max(v, MinAlertPrice), MaxAlertPrice);
                }
            }
            catch (Exception ex) { BTCTicker.Log.Error("Load settings", ex); }
            return DefaultAlertPrice;
        }

        void SaveAlertPrice()
        {
            try
            {
                Directory.CreateDirectory(SettingsDir);
                File.WriteAllText(SettingsPath, alert.AlertPrice.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception ex) { BTCTicker.Log.Error("Save settings", ex); }
        }

        static readonly HttpClient Http = CreateHttp();

        static HttpClient CreateHttp()
        {
            var h = new HttpClient();
            string ver = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
            h.DefaultRequestHeaders.UserAgent.ParseAdd("BTCTicker/" + ver);
            h.Timeout = TimeSpan.FromSeconds(10);
            return h;
        }

        readonly Border root = new Border();
        readonly TextBlock priceLabel = new TextBlock();
        readonly TextBlock subLabel = new TextBlock();
        readonly TextBlock signalLabel = new TextBlock(); // signal badge (core Signal.cs)
        readonly BTCTicker.CandleStore candles = BTCTicker.CandleStore.Load(SettingsDir);
        BTCTicker.SignalResult lastSignal;
        string lastSignalMenuKey = "";
        readonly DispatcherTimer timer = new DispatcherTimer();
        TrayIcon tray;

        long lastPrice = 0;
        DateTime lastSuccess = DateTime.MinValue;
        bool updating = false;
        bool offline = false;
        bool uiReady = false;

        bool Large { get { return ui.Size == "large"; } }
        string FontFamilyName
        {
            get
            {
                return ui.ResolvedLanguage == "ja"
                    ? "Yu Gothic UI, Noto Sans CJK JP, Noto Sans, sans-serif"
                    : "Segoe UI, Noto Sans, sans-serif";
            }
        }

        public MainWindow()
        {
            alert = new BTCTicker.AlertState(LoadAlertPrice());
            ui = BTCTicker.UiSettings.Load(SettingsDir);
            S = BTCTicker.UiStrings.Get(ui.ResolvedLanguage);
            pal = Palette.For(ui.Theme);

            Title = "BTC Ticker JPY";
            SystemDecorations = SystemDecorations.None;
            TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
            Background = Brushes.Transparent;
            CanResize = false;
            ShowInTaskbar = false;
            Topmost = ui.TopMost;
            Opacity = ui.Opacity / 100.0;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Icon = LoadIcon();

            priceLabel.Text = "BTC  ---";
            priceLabel.FontWeight = FontWeight.Bold;
            priceLabel.TextTrimming = TextTrimming.CharacterEllipsis;
            subLabel.Text = S.Connecting;
            subLabel.TextTrimming = TextTrimming.CharacterEllipsis;
            signalLabel.TextTrimming = TextTrimming.CharacterEllipsis;

            var stack = new StackPanel();
            stack.Children.Add(priceLabel);
            stack.Children.Add(subLabel);
            stack.Children.Add(signalLabel);
            root.Child = stack;
            root.CornerRadius = new CornerRadius(14);
            root.BorderThickness = new Thickness(1);
            Content = root;

            ApplyTheme();
            ApplyLayout();
            RebuildMenu();
            SetupTray();

            root.PointerPressed += OnPointerPressed;
            root.PointerReleased += (s, e) => SavePosition();
            priceLabel.PointerPressed += OnPointerPressed;
            subLabel.PointerPressed += OnPointerPressed;
            signalLabel.PointerPressed += OnPointerPressed;

            Opened += async (s, e) =>
            {
                Position = LoadPosition() ?? DefaultPosition();
                uiReady = true;
                timer.Start();
                await UpdatePrice();
            };
            Closed += (s, e) =>
            {
                timer.Stop();
                if (tray != null) tray.IsVisible = false;
                try { candles.Save(SettingsDir, true); } catch { }
                SavePosition();
            };

            timer.Interval = TimeSpan.FromSeconds(15);
            timer.Tick += async (s, e) => await UpdatePrice();
        }

        WindowIcon LoadIcon()
        {
            try
            {
                using (var stream = Assembly.GetExecutingAssembly()
                        .GetManifestResourceStream("BTCTicker.LinuxApp.icon.png"))
                {
                    if (stream != null) return new WindowIcon(stream);
                }
            }
            catch { }
            return null;
        }

        void SetupTray()
        {
            try
            {
                tray = new TrayIcon
                {
                    Icon = LoadIcon(),
                    ToolTipText = "BTC Ticker JPY",
                    IsVisible = true,
                };
                var menu = new NativeMenu();
                var showHide = new NativeMenuItem(S.MenuShowHide);
                showHide.Click += (s, e) => ToggleVisible();
                var setAlert = new NativeMenuItem(S.MenuSetAlert);
                setAlert.Click += async (s, e) => await ShowAlertPriceDialog();
                var exit = new NativeMenuItem(S.MenuExit);
                exit.Click += (s, e) => Close();
                menu.Items.Add(showHide);
                menu.Items.Add(setAlert);
                menu.Items.Add(new NativeMenuItemSeparator());
                menu.Items.Add(exit);
                tray.Menu = menu;
                tray.Clicked += (s, e) => ToggleVisible();
                TrayIcon.SetIcons(Application.Current, new TrayIcons { tray });
            }
            catch (Exception ex) { BTCTicker.Log.Error("Tray icon", ex); }
        }

        void ToggleVisible()
        {
            if (IsVisible) Hide();
            else { Show(); _ = UpdatePrice(); }
        }

        void OnPointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                BeginMoveDrag(e);
        }

        void ApplyTheme()
        {
            root.Background = new SolidColorBrush(pal.Bg);
            root.BorderBrush = new SolidColorBrush(pal.Border);
            priceLabel.Foreground = new SolidColorBrush(pal.Price);
            subLabel.Foreground = new SolidColorBrush(pal.Sub);
            signalLabel.Foreground = new SolidColorBrush(pal.Sub);
            var ff = new FontFamily(FontFamilyName);
            priceLabel.FontFamily = ff;
            subLabel.FontFamily = ff;
            signalLabel.FontFamily = ff;
            priceLabel.FontSize = Large ? 32 : 23;
            subLabel.FontSize = Large ? 15 : 12;
            signalLabel.FontSize = Large ? 15 : 12;
        }

        void ApplyLayout()
        {
            signalLabel.IsVisible = ui.Signal;
            if (Large)
            {
                Width = 452; Height = ui.Signal ? 128 : 102;
                priceLabel.Margin = new Thickness(14, 8, 14, 0);
                priceLabel.Width = 424;
                subLabel.Margin = new Thickness(16, 4, 14, 0);
                subLabel.Width = 420;
                signalLabel.Margin = new Thickness(16, 2, 14, 0);
                signalLabel.Width = 420;
            }
            else
            {
                Width = 330; Height = ui.Signal ? 94 : 74;
                priceLabel.Margin = new Thickness(12, 6, 12, 0);
                priceLabel.Width = 306;
                subLabel.Margin = new Thickness(14, 3, 12, 0);
                subLabel.Width = 302;
                signalLabel.Margin = new Thickness(14, 1, 12, 0);
                signalLabel.Width = 302;
            }
        }

        void ApplyUi()
        {
            S = BTCTicker.UiStrings.Get(ui.ResolvedLanguage);
            pal = Palette.For(ui.Theme);
            Topmost = ui.TopMost;
            Opacity = ui.Opacity / 100.0;
            ApplyTheme();
            ApplyLayout();
            ClampToScreen();
            RebuildMenu();
            SetupTrayText();
            if (uiReady) _ = UpdatePrice();
        }

        void SetupTrayText()
        {
            // Tray menu labels follow the language too: rebuild by recreating the menu.
            if (tray == null) return;
            var menu = new NativeMenu();
            var showHide = new NativeMenuItem(S.MenuShowHide);
            showHide.Click += (s, e) => ToggleVisible();
            var setAlert = new NativeMenuItem(S.MenuSetAlert);
            setAlert.Click += async (s, e) => await ShowAlertPriceDialog();
            var exit = new NativeMenuItem(S.MenuExit);
            exit.Click += (s, e) => Close();
            menu.Items.Add(showHide);
            menu.Items.Add(setAlert);
            menu.Items.Add(new NativeMenuItemSeparator());
            menu.Items.Add(exit);
            tray.Menu = menu;
        }

        void ChangeUi(Action change)
        {
            change();
            ui.Save(SettingsDir);
            ApplyUi();
            SavePosition();
        }

        MenuItem Radio(string text, bool isChecked, Action onClick)
        {
            var item = new MenuItem { Header = text, ToggleType = MenuItemToggleType.Radio, IsChecked = isChecked };
            item.Click += (s, e) => onClick();
            return item;
        }

        MenuItem Check(string text, bool isChecked, Action onClick)
        {
            var item = new MenuItem { Header = text, ToggleType = MenuItemToggleType.CheckBox, IsChecked = isChecked };
            item.Click += (s, e) => onClick();
            return item;
        }

        MenuItem Sub(string text, params MenuItem[] items)
        {
            var item = new MenuItem { Header = text };
            foreach (var i in items) item.Items.Add(i);
            return item;
        }

        MenuItem Plain(string text, Action onClick)
        {
            var item = new MenuItem { Header = text };
            item.Click += (s, e) => onClick();
            return item;
        }

        void RebuildMenu()
        {
            var menu = new ContextMenu();

            menu.Items.Add(Plain(S.MenuSetAlert, async () => await ShowAlertPriceDialog()));

            var language = Sub(S.MenuLanguage,
                Radio(S.MenuLangAuto, ui.Language == "auto", () => ChangeUi(() => ui.Language = "auto")),
                Radio(S.MenuLangEn, ui.Language == "en", () => ChangeUi(() => ui.Language = "en")),
                Radio(S.MenuLangJa, ui.Language == "ja", () => ChangeUi(() => ui.Language = "ja")));
            var theme = Sub(S.MenuTheme,
                Radio(S.MenuThemeDark, ui.Theme == "dark", () => ChangeUi(() => ui.Theme = "dark")),
                Radio(S.MenuThemeLight, ui.Theme == "light", () => ChangeUi(() => ui.Theme = "light")));
            var size = Sub(S.MenuSize,
                Radio(S.MenuSizeCompact, ui.Size == "compact", () => ChangeUi(() => ui.Size = "compact")),
                Radio(S.MenuSizeLarge, ui.Size == "large", () => ChangeUi(() => ui.Size = "large")));
            var opacity = Sub(S.MenuOpacity,
                Radio("100%", ui.Opacity == 100, () => ChangeUi(() => ui.Opacity = 100)),
                Radio("90%", ui.Opacity == 90, () => ChangeUi(() => ui.Opacity = 90)),
                Radio("75%", ui.Opacity == 75, () => ChangeUi(() => ui.Opacity = 75)),
                Radio("50%", ui.Opacity == 50, () => ChangeUi(() => ui.Opacity = 50)));
            var topMost = Check(S.MenuAlwaysOnTop, ui.TopMost, () => ChangeUi(() => ui.TopMost = !ui.TopMost));

            menu.Items.Add(Sub(S.MenuDisplay, language, theme, size, opacity, topMost));
            var sigInfo = new MenuItem { Header = BTCTicker.SignalText.Badge(S, lastSignal) + " - " + BTCTicker.SignalText.Reason(S, lastSignal), IsEnabled = false };
            var sigZones = new MenuItem { Header = BTCTicker.SignalText.ZonesLine(S, lastSignal), IsEnabled = false };
            var sigDisclaimer = new MenuItem { Header = S.SignalDisclaimer, IsEnabled = false };
            menu.Items.Add(Sub(S.MenuSignal + ": " + BTCTicker.SignalText.Badge(S, lastSignal),
                sigInfo, sigZones, sigDisclaimer,
                Check(S.MenuSignalShow, ui.Signal, () => ChangeUi(() => ui.Signal = !ui.Signal))));
            menu.Items.Add(Plain(S.MenuShowHide, () => ToggleVisible()));
            menu.Items.Add(Plain(S.MenuResetPosition, () => { Position = DefaultPosition(); SavePosition(); }));
            menu.Items.Add(Plain(S.MenuAbout, () => ShowAbout()));
            menu.Items.Add(Plain(S.MenuOpenLog, () => OpenLogFolder()));
            menu.Items.Add(new Separator());
            menu.Items.Add(Plain(S.MenuExit, () => Close()));

            root.ContextMenu = menu;
            priceLabel.ContextMenu = menu;
            subLabel.ContextMenu = menu;
            signalLabel.ContextMenu = menu;
        }

        PixelPoint DefaultPosition()
        {
            var screen = Screens.Primary;
            if (screen == null) return new PixelPoint(100, 100);
            var area = screen.WorkingArea;
            int w = (int)Math.Ceiling(Width * RenderScaling);
            int h = (int)Math.Ceiling(Height * RenderScaling);
            return new PixelPoint(area.Right - w - 10, area.Bottom - h - 10);
        }

        PixelPoint? LoadPosition()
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
                    int w = (int)Math.Ceiling(Width * RenderScaling);
                    int h = (int)Math.Ceiling(Height * RenderScaling);
                    var r = new PixelRect(x, y, w, h);
                    foreach (var s in Screens.All)
                    {
                        var overlap = s.WorkingArea.Intersect(r);
                        if (overlap.Width >= w / 2 && overlap.Height >= h / 2)
                            return new PixelPoint(x, y);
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
                    Position.X.ToString(CultureInfo.InvariantCulture) + "," +
                    Position.Y.ToString(CultureInfo.InvariantCulture));
            }
            catch { }
        }

        void ClampToScreen()
        {
            var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
            if (screen == null) return;
            var area = screen.WorkingArea;
            int w = (int)Math.Ceiling(Width * RenderScaling);
            int h = (int)Math.Ceiling(Height * RenderScaling);
            int x = Math.Min(Math.Max(Position.X, area.X), Math.Max(area.X, area.Right - w));
            int y = Math.Min(Math.Max(Position.Y, area.Y), Math.Max(area.Y, area.Bottom - h));
            Position = new PixelPoint(x, y);
        }

        async Task UpdatePrice()
        {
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
                    var color = pal.Price;
                    if (lastPrice > 0)
                    {
                        if (price > lastPrice) { arrow = " ▲"; color = pal.Up; }
                        else if (price < lastPrice) { arrow = " ▼"; color = pal.Down; }
                    }
                    priceLabel.Foreground = new SolidColorBrush(color);
                    lastPrice = price;
                    lastSuccess = DateTime.Now;
                    if (offline) { BTCTicker.Log.Write("Price update: connection restored"); offline = false; }
                    string priceText = "BTC  ¥" + price.ToString("N0") + arrow;
                    priceLabel.Text = priceText;
                    if (tray != null) tray.ToolTipText = priceText;

                    var result = alert.Evaluate(price);
                    // Subtext always shows the signed distance to the alert
                    // (above/below/at), even when the alert is a target set
                    // above the current price.
                    subLabel.Text = AlertSubtext.Format(S, alert.AlertPrice, result);
                    if (result.AtAlert)
                    {
                        subLabel.Foreground = new SolidColorBrush(pal.Alert);
                        if (result.ShouldBeep) PlayAlert();
                    }
                    else
                    {
                        subLabel.Foreground = new SolidColorBrush(pal.Sub);
                    }

                    // Signal (core Signal.cs), guarded like Windows.
                    try
                    {
                        bool newHour = candles.AddPrice(DateTime.UtcNow, price);
                        candles.Save(SettingsDir, newHour);
                        lastSignal = BTCTicker.SignalEngine.Evaluate(
                            candles.ClosedCandles(DateTime.UtcNow), price,
                            alert.AlertPrice, ui.ManualSignalZones);
                        signalLabel.Text = BTCTicker.SignalText.Badge(S, lastSignal) +
                            " - " + BTCTicker.SignalText.Reason(S, lastSignal);
                        signalLabel.Foreground = new SolidColorBrush(
                            lastSignal.Kind == BTCTicker.SignalKind.Buy ? pal.Up :
                            lastSignal.Kind == BTCTicker.SignalKind.SellHoldCash ? pal.Down : pal.Sub);
                        string key = lastSignal.Kind + "|" + lastSignal.Reason + "|" +
                            lastSignal.Attempts + "|" + ui.ResolvedLanguage;
                        if (key != lastSignalMenuKey)
                        {
                            lastSignalMenuKey = key;
                            if (uiReady) RebuildMenu();
                        }
                    }
                    catch (Exception ex) { BTCTicker.Log.Error("Signal", ex); }
                }
            }
            catch (Exception ex)
            {
                if (!offline) BTCTicker.Log.Error("Price update", ex);
                offline = true;

                subLabel.Foreground = new SolidColorBrush(pal.Sub);
                if (lastPrice > 0)
                {
                    priceLabel.Foreground = new SolidColorBrush(pal.Stale);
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

        void PlayAlert()
        {
            // Best effort on Linux: play a generated beep through PulseAudio/ALSA if present.
            _ = Task.Run(async () =>
            {
                try
                {
                    string wav = Path.Combine(Path.GetTempPath(), "btcticker-beep.wav");
                    if (!File.Exists(wav)) File.WriteAllBytes(wav, MakeBeepWav());
                    for (int i = 0; i < 3; i++)
                    {
                        try { Process.Start(new ProcessStartInfo("paplay", "\"" + wav + "\"") { UseShellExecute = false }); }
                        catch { try { Process.Start(new ProcessStartInfo("aplay", "\"" + wav + "\"") { UseShellExecute = false }); } catch { } }
                        await Task.Delay(700);
                    }
                }
                catch { }
            });
        }

        static byte[] MakeBeepWav()
        {
            int rate = 22050, ms = 180;
            int samples = rate * ms / 1000;
            using (var ms2 = new MemoryStream())
            using (var w = new BinaryWriter(ms2))
            {
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + samples * 2);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(samples * 2);
                for (int i = 0; i < samples; i++)
                {
                    double t = (double)i / rate;
                    short v = (short)(Math.Sin(2 * Math.PI * 880 * t) * 12000);
                    w.Write(v);
                }
                return ms2.ToArray();
            }
        }

        async Task ShowAlertPriceDialog()
        {
            if (!IsVisible) Show();
            var dlg = new AlertPriceDialog(S, FontFamilyName, pal, alert.AlertPrice, lastPrice);
            var result = await dlg.ShowDialog<long?>(this);
            if (result.HasValue)
            {
                alert.SetAlertPrice(Math.Min(Math.Max(result.Value, MinAlertPrice), MaxAlertPrice));
                SaveAlertPrice();
                _ = UpdatePrice();
            }
        }

        void ShowAbout()
        {
            string ver = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
            var dlg = new AboutDialog(S, FontFamilyName, string.Format(S.AboutBodyFormat, ver));
            dlg.OpenPrivacyRequested += (s, e) =>
            {
                try { Process.Start(new ProcessStartInfo(PrivacyUrl) { UseShellExecute = true }); }
                catch { }
            };
            _ = dlg.ShowDialog(this);
        }

        void OpenLogFolder()
        {
            try
            {
                Directory.CreateDirectory(BTCTicker.Log.Folder);
                Process.Start(new ProcessStartInfo(BTCTicker.Log.Folder) { UseShellExecute = true });
            }
            catch (Exception ex) { BTCTicker.Log.Error("Open log folder", ex); }
        }
    }

    class AlertPriceDialog : Window
    {
        readonly TextBox input = new TextBox();

        public AlertPriceDialog(BTCTicker.UiStrings S, string fontFamily, Palette pal,
            long alertPrice, long currentPrice)
        {
            Title = S.DialogTitle;
            Width = 392; Height = 330;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = new FontFamily(fontFamily);
            Background = new SolidColorBrush(pal.Bg);

            var accent = Color.Parse("#F7931A"); // Bitcoin orange
            bool dark = pal.Bg.R < 128;
            var chipBg = new SolidColorBrush(Color.Parse(dark ? "#343434" : "#E8E8E8"));
            var fieldBg = new SolidColorBrush(Color.Parse(dark ? "#2D2D2D" : "#FFFFFF"));

            TextBlock Label(string text, double size, Color color, FontWeight weight = FontWeight.Normal)
            {
                return new TextBlock
                {
                    Text = text, FontSize = size, FontWeight = weight,
                    Foreground = new SolidColorBrush(color),
                    Margin = new Thickness(20, 0, 20, 0),
                };
            }
            Button Chip(string text, double width, double height = 30)
            {
                return new Button
                {
                    Content = text, Width = width, Height = height,
                    Background = chipBg,
                    Foreground = new SolidColorBrush(pal.Price),
                    BorderBrush = new SolidColorBrush(pal.Border),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                    VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
                    Focusable = false,
                };
            }

            var stack = new StackPanel { Spacing = 0 };
            var title = Label(S.DialogLabel, 15, pal.Price);
            title.Margin = new Thickness(20, 16, 20, 0);
            stack.Children.Add(title);
            var current = Label(currentPrice > 0
                    ? string.Format(S.DialogCurrentFormat,
                        currentPrice.ToString("N0", CultureInfo.InvariantCulture))
                    : S.DialogCurrentUnknown,
                13, pal.Sub);
            current.Margin = new Thickness(20, 4, 20, 0);
            stack.Children.Add(current);

            input.Text = Math.Min(Math.Max(alertPrice, 1), 1000000000)
                .ToString("N0", CultureInfo.InvariantCulture);
            input.FontSize = 22;
            input.FontWeight = FontWeight.Bold;
            input.TextAlignment = Avalonia.Media.TextAlignment.Center;
            input.Background = fieldBg;
            input.Foreground = new SolidColorBrush(pal.Price);
            input.BorderBrush = new SolidColorBrush(pal.Border);
            input.CornerRadius = new CornerRadius(6);
            input.Width = 208; input.Height = 44;
            input.VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center;

            var minus = Chip("−", 48, 44); minus.FontSize = 22;
            var plus = Chip("+", 48, 44); plus.FontSize = 22;
            var yen = Label("¥", 15, pal.Sub);
            yen.Margin = new Thickness(4, 12, 4, 0);
            var row = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                Margin = new Thickness(20, 14, 20, 0), Spacing = 8,
            };
            row.Children.Add(minus);
            row.Children.Add(input);
            row.Children.Add(yen);
            row.Children.Add(plus);
            stack.Children.Add(row);

            var distance = Label("", 14, pal.Up, FontWeight.Bold);
            distance.TextAlignment = Avalonia.Media.TextAlignment.Center;
            distance.Margin = new Thickness(20, 8, 20, 0);
            stack.Children.Add(distance);

            long step = 10000;
            void SetValue(long v)
            {
                input.Text = Math.Min(Math.Max(v, 1), 1000000000)
                    .ToString("N0", CultureInfo.InvariantCulture);
            }
            void Adjust(long delta)
            {
                long v;
                if (!BTCTicker.PriceParser.TryParse(input.Text, 1, 1000000000, out v))
                    v = Math.Min(Math.Max(alertPrice, 1), 1000000000);
                SetValue(BTCTicker.AlertDistance.Adjust(v, delta, 1, 1000000000));
            }
            void UpdateDistance()
            {
                long v;
                if (currentPrice > 0 &&
                    BTCTicker.PriceParser.TryParse(input.Text, 1, 1000000000, out v))
                {
                    distance.Text = BTCTicker.AlertSubtext.FormatDistance(S, v, currentPrice);
                    distance.Foreground = new SolidColorBrush(pal.Up);
                }
                else if (currentPrice > 0)
                {
                    distance.Text = S.DialogInvalidPrice;
                    distance.Foreground = new SolidColorBrush(pal.Down);
                }
                else distance.Text = "";
            }
            input.TextChanged += (s, e) => UpdateDistance();
            UpdateDistance();

            // Step selector + quick set, same layout as Windows.
            var stepRow = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                Margin = new Thickness(20, 14, 20, 0), Spacing = 8,
            };
            var stepLabel = Label(S.DialogStepLabel, 13, pal.Sub);
            stepLabel.Margin = new Thickness(0, 6, 8, 0);
            stepLabel.Width = 76;
            stepRow.Children.Add(stepLabel);
            var stepButtons = new System.Collections.Generic.List<Button>();
            foreach (long stepValue in new long[] { 1000, 10000, 100000 })
            {
                long captured = stepValue;
                var b = Chip("¥" + stepValue.ToString("N0", CultureInfo.InvariantCulture), 84);
                stepButtons.Add(b);
                b.Click += (s, e) =>
                {
                    step = captured;
                    foreach (var other in stepButtons)
                    {
                        bool selected = other == b;
                        other.Background = selected
                            ? new SolidColorBrush(accent) : chipBg;
                        other.Foreground = new SolidColorBrush(
                            selected ? Colors.Black : pal.Price);
                        other.FontWeight = selected ? FontWeight.Bold : FontWeight.Normal;
                    }
                };
                stepRow.Children.Add(b);
            }
            stepButtons[1].Background = new SolidColorBrush(accent);
            stepButtons[1].Foreground = new SolidColorBrush(Colors.Black);
            stepButtons[1].FontWeight = FontWeight.Bold;
            stack.Children.Add(stepRow);

            var quickRow = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                Margin = new Thickness(20, 10, 20, 0), Spacing = 6,
            };
            var quickLabel = Label(S.DialogQuickSetLabel, 13, pal.Sub);
            quickLabel.Margin = new Thickness(0, 6, 8, 0);
            quickLabel.Width = 76;
            quickRow.Children.Add(quickLabel);
            double[] quickPercents = { 5, 10, 20, 0 };
            string[] quickLabels = { "−5%", "−10%", "−20%", S.DialogQuickCurrent };
            for (int i = 0; i < quickPercents.Length; i++)
            {
                double pct = quickPercents[i];
                var b = Chip(quickLabels[i], 64);
                b.IsEnabled = currentPrice > 0;
                b.Click += (s, e) =>
                {
                    if (currentPrice > 0)
                        SetValue(BTCTicker.AlertDistance.QuickSetPrice(currentPrice, pct));
                };
                quickRow.Children.Add(b);
            }
            stack.Children.Add(quickRow);

            // +/−: click, hold to repeat, arrow keys, mouse wheel.
            foreach (var pair in new[]
                     {
                         new System.Collections.Generic.KeyValuePair<Button, long>(minus, -1),
                         new System.Collections.Generic.KeyValuePair<Button, long>(plus, 1),
                     })
            {
                var button = pair.Key;
                long sign = pair.Value;
                var repeat = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
                repeat.Tick += (s, e) =>
                {
                    repeat.Interval = TimeSpan.FromMilliseconds(60);
                    Adjust(sign * step);
                };
                DateTime lastPress = DateTime.MinValue;
                button.PointerPressed += (s, e) =>
                {
                    lastPress = DateTime.Now;
                    Adjust(sign * step);
                    repeat.Interval = TimeSpan.FromMilliseconds(450);
                    repeat.Start();
                };
                button.PointerReleased += (s, e) => repeat.Stop();
                button.PointerExited += (s, e) => repeat.Stop();
                button.Click += (s, e) =>
                {
                    if ((DateTime.Now - lastPress).TotalMilliseconds > 700)
                        Adjust(sign * step);
                };
                Closed += (s, e) => repeat.Stop();
            }
            input.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Up) { Adjust(step); e.Handled = true; }
                else if (e.Key == Key.Down) { Adjust(-step); e.Handled = true; }
                else if (e.Key == Key.PageUp) { Adjust(step * 10); e.Handled = true; }
                else if (e.Key == Key.PageDown) { Adjust(-step * 10); e.Handled = true; }
            };
            input.PointerWheelChanged += (s, e) =>
            {
                if (e.Delta.Y != 0) Adjust((e.Delta.Y > 0 ? 1 : -1) * step);
                e.Handled = true;
            };

            var cancel = Chip(S.Cancel, 92, 36);
            cancel.Focusable = true;
            var ok = Chip(S.DialogSetAlert, 92, 36);
            ok.Background = new SolidColorBrush(accent);
            ok.Foreground = new SolidColorBrush(Colors.Black);
            ok.FontWeight = FontWeight.Bold;
            ok.Focusable = true;
            // Invalid input keeps the dialog open with a message. The shared
            // parser also accepts full-width digits from a Japanese IME.
            ok.Click += (s, e) =>
            {
                long v;
                if (BTCTicker.PriceParser.TryParse(input.Text, 1, 1000000000, out v))
                    Close(v);
                else
                {
                    distance.Text = S.DialogInvalidPrice;
                    distance.Foreground = new SolidColorBrush(pal.Down);
                    input.Focus();
                    input.SelectAll();
                }
            };
            cancel.Click += (s, e) => Close(null);
            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { ok.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); e.Handled = true; }
                else if (e.Key == Key.Escape) { Close(null); e.Handled = true; }
            };

            var buttons = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                Margin = new Thickness(20, 18, 20, 0), Spacing = 8,
            };
            buttons.Children.Add(cancel);
            buttons.Children.Add(ok);
            stack.Children.Add(buttons);
            Content = stack;

            Opened += (s, e) => { input.Focus(); input.SelectAll(); };
        }
    }

    class AboutDialog : Window
    {
        public event EventHandler OpenPrivacyRequested;

        public AboutDialog(BTCTicker.UiStrings S, string fontFamily, string body)
        {
            Title = S.AboutTitle;
            Width = 380; Height = 240;
            CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = new FontFamily(fontFamily);

            var text = new TextBlock
            {
                Text = body,
                Margin = new Thickness(16),
                TextWrapping = TextWrapping.Wrap,
            };
            var yes = new Button { Content = "Yes", Width = 84 };
            var no = new Button { Content = "No", Width = 84 };
            yes.Click += (s, e) => { OpenPrivacyRequested?.Invoke(this, EventArgs.Empty); Close(); };
            no.Click += (s, e) => Close();

            var buttons = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                Margin = new Thickness(16, 0, 16, 12),
                Spacing = 8,
            };
            buttons.Children.Add(yes);
            buttons.Children.Add(no);

            var stack = new StackPanel();
            stack.Children.Add(text);
            stack.Children.Add(buttons);
            Content = stack;
        }
    }
}
