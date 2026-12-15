using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace BTCTicker
{
    /// <summary>
    /// Display preferences, stored in ui.txt (key=value) in the settings folder.
    /// Kept separate from settings.txt so the PowerShell script's one-number
    /// settings file is untouched. All parsing is defensive: unknown or invalid
    /// values fall back to defaults. No UI dependencies, so it can be unit-tested.
    /// </summary>
    public class UiSettings
    {
        public const string FileName = "ui.txt";

        /// <summary>"auto", "en" or "ja".</summary>
        public string Language = "auto";
        /// <summary>"dark" or "light".</summary>
        public string Theme = "dark";
        /// <summary>"compact" or "large".</summary>
        public string Size = "compact";
        /// <summary>Window opacity, 50-100 (percent).</summary>
        public int Opacity = 100;
        /// <summary>Keep the ticker above other windows.</summary>
        public bool TopMost = true;
        /// <summary>Show the Bit mascot in the ticker window and as the tray icon.</summary>
        public bool Mascot = true;
        /// <summary>Soft chime when the price moves up/down by 0.10% or more. Off by default.</summary>
        public bool SoundMove = false;
        /// <summary>Chime when the price reaches the alert (target) price. On by default.</summary>
        public bool SoundTarget = true;
        /// <summary>Show the BUY / SELL-HOLD-CASH / HOLD signal badge. On by default.</summary>
        public bool Signal = true;
        /// <summary>Manual signal zones named in advance (yen, 0 = auto).
        /// All four must be set and ordered lower &lt; defense &lt; upper &lt; shelf
        /// for manual zones to apply; otherwise zones are derived automatically.</summary>
        public long SignalUpper = 0;
        public long SignalShelf = 0;
        public long SignalDefense = 0;
        public long SignalLower = 0;

        /// <summary>Manual zones if all four are set and valid, else null (auto).</summary>
        public SignalZones? ManualSignalZones
        {
            get
            {
                var z = new SignalZones
                {
                    Upper = SignalUpper, Shelf = SignalShelf,
                    Defense = SignalDefense, LowerPool = SignalLower, Manual = true,
                };
                return z.IsValid ? (SignalZones?)z : null;
            }
        }

        /// <summary>Resolve a language setting to "en" or "ja" ("auto" follows Windows).</summary>
        public static string ResolveLanguage(string language)
        {
            if (language == "en" || language == "ja") return language;
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? "ja" : "en";
        }

        public string ResolvedLanguage { get { return ResolveLanguage(Language); } }

        public static UiSettings Load(string folder)
        {
            var s = new UiSettings();
            try
            {
                string path = Path.Combine(folder, FileName);
                if (!File.Exists(path)) return s;
                var map = new Dictionary<string, string>();
                foreach (string line in File.ReadAllLines(path))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0)
                        map[line.Substring(0, eq).Trim().ToLowerInvariant()] =
                            line.Substring(eq + 1).Trim().ToLowerInvariant();
                }
                string v;
                if (map.TryGetValue("lang", out v) && (v == "auto" || v == "en" || v == "ja")) s.Language = v;
                if (map.TryGetValue("theme", out v) && (v == "dark" || v == "light")) s.Theme = v;
                if (map.TryGetValue("size", out v) && (v == "compact" || v == "large")) s.Size = v;
                int op;
                if (map.TryGetValue("opacity", out v) && int.TryParse(v, NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out op))
                    s.Opacity = Math.Min(100, Math.Max(50, op));
                bool tm;
                if (map.TryGetValue("topmost", out v) && bool.TryParse(v, out tm)) s.TopMost = tm;
                if (map.TryGetValue("mascot", out v) && bool.TryParse(v, out tm)) s.Mascot = tm;
                if (map.TryGetValue("soundmove", out v) && bool.TryParse(v, out tm)) s.SoundMove = tm;
                if (map.TryGetValue("soundtarget", out v) && bool.TryParse(v, out tm)) s.SoundTarget = tm;
                if (map.TryGetValue("signal", out v) && bool.TryParse(v, out tm)) s.Signal = tm;
                long zv;
                if (map.TryGetValue("signalupper", out v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out zv) && zv >= 0) s.SignalUpper = zv;
                if (map.TryGetValue("signalshelf", out v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out zv) && zv >= 0) s.SignalShelf = zv;
                if (map.TryGetValue("signaldefense", out v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out zv) && zv >= 0) s.SignalDefense = zv;
                if (map.TryGetValue("signallower", out v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out zv) && zv >= 0) s.SignalLower = zv;
            }
            catch { }
            return s;
        }

        public void Save(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllLines(Path.Combine(folder, FileName), new[]
                {
                    "lang=" + Language,
                    "theme=" + Theme,
                    "size=" + Size,
                    "opacity=" + Opacity.ToString(CultureInfo.InvariantCulture),
                    "topmost=" + (TopMost ? "true" : "false"),
                    "mascot=" + (Mascot ? "true" : "false"),
                    "soundmove=" + (SoundMove ? "true" : "false"),
                    "soundtarget=" + (SoundTarget ? "true" : "false"),
                    "signal=" + (Signal ? "true" : "false"),
                    "signalupper=" + SignalUpper.ToString(CultureInfo.InvariantCulture),
                    "signalshelf=" + SignalShelf.ToString(CultureInfo.InvariantCulture),
                    "signaldefense=" + SignalDefense.ToString(CultureInfo.InvariantCulture),
                    "signallower=" + SignalLower.ToString(CultureInfo.InvariantCulture),
                });
            }
            catch { }
        }
    }
}
