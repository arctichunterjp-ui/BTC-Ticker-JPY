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
