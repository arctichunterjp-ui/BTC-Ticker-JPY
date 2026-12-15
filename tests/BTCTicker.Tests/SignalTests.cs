using System;
using System.Collections.Generic;
using System.IO;
using BTCTicker;
using Xunit;

namespace BTCTicker.Tests
{
    /// <summary>
    /// Signal engine tests, including the Dec 12-15, 2026 backtest fixture
    /// Shah asked to verify before building: upper zone ¥7.70M touched
    /// repeatedly (peak ¥7,851,796), never a close above the ¥7,875,000
    /// shelf, ¥7.50M defense lost, ¥7.42M lower pool broken Dec 15.
    /// Hourly candles below are a faithful reduction of the watch-check
    /// prices recorded those days (zone touches/closes), not tick data.
    /// </summary>
    public class SignalTests
    {
        static readonly SignalZones DecZones = new SignalZones
        {
            Upper = 7700000, Shelf = 7875000, Defense = 7500000, LowerPool = 7420000,
            Manual = true,
        };

        static Candle C(int hour, long open, long high, long low, long close)
        {
            return new Candle
            {
                HourUtc = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc).AddHours(hour),
                Open = open, High = high, Low = low, Close = close,
            };
        }

        // Dec 12-15 sequence, hour by hour (JST events mapped to sequence):
        //  Dec 12 reclaim touch ¥7,712,717, close back below upper (attempt 1)
        //  fallback inside zone
        //  Dec 13 peak ¥7,851,796 (above upper, below shelf), close below
        //    upper (attempt 2), never a close above ¥7,875,000
        //  Dec 14 morning ¥7,740,737 touch, close below upper (attempt 3
        //    after 1% fallback), grab-reject ¥7,610,699
        //  Dec 14 evening slide through defense approach ¥7,559,000 close
        //    (defense ¥7.50M still held on close)
        //  Dec 15 defense loss + lower test, close ¥7,350,000 (below lower
        //    pool ¥7.42M) -> SELL / HOLD CASH must flip here, not before.
        static List<Candle> Dec12To15()
        {
            return new List<Candle>
            {
                C(0, 7650000, 7712717, 7630000, 7680000), // attempt 1
                C(1, 7680000, 7690000, 7600000, 7620000), // fallback < upper-1%
                C(2, 7620000, 7851796, 7610000, 7670000), // attempt 2, peak
                C(3, 7670000, 7700000, 7580000, 7600000), // fallback
                C(4, 7600000, 7740737, 7590000, 7660000), // attempt 3
                C(5, 7660000, 7670000, 7610699, 7620000), // grab-reject
                C(6, 7620000, 7640000, 7559000, 7580000), // slide, defense held
                C(7, 7580000, 7600000, 7520000, 7540000), // defense held on close
                C(8, 7540000, 7560000, 7330000, 7350000), // defense+lower break
            };
        }

        [Fact]
        public void Backtest_Dec12To15_FlipsSellOnlyAtLowerBreak()
        {
            var candles = Dec12To15();
            // Every prefix before the break must NOT be SELL.
            for (int n = 1; n < candles.Count; n++)
            {
                var r = SignalEngine.Evaluate(candles.GetRange(0, n), 7600000, 9200000, DecZones);
                Assert.NotEqual(SignalKind.SellHoldCash, r.Kind);
            }
            var full = SignalEngine.Evaluate(candles, 7350000, 9200000, DecZones);
            Assert.Equal(SignalKind.SellHoldCash, full.Kind);
            Assert.Equal(SignalReason.BottomBreakout, full.Reason);
            Assert.True(full.Attempts >= 2, "attempts=" + full.Attempts);
        }

        [Fact]
        public void Backtest_ExhaustionWatchBeforeBreak()
        {
            var candles = Dec12To15();
            var r = SignalEngine.Evaluate(candles.GetRange(0, 8), 7540000, 9200000, DecZones);
            Assert.Equal(SignalKind.Hold, r.Kind);
            Assert.Equal(SignalReason.ExhaustionWatch, r.Reason);
            Assert.True(r.Attempts >= 2);
        }

        [Fact]
        public void Acceptance_CloseAboveShelf_CancelsBias()
        {
            var candles = Dec12To15();
            candles.Insert(6, C(60, 7660000, 7950000, 7650000, 7900000)); // close > shelf
            // Even with the later break candle, attempts were reset by
            // acceptance and no new attempts formed, so no SELL.
            var r = SignalEngine.Evaluate(candles, 7350000, 9200000, DecZones);
            Assert.NotEqual(SignalKind.SellHoldCash, r.Kind);
            Assert.Equal(0, r.Attempts);
        }

        [Fact]
        public void OneAttemptOnly_NoSellEvenOnBreak()
        {
            var candles = new List<Candle>
            {
                C(0, 7650000, 7720000, 7630000, 7680000), // attempt 1
                C(1, 7680000, 7690000, 7300000, 7350000), // break, attempts=1
            };
            var r = SignalEngine.Evaluate(candles, 7350000, 9200000, DecZones);
            Assert.Equal(SignalKind.Hold, r.Kind);
            Assert.Equal(1, r.Attempts);
        }

        [Fact]
        public void HugOfZone_CountsAsOneAttempt()
        {
            var candles = new List<Candle>
            {
                C(0, 7680000, 7720000, 7670000, 7690000),
                C(1, 7690000, 7730000, 7680000, 7695000), // no 1% fallback
                C(2, 7695000, 7710000, 7300000, 7350000),
            };
            var r = SignalEngine.Evaluate(candles, 7350000, 9200000, DecZones);
            Assert.Equal(1, r.Attempts);
            Assert.NotEqual(SignalKind.SellHoldCash, r.Kind);
        }

        [Fact]
        public void Buy_WhenPriceReachesRebuyLevel()
        {
            var candles = Dec12To15();
            // Shah's rebuy range top ¥6.6M set as alert (below defense).
            var r = SignalEngine.Evaluate(candles, 6580000, 6600000, DecZones);
            Assert.Equal(SignalKind.Buy, r.Kind);
            Assert.Equal(SignalReason.BuyRebuyRange, r.Reason);
        }

        [Fact]
        public void NoBuy_WhenAlertIsTargetAboveDefense()
        {
            var candles = Dec12To15();
            // Default alert ¥9.2M is a target; price below it is NOT a buy.
            var r = SignalEngine.Evaluate(candles.GetRange(0, 8), 7540000, 9200000, DecZones);
            Assert.NotEqual(SignalKind.Buy, r.Kind);
        }

        [Fact]
        public void Buy_OnSweepAndReclaim()
        {
            var candles = Dec12To15();
            candles.Add(C(9, 7350000, 7380000, 7280000, 7360000));  // sweep low
            candles.Add(C(10, 7360000, 7580000, 7350000, 7560000)); // close > defense
            var r = SignalEngine.Evaluate(candles, 7560000, 6600000, DecZones);
            Assert.Equal(SignalKind.Buy, r.Kind);
            Assert.Equal(SignalReason.BuyReclaim, r.Reason);
        }

        [Fact]
        public void Hold_InsideZoneFewAttempts()
        {
            var candles = new List<Candle>
            {
                C(0, 7600000, 7650000, 7580000, 7620000),
                C(1, 7620000, 7660000, 7600000, 7640000),
            };
            var r = SignalEngine.Evaluate(candles, 7640000, 6600000, DecZones);
            Assert.Equal(SignalKind.Hold, r.Kind);
            Assert.Equal(SignalReason.InsideZone, r.Reason);
            Assert.Equal(0, r.Attempts);
        }

        [Fact]
        public void Gathering_WhenAutoAndTooFewCandles()
        {
            var candles = new List<Candle> { C(0, 7600000, 7650000, 7580000, 7620000) };
            var r = SignalEngine.Evaluate(candles, 7620000, 6600000, null);
            Assert.Equal(SignalKind.Hold, r.Kind);
            Assert.Equal(SignalReason.GatheringData, r.Reason);
            Assert.False(r.HasZones);
        }

        [Fact]
        public void AutoZones_DerivedAndJudged()
        {
            var candles = new List<Candle>();
            // First 12: range 7.50M-7.70M (zones from these).
            for (int i = 0; i < 12; i++)
                candles.Add(C(i, 7600000, 7700000, 7500000, 7600000));
            // Judged third: two attempts then break below lower (7.425M).
            candles.Add(C(12, 7650000, 7710000, 7630000, 7670000));
            candles.Add(C(13, 7670000, 7680000, 7580000, 7600000));
            candles.Add(C(14, 7600000, 7720000, 7590000, 7660000));
            candles.Add(C(15, 7660000, 7670000, 7380000, 7400000));
            candles.Add(C(16, 7400000, 7420000, 7350000, 7380000));
            candles.Add(C(17, 7380000, 7400000, 7330000, 7350000));
            var r = SignalEngine.Evaluate(candles, 7350000, 6600000, null);
            Assert.True(r.HasZones);
            Assert.False(r.Zones.Manual);
            Assert.Equal(7700000, r.Zones.Upper);
            Assert.Equal(SignalKind.SellHoldCash, r.Kind);
        }

        [Fact]
        public void CandleStore_BuildsHourlyOhlcAndPersists()
        {
            string dir = Path.Combine(Path.GetTempPath(), "btcticker-signal-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new CandleStore();
                var t0 = new DateTime(2026, 12, 15, 10, 5, 0, DateTimeKind.Utc);
                store.AddPrice(t0, 7100000);
                store.AddPrice(t0.AddMinutes(20), 7150000);
                store.AddPrice(t0.AddMinutes(40), 7080000);
                store.AddPrice(t0.AddHours(1), 7120000); // next hour
                var closed = store.ClosedCandles(t0.AddHours(1).AddMinutes(1));
                Assert.Single(closed);
                Assert.Equal(7100000, closed[0].Open);
                Assert.Equal(7150000, closed[0].High);
                Assert.Equal(7080000, closed[0].Low);
                Assert.Equal(7080000, closed[0].Close);

                store.Save(dir, true);
                var loaded = CandleStore.Load(dir);
                Assert.Equal(2, loaded.All.Count);
                Assert.Equal(7120000, loaded.All[1].Close);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void SignalText_BothLanguages()
        {
            var candles = Dec12To15();
            var r = SignalEngine.Evaluate(candles, 7350000, 9200000, DecZones);
            foreach (string lang in new[] { "en", "ja" })
            {
                var s = UiStrings.Get(lang);
                Assert.False(string.IsNullOrWhiteSpace(SignalText.Badge(s, r)));
                Assert.Contains(r.Attempts.ToString(), SignalText.Reason(s, r));
                Assert.Contains("7,700,000", SignalText.ZonesLine(s, r));
                Assert.False(string.IsNullOrWhiteSpace(s.SignalDisclaimer));
            }
        }

        [Fact]
        public void UiSettings_SignalRoundTrip()
        {
            string dir = Path.Combine(Path.GetTempPath(), "btcticker-signal-ui-" + Guid.NewGuid().ToString("N"));
            try
            {
                var s = new UiSettings
                {
                    Signal = true, SignalUpper = 7700000, SignalShelf = 7875000,
                    SignalDefense = 7500000, SignalLower = 7420000,
                };
                s.Save(dir);
                var loaded = UiSettings.Load(dir);
                Assert.True(loaded.Signal);
                Assert.True(loaded.ManualSignalZones.HasValue);
                Assert.Equal(7700000, loaded.ManualSignalZones.Value.Upper);

                // Invalid ordering falls back to auto (null).
                loaded.SignalLower = 7600000;
                Assert.False(loaded.ManualSignalZones.HasValue);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }
    }
}
