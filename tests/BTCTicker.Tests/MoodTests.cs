using System;
using BTCTicker;
using Xunit;

namespace BTCTicker.Tests
{
    public class MoodTests
    {
        const long Alert = 9200000;

        static Mood Step(MoodTracker t, AlertState a, long price)
        {
            return t.Update(price, a.Evaluate(price));
        }

        [Fact]
        public void FirstPoll_FarAboveAlert_IsFlat()
        {
            Assert.Equal(Mood.Flat, Step(new MoodTracker(), new AlertState(Alert), 9812345));
        }

        [Fact]
        public void RisingPrice_IsUp()
        {
            var t = new MoodTracker(); var a = new AlertState(Alert);
            Step(t, a, 9800000);
            Assert.Equal(Mood.Up, Step(t, a, 9812345));
        }

        [Fact]
        public void FallingPrice_IsDown()
        {
            var t = new MoodTracker(); var a = new AlertState(Alert);
            Step(t, a, 9812345);
            Assert.Equal(Mood.Down, Step(t, a, 9800000));
        }

        [Fact]
        public void UnchangedPrice_KeepsDirection_ThenBecomesFlatOnFourthRepeat()
        {
            var t = new MoodTracker(); var a = new AlertState(Alert);
            Step(t, a, 9800000);
            Assert.Equal(Mood.Up, Step(t, a, 9810000));
            Assert.Equal(Mood.Up, Step(t, a, 9810000));
            Assert.Equal(Mood.Up, Step(t, a, 9810000));
            Assert.Equal(Mood.Up, Step(t, a, 9810000));
            Assert.Equal(Mood.Flat, Step(t, a, 9810000));
        }

        [Fact]
        public void MoveAfterFlat_LeavesFlat()
        {
            var t = new MoodTracker(); var a = new AlertState(Alert);
            Step(t, a, 9800000);
            for (int i = 0; i < MoodTracker.FlatAfterUnchangedPolls; i++) Step(t, a, 9800000);
            Assert.Equal(Mood.Down, Step(t, a, 9799000));
        }

        [Fact]
        public void WithinThreePercentOfAlert_IsNear()
        {
            Assert.Equal(Mood.Near, Step(new MoodTracker(), new AlertState(Alert), 9400000)); // 2.1% above
        }

        [Fact]
        public void BeyondThreePercentOfAlert_IsNotNear()
        {
            Assert.Equal(Mood.Flat, Step(new MoodTracker(), new AlertState(Alert), 9600000)); // 4.2% above
        }

        [Fact]
        public void NearUsesThePercentageShownOnTheSecondLine()
        {
            var a = new AlertState(Alert);
            var r = a.Evaluate(9484536);                       // shows 3.0% above
            Assert.True(r.PercentAbove <= MoodTracker.NearPercent);
            Assert.Equal(Mood.Near, new MoodTracker().Update(9484536, r));
        }

        [Fact]
        public void AtAlertPrice_IsAlert()
        {
            Assert.Equal(Mood.Alert, Step(new MoodTracker(), new AlertState(Alert), Alert));
        }

        [Fact]
        public void BelowAlertPrice_StaysAlert()
        {
            var t = new MoodTracker(); var a = new AlertState(Alert);
            Assert.Equal(Mood.Alert, Step(t, a, 9199000));
            Assert.Equal(Mood.Alert, Step(t, a, 9190000));
        }

        [Fact]
        public void AlertBeatsNearAndDirection()
        {
            var t = new MoodTracker(); var a = new AlertState(Alert);
            Assert.Equal(Mood.Near, Step(t, a, 9300000));
            Assert.Equal(Mood.Alert, Step(t, a, 9199000));
        }

        [Fact]
        public void BounceJustAboveAlert_IsNearNotAlert()
        {
            var t = new MoodTracker(); var a = new AlertState(Alert);
            Assert.Equal(Mood.Alert, Step(t, a, Alert));
            Assert.Equal(Mood.Near, Step(t, a, Alert + 1));
        }

        [Fact]
        public void Reset_ForgetsHistory()
        {
            var t = new MoodTracker(); var a = new AlertState(Alert);
            Step(t, a, 9800000);
            Step(t, a, 9900000);
            t.Reset();
            Assert.Equal(Mood.Flat, Step(t, a, 9900000));
        }
    }
}
