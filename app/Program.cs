using System;
using System.Drawing;
using System.IO;
using System.Media;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BTCTicker
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TickerForm());
        }
    }

    class TickerForm : Form
    {
        const long DefaultAlertPrice = 9200000; // JPY; user can change it via the right-click menu
        const string ApiUrl = "https://api.bitflyer.com/v1/ticker?product_code=BTC_JPY";

        long alertPrice;

        static string SettingsPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BTCTicker", "settings.txt");
            }
        }

        static long LoadAlertPrice()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    long v;
                    if (long.TryParse(File.ReadAllText(SettingsPath).Trim(), out v) && v > 0)
                        return v;
                }
            }
            catch { }
            return DefaultAlertPrice;
        }

        void SaveAlertPrice()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                File.WriteAllText(SettingsPath, alertPrice.ToString());
            }
            catch { }
        }

        static readonly HttpClient Http = CreateHttp();

        readonly Label priceLabel = new Label();
        readonly Label subLabel = new Label();
        readonly Timer timer = new Timer();

        long lastPrice = 0;
        bool alerted = false;
        bool dragging = false;
        Point downScreen;
        Point downLoc;

        static HttpClient CreateHttp()
        {
            var h = new HttpClient();
            h.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36");
            h.Timeout = TimeSpan.FromSeconds(10);
            return h;
        }

        public TickerForm()
        {
            alertPrice = LoadAlertPrice();

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(330, 74);
            TopMost = true;
            BackColor = Color.FromArgb(32, 32, 32);
            ShowInTaskbar = false;

            var area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(area.Right - 350, area.Bottom - 84);

            priceLabel.Location = new Point(10, 6);
            priceLabel.Size = new Size(310, 34);
            priceLabel.Font = new Font("Segoe UI", 17f, FontStyle.Bold);
            priceLabel.ForeColor = Color.White;
            priceLabel.Text = "BTC  ---";
            Controls.Add(priceLabel);

            subLabel.Location = new Point(12, 44);
            subLabel.Size = new Size(310, 22);
            subLabel.Font = new Font("Segoe UI", 9f);
            subLabel.ForeColor = Color.Silver;
            subLabel.Text = "bitFlyer - connecting...";
            Controls.Add(subLabel);

            var menu = new ContextMenuStrip();
            menu.Items.Add("Set alert price...", null, (s, e) => ShowAlertPriceDialog());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit ticker", null, (s, e) => Close());
            ContextMenuStrip = menu;
            priceLabel.ContextMenuStrip = menu;
            subLabel.ContextMenuStrip = menu;

            foreach (Control c in new Control[] { this, priceLabel, subLabel })
            {
                c.MouseDown += OnDragDown;
                c.MouseMove += OnDragMove;
                c.MouseUp += (s, e) => dragging = false;
            }

            timer.Interval = 15000;
            timer.Tick += async (s, e) => await UpdatePrice();
            timer.Start();

            Shown += async (s, e) => await UpdatePrice();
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

        async Task UpdatePrice()
        {
            try
            {
                string json = await Http.GetStringAsync(ApiUrl);
                using (var doc = JsonDocument.Parse(json))
                {
                    long price = (long)doc.RootElement.GetProperty("ltp").GetDouble();
                    string arrow = "";
                    if (lastPrice > 0)
                    {
                        if (price > lastPrice) { arrow = " \u25B2"; priceLabel.ForeColor = Color.LightGreen; }
                        else if (price < lastPrice) { arrow = " \u25BC"; priceLabel.ForeColor = Color.Salmon; }
                        else { priceLabel.ForeColor = Color.White; }
                    }
                    lastPrice = price;
                    priceLabel.Text = "BTC  \u00A5" + price.ToString("N0") + arrow;

                    if (price <= alertPrice)
                    {
                        subLabel.Text = "AT YOUR ALERT PRICE - check bitFlyer";
                        if (!alerted)
                        {
                            alerted = true;
                            PlayAlert();
                        }
                    }
                    else
                    {
                        alerted = false;
                        double pct = Math.Round((price - alertPrice) / (double)price * 100, 1);
                        subLabel.Text = "bitFlyer spot - alert \u00A5" + alertPrice.ToString("N0") + " is " + pct + "% below";
                    }
                }
            }
            catch
            {
                subLabel.Text = "bitFlyer - connection retrying...";
            }
        }

        void ShowAlertPriceDialog()
        {
            using (var dlg = new Form())
            {
                dlg.Text = "Set alert price";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.Size = new Size(300, 150);
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.TopMost = true;

                var label = new Label();
                label.Text = "Alert me when BTC/JPY falls to:";
                label.Location = new Point(16, 14);
                label.Size = new Size(260, 20);
                dlg.Controls.Add(label);

                var num = new NumericUpDown();
                num.Location = new Point(16, 40);
                num.Size = new Size(180, 26);
                num.Minimum = 1;
                num.Maximum = 1000000000;
                num.Increment = 10000;
                num.ThousandsSeparator = true;
                num.Value = alertPrice;
                dlg.Controls.Add(num);

                var yen = new Label();
                yen.Text = "\u00A5";
                yen.Location = new Point(202, 43);
                yen.Size = new Size(30, 20);
                dlg.Controls.Add(yen);

                var ok = new Button();
                ok.Text = "OK";
                ok.DialogResult = DialogResult.OK;
                ok.Location = new Point(104, 78);
                ok.Size = new Size(80, 28);
                dlg.Controls.Add(ok);

                var cancel = new Button();
                cancel.Text = "Cancel";
                cancel.DialogResult = DialogResult.Cancel;
                cancel.Location = new Point(192, 78);
                cancel.Size = new Size(80, 28);
                dlg.Controls.Add(cancel);

                dlg.AcceptButton = ok;
                dlg.CancelButton = cancel;

                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    alertPrice = (long)num.Value;
                    alerted = false;
                    SaveAlertPrice();
                    var t = UpdatePrice();
                }
            }
        }

        void PlayAlert()
        {
            Task.Run(() =>
            {
                for (int i = 0; i < 3; i++)
                {
                    SystemSounds.Exclamation.Play();
                    System.Threading.Thread.Sleep(700);
                }
            });
        }
    }
}
