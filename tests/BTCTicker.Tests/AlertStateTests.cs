using System;
using BTCTicker;
using Xunit;

namespace BTCTicker.Tests
{
    public class AlertStateTests
    {
        const long Alert = 9200000;

        [Fact]
        public void AbovePrice_DoesNotAlert_AndReportsPercent()
        {
            var a = new AlertState(Alert);
            var r = a.Evaluate(10000000);
            Assert.False(r.AtAlert);
            Assert.False(r.ShouldBeep);
            Assert.Equal(8.0, r.PercentAbove); // (10,000,000 - 9,200,000) / 10,000,000 = 8%
        }

        [Fact]
        public void ReachingAlert_BeepsOnce()
        {
            var a = new AlertState(Alert);
            Assert.True(a.Evaluate(Alert).ShouldBeep);       // exactly at the level counts
            Assert.False(a.Evaluate(Alert - 1000).ShouldBeep); // still below: no second beep
            Assert.True(a.Evaluate(Alert - 1000).AtAlert);
        }

        [Fact]
        public void PriceBouncingAroundAlert_DoesNotBeepAgain()
        {
            var a = new AlertState(Alert);
            Assert.True(a.Evaluate(Alert - 1).ShouldBeep);
            Assert.False(a.Evaluate(Alert + 1).ShouldBeep);     // just above: not re-armed
            Assert.False(a.Evaluate(Alert - 1).ShouldBeep);     // back below: still silent
            Assert.False(a.Evaluate(Alert + 40000).ShouldBeep); // +0.43%: still under the 0.5% margin
            Assert.False(a.Evaluate(Alert).ShouldBeep);
        }

        [Fact]
        public void RisingPastMargin_RearmsAlert()
        {
            var a = new AlertState(Alert);
            Assert.True(a.Evaluate(Alert).ShouldBeep);
            a.Evaluate(Alert + 50000);                    // +0.54%: past the 0.5% margin
            Assert.False(a.Alerted);
            Assert.True(a.Evaluate(Alert).ShouldBeep);    // fires again on the next drop
        }

        [Fact]
        public void ChangingAlertPrice_Rearms()
        {
            var a = new AlertState(Alert);
            a.Evaluate(Alert - 1);
            a.SetAlertPrice(Alert - 100000);
            Assert.False(a.Alerted);
            Assert.True(a.Evaluate(Alert - 200000).ShouldBeep);
        }

        [Fact]
        public void AlertAbovePrice_ReportsPositiveDistance()
        {
            // Shah's case: alert is a target above the current price.
            var a = new AlertState(9030180);
            var r = a.Evaluate(7386585);
            Assert.Equal(22.3, r.DistancePercent); // (9,030,180-7,386,585)/7,386,585 = 22.348...%
        }

        [Fact]
        public void AlertBelowPrice_ReportsNegativeDistance()
        {
            var a = new AlertState(Alert);
            var r = a.Evaluate(10000000);
            Assert.Equal(-8.0, r.DistancePercent); // same base (current price) as PercentAbove
            Assert.Equal(r.PercentAbove, -r.DistancePercent);
        }

        [Fact]
        public void AlertAtPrice_ReportsZeroDistance()
        {
            var a = new AlertState(Alert);
            Assert.Equal(0.0, a.Evaluate(Alert).DistancePercent);
            // Within 0.05% rounds to 0.0 and reads as "at" the alert.
            Assert.Equal(0.0, a.Evaluate(Alert - 1000).DistancePercent);
        }

        [Theory]
        [InlineData(8100800, 8000000, 1.3)]   // 1.26% rounds up
        [InlineData(8099200, 8000000, 1.2)]   // 1.24% rounds down
        [InlineData(7899200, 8000000, -1.3)]  // -1.26% rounds away from zero in magnitude
        public void DistancePercent_RoundsToOneDecimal(long alertPrice, long price, double expected)
        {
            Assert.Equal(expected, new AlertState(alertPrice).Evaluate(price).DistancePercent);
        }

        [Fact]
        public void DialogDistance_AndQuickSet_AndStep()
        {
            // Live distance line in the Set alert price dialog.
            Assert.Equal(-21.2, AlertDistance.Percent(5820000, 7386585)); // 21.2% below
            Assert.Equal(22.3, AlertDistance.Percent(9030180, 7386585));
            Assert.Equal(0.0, AlertDistance.Percent(7386585, 7386585));
            var en = UiStrings.Get("en");
            Assert.Equal("21.2% below the current price.",
                AlertSubtext.FormatDistance(en, 5820000, 7386585));
            Assert.Equal("22.3% above the current price.",
                AlertSubtext.FormatDistance(en, 9030180, 7386585));
            Assert.Equal("At the current price (0.0%).",
                AlertSubtext.FormatDistance(en, 7386585, 7386585));
            var ja = UiStrings.Get("ja");
            Assert.Equal("現在価格より 21.2% 下です。",
                AlertSubtext.FormatDistance(ja, 5820000, 7386585));
            // Quick set: -5% / -10% / -20% / Current.
            Assert.Equal(7017256, AlertDistance.QuickSetPrice(7386585, 5));
            Assert.Equal(6647926, AlertDistance.QuickSetPrice(7386585, 10)); // .5 rounds to even
            Assert.Equal(5909268, AlertDistance.QuickSetPrice(7386585, 20));
            Assert.Equal(7386585, AlertDistance.QuickSetPrice(7386585, 0));
            // Stepping clamps to the valid range.
            Assert.Equal(9210000, AlertDistance.Adjust(9200000, 10000, 1, 1000000000));
            Assert.Equal(1, AlertDistance.Adjust(500, -1000, 1, 1000000000));
            Assert.Equal(1000000000, AlertDistance.Adjust(999999500, 100000, 1, 1000000000));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void InvalidValues_AreRejected(long bad)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AlertState(bad));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AlertState(Alert).Evaluate(bad));
        }
    }
}
