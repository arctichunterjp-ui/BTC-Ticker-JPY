using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace BTCTicker
{
    /// <summary>
    /// BUY / SELL-HOLD-CASH / HOLD signal from the coin-accumulation rule
    /// (Shah, Dec 15, 2026): if the upper liquidity zone is touched again
    /// and again but no candle ever closes above the shelf above it, the
    /// upper pool is harvested and trapped buyers sit above; the fresh
    /// lower pool becomes the target. When the defense and then the lower
    /// pool break on a candle close, the signal says SELL / HOLD CASH so
    /// the same capital can rebuy more coins lower. A close above the
    /// shelf (acceptance) cancels the downside bias. BUY fires when the
    /// price reaches the user's own rebuy (alert) level, or after a lower
    /// sweep that reclaims the defense on a close.
    ///
    /// Data: bitFlyer's public API has no OHLC/candle endpoint (ticker,
    /// board and execution history only), so the app builds its own 1-hour
    /// candles from its 15-second ticker polls and persists them locally
    /// (see CandleStore). Only CLOSED hourly candles are judged; the
    /// current, still-forming hour never counts. This is a price-only
    /// signal: it cannot see the macro/ETF pattern leg that Rio's chat
    /// watches track. It is a signal, not financial advice; the user
    /// decides and places any order himself.
    ///
    /// Exact thresholds (also unit-tested, incl. the Dec 12-15, 2026
    /// backtest fixture):
    ///  - Attempt: a closed 1h candle whose high reaches within 0.3% of
    ///    the upper zone (high &gt;= upper * 0.997) and whose close is back
    ///    below the upper zone. A new attempt is counted only after price
    ///    has fallen back at least 1% below the upper zone
    ///    (close &lt; upper * 0.99), so one long hug of the zone is one
    ///    attempt, not many.
    ///  - Acceptance: any closed 1h candle closing above the shelf.
    ///    Cancels the exhaustion count/bias.
    ///  - SELL / HOLD CASH: attempts &gt;= 2, no acceptance, and the latest
    ///    closed candle closes below the lower pool (which also means
    ///    the defense above it is lost).
    ///  - BUY (rebuy range): the alert price is a rebuy level (below the
    ///    defense) and the current price is at or below it. An alert set
    ///    above the market as a target never triggers BUY.
    ///  - BUY (reclaim): some closed candle swept below the lower pool
    ///    (low &lt; lower pool) and a later closed candle closed back above
    ///    the defense, with the latest close still above the defense.
    ///  - HOLD otherwise, with a reason: gathering data (&lt; 12 closed
    ///    candles and no manual zones), inside the zone, or exhaustion
    ///    watch (attempts &gt;= 2 but the lower pool has not broken).
    ///
    /// Zones: manual zones named in advance (ui.txt signalupper /
    /// signalshelf / signaldefense / signallower, 0 = unset) always win -
    /// that is how the rule was used on Dec 12-15. Auto zones are derived
    /// from the first two-thirds of the lookback (upper = highest high,
    /// shelf = upper + 2%, defense = lowest low, lower pool = defense
    /// - 1%) and judged on the remaining third, mirroring
    /// named-in-advance. Auto zones are an approximation; manual zones
    /// are the precise form of the rule.
    /// </summary>
    public enum SignalKind { Hold, SellHoldCash, Buy }

    public enum SignalReason
    {
        GatheringData,        // not enough closed candles yet
        InsideZone,           // attempts < 2, no break
        ExhaustionWatch,      // attempts >= 2, lower pool not broken yet
        AcceptedAboveShelf,   // a close above the shelf cancelled the bias
        BottomBreakout,       // attempts >= 2 + close below the lower pool
        BuyRebuyRange,        // price at/below the user's rebuy level
        BuyReclaim,           // lower sweep, then close back above defense
    }

    /// <summary>One 1-hour candle built from ticker polls (UTC hour bucket).</summary>
    public struct Candle
    {
        public DateTime HourUtc;
        public long Open, High, Low, Close;
    }

    public struct SignalZones
    {
        public long Upper;     // upper liquidity zone
        public long Shelf;     // acceptance shelf above the upper zone
        public long Defense;   // defense level below
        public long LowerPool; // lower liquidity pool below the defense
        public bool Manual;    // true when named by the user in ui.txt

        public bool IsValid
        {
            get
            {
                return Upper > 0 && Shelf > Upper && Defense > 0 &&
                       Defense < Upper && LowerPool > 0 && LowerPool < Defense;
            }
        }
    }

    public struct SignalResult
    {
        public SignalKind Kind;
        public SignalReason Reason;
        public int Attempts;
        public SignalZones Zones;
        public bool HasZones;
        public int CandlesUsed;
    }

    public static class SignalEngine
    {
        public const double TouchTolerance = 0.003;  // high within 0.3% of upper = a touch
        public const double FallbackMargin = 0.01;   // 1% below upper ends an attempt episode
        public const int AttemptsThreshold = 2;
        public const int MinCandlesAuto = 12;

        /// <param name="closed">Closed 1h candles, oldest first.</param>
        /// <param name="currentPrice">Latest ticker price (for the rebuy-range BUY).</param>
        /// <param name="alertPrice">The user's alert price; only treated as a
        /// rebuy level when it sits below the defense.</param>
        /// <param name="manual">Manual zones, or null/invalid for auto zones.</param>
        public static SignalResult Evaluate(IList<Candle> closed, long currentPrice,
            long alertPrice, SignalZones? manual)
        {
            var r = new SignalResult
            {
                Kind = SignalKind.Hold,
                Reason = SignalReason.GatheringData,
                CandlesUsed = closed == null ? 0 : closed.Count,
            };
            if (closed == null) closed = new List<Candle>();

            SignalZones zones;
            int judgeFrom; // first candle index judged for attempts/breaks
            if (manual.HasValue && manual.Value.IsValid)
            {
                zones = manual.Value;
                zones.Manual = true;
                judgeFrom = 0;
            }
            else
            {
                if (closed.Count < MinCandlesAuto) return r;
                if (!TryAutoZones(closed, out zones, out judgeFrom)) return r;
            }
            r.Zones = zones;
            r.HasZones = true;

            // BUY: the user's own rebuy level reached. An alert above the
            // defense is a target, not a rebuy level, and never buys.
            if (alertPrice > 0 && alertPrice < zones.Defense &&
                currentPrice > 0 && currentPrice <= alertPrice)
            {
                r.Kind = SignalKind.Buy;
                r.Reason = SignalReason.BuyRebuyRange;
                r.Attempts = CountAttempts(closed, judgeFrom, zones);
                return r;
            }

            if (closed.Count == 0) return r; // manual zones, no candles yet

            // Acceptance: a close above the shelf cancels the bias. Only
            // acceptance AFTER the last attempt matters, so scan in order
            // and reset the count whenever it happens.
            int attempts = 0;
            bool inEpisode = false;
            bool accepted = false;
            bool swept = false;
            bool reclaimed = false;
            for (int i = judgeFrom; i < closed.Count; i++)
            {
                Candle c = closed[i];
                if (c.Close > zones.Shelf)
                {
                    attempts = 0;
                    inEpisode = false;
                    accepted = true;
                    swept = false;
                    reclaimed = false;
                    continue;
                }
                if (c.High >= zones.Upper * (1 - TouchTolerance) && c.Close < zones.Upper)
                {
                    if (!inEpisode) { attempts++; inEpisode = true; }
                }
                if (c.Close < zones.Upper * (1 - FallbackMargin))
                    inEpisode = false;
                if (c.Low < zones.LowerPool) swept = true;
                // A candle can sweep the lower pool and still close back
                // above the defense - that close is the reclaim.
                if (swept && c.Close > zones.Defense) reclaimed = true;
            }
            r.Attempts = attempts;
            long lastClose = closed[closed.Count - 1].Close;

            // BUY: lower sweep reclaimed the defense on a close.
            if (swept && reclaimed && lastClose > zones.Defense)
            {
                r.Kind = SignalKind.Buy;
                r.Reason = SignalReason.BuyReclaim;
                return r;
            }

            // SELL / HOLD CASH: exhaustion + lower-pool break on a close.
            if (attempts >= AttemptsThreshold && lastClose < zones.LowerPool)
            {
                r.Kind = SignalKind.SellHoldCash;
                r.Reason = SignalReason.BottomBreakout;
                return r;
            }

            r.Kind = SignalKind.Hold;
            if (accepted && attempts == 0)
                r.Reason = SignalReason.AcceptedAboveShelf;
            else if (attempts >= AttemptsThreshold)
                r.Reason = SignalReason.ExhaustionWatch;
            else
                r.Reason = SignalReason.InsideZone;
            return r;
        }

        static int CountAttempts(IList<Candle> closed, int from, SignalZones zones)
        {
            int attempts = 0;
            bool inEpisode = false;
            for (int i = from; i < closed.Count; i++)
            {
                Candle c = closed[i];
                if (c.Close > zones.Shelf) { attempts = 0; inEpisode = false; continue; }
                if (c.High >= zones.Upper * (1 - TouchTolerance) && c.Close < zones.Upper)
                {
                    if (!inEpisode) { attempts++; inEpisode = true; }
                }
                if (c.Close < zones.Upper * (1 - FallbackMargin))
                    inEpisode = false;
            }
            return attempts;
        }

        // Auto zones from the first two-thirds of the lookback, judged on
        // the rest - the closest automatic mirror of naming zones in
        // advance. Upper = highest high, shelf = upper + 2% (rounded to
        // the nearest ¥5,000), defense = lowest low, lower = defense - 1%.
        static bool TryAutoZones(IList<Candle> closed, out SignalZones zones, out int judgeFrom)
        {
            zones = new SignalZones();
            judgeFrom = closed.Count * 2 / 3;
            if (judgeFrom < 4) judgeFrom = 4;
            long upper = 0, defense = long.MaxValue;
            for (int i = 0; i < judgeFrom && i < closed.Count; i++)
            {
                if (closed[i].High > upper) upper = closed[i].High;
                if (closed[i].Low < defense) defense = closed[i].Low;
            }
            if (upper <= 0 || defense == long.MaxValue || defense >= upper) return false;
            long shelf = (long)Math.Round(upper * 1.02 / 5000.0) * 5000;
            if (shelf <= upper) shelf = upper + 5000;
            zones = new SignalZones
            {
                Upper = upper,
                Shelf = shelf,
                Defense = defense,
                LowerPool = (long)Math.Round(defense * 0.99),
                Manual = false,
            };
            return zones.IsValid;
        }
    }

    /// <summary>
    /// Builds and persists 1-hour candles from ticker polls. bitFlyer has
    /// no candle endpoint, so the app records its own: each poll updates
    /// the current UTC hour bucket's OHLC. Stored in signal-candles.txt
    /// (one "unixHour,open,high,low,close" line per hour, last 168 hours
    /// kept). All parsing is defensive; a corrupt file just restarts the
    /// history. No UI dependencies, so it can be unit-tested.
    /// </summary>
    public class CandleStore
    {
        public const string FileName = "signal-candles.txt";
        public const int KeepHours = 168; // one week of hourly candles

        readonly List<Candle> candles = new List<Candle>();
        DateTime lastSavedHour = DateTime.MinValue;

        public IList<Candle> All { get { return candles; } }

        public static DateTime HourBucket(DateTime utc)
        {
            return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, DateTimeKind.Utc);
        }

        /// <summary>Record one ticker poll. Returns true when a new hour started.</summary>
        public bool AddPrice(DateTime utcNow, long price)
        {
            if (price <= 0) return false;
            DateTime hour = HourBucket(utcNow);
            bool newHour = false;
            if (candles.Count == 0 || candles[candles.Count - 1].HourUtc < hour)
            {
                candles.Add(new Candle
                {
                    HourUtc = hour, Open = price, High = price, Low = price, Close = price,
                });
                newHour = true;
            }
            else
            {
                Candle c = candles[candles.Count - 1];
                if (c.HourUtc != hour) return false; // clock went backwards; ignore
                if (price > c.High) c.High = price;
                if (price < c.Low) c.Low = price;
                c.Close = price;
                candles[candles.Count - 1] = c;
            }
            while (candles.Count > KeepHours) candles.RemoveAt(0);
            return newHour;
        }

        /// <summary>Candles whose hour has finished (the forming hour excluded).</summary>
        public List<Candle> ClosedCandles(DateTime utcNow)
        {
            DateTime current = HourBucket(utcNow);
            var list = new List<Candle>();
            foreach (Candle c in candles)
                if (c.HourUtc < current) list.Add(c);
            return list;
        }

        public static CandleStore Load(string folder)
        {
            var store = new CandleStore();
            try
            {
                string path = Path.Combine(folder, FileName);
                if (!File.Exists(path)) return store;
                foreach (string line in File.ReadAllLines(path))
                {
                    string[] p = line.Split(',');
                    long unix, o, h, l, c;
                    if (p.Length != 5) continue;
                    if (!long.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out unix)) continue;
                    if (!long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out o)) continue;
                    if (!long.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out h)) continue;
                    if (!long.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out l)) continue;
                    if (!long.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out c)) continue;
                    if (o <= 0 || h < l || h <= 0 || l <= 0 || c <= 0) continue;
                    store.candles.Add(new Candle
                    {
                        HourUtc = DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime,
                        Open = o, High = h, Low = l, Close = c,
                    });
                }
                store.candles.Sort((a, b) => a.HourUtc.CompareTo(b.HourUtc));
                while (store.candles.Count > KeepHours) store.candles.RemoveAt(0);
            }
            catch { }
            return store;
        }

        /// <summary>Save at most once per hour rollover plus a final flush;
        /// pass force=true on exit. Polling every 15 s must not write the
        /// file every 15 s.</summary>
        public void Save(string folder, bool force)
        {
            try
            {
                DateTime newest = candles.Count > 0
                    ? candles[candles.Count - 1].HourUtc : DateTime.MinValue;
                if (!force && newest == lastSavedHour) return;
                Directory.CreateDirectory(folder);
                var lines = new List<string>();
                foreach (Candle c in candles)
                {
                    long unix = new DateTimeOffset(c.HourUtc).ToUnixTimeSeconds();
                    lines.Add(string.Format(CultureInfo.InvariantCulture,
                        "{0},{1},{2},{3},{4}", unix, c.Open, c.High, c.Low, c.Close));
                }
                File.WriteAllLines(Path.Combine(folder, FileName), lines.ToArray());
                lastSavedHour = newest;
            }
            catch { }
        }
    }

    /// <summary>Badge + reason text for a signal, shared by both UIs.</summary>
    public static class SignalText
    {
        public static string Badge(UiStrings s, SignalResult r)
        {
            switch (r.Kind)
            {
                case SignalKind.Buy: return s.SignalBuy;
                case SignalKind.SellHoldCash: return s.SignalSellHoldCash;
                default: return s.SignalHold;
            }
        }

        public static string Reason(UiStrings s, SignalResult r)
        {
            switch (r.Reason)
            {
                case SignalReason.BottomBreakout:
                    return string.Format(s.SignalReasonBreakoutFormat, r.Attempts);
                case SignalReason.ExhaustionWatch:
                    return string.Format(s.SignalReasonExhaustionFormat, r.Attempts);
                case SignalReason.AcceptedAboveShelf:
                    return s.SignalReasonAccepted;
                case SignalReason.BuyRebuyRange:
                    return s.SignalReasonBuyRange;
                case SignalReason.BuyReclaim:
                    return s.SignalReasonBuyReclaim;
                case SignalReason.InsideZone:
                    return string.Format(s.SignalReasonInsideFormat, r.Attempts);
                default:
                    return string.Format(s.SignalReasonGatheringFormat, r.CandlesUsed);
            }
        }

        /// <summary>One line naming the zones, for the menu.</summary>
        public static string ZonesLine(UiStrings s, SignalResult r)
        {
            if (!r.HasZones) return s.SignalZonesAutoPending;
            return string.Format(s.SignalZonesFormat,
                r.Zones.Upper.ToString("N0"), r.Zones.Shelf.ToString("N0"),
                r.Zones.Defense.ToString("N0"), r.Zones.LowerPool.ToString("N0"),
                r.Attempts);
        }
    }
}
