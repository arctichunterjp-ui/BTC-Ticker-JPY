using System;
using System.IO;
using BTCTicker;
using Xunit;

namespace BTCTicker.Tests
{
    public class SoundTests
    {
        // ---- MoveSoundTracker: 0.10% since the reference price ----

        [Fact]
        public void Move_FirstPrice_NeverSounds()
        {
            var t = new MoveSoundTracker();
            Assert.Equal(MoveSound.None, t.Update(10000000));
        }

        [Fact]
        public void Move_SmallWiggles_StaySilent()
        {
            var t = new MoveSoundTracker();
            t.Update(10000000);
            Assert.Equal(MoveSound.None, t.Update(10005000)); // +0.05%
            Assert.Equal(MoveSound.None, t.Update(9995000));  // -0.05% from reference
            Assert.Equal(MoveSound.None, t.Update(10000000));
        }

        [Fact]
        public void Move_UpAtThreshold_SoundsAndMovesReference()
        {
            var t = new MoveSoundTracker();
            t.Update(10000000);
            Assert.Equal(MoveSound.Up, t.Update(10010000));   // exactly +0.10%
            // Reference moved: the same price again is silent, and a
            // further +0.10% from the new reference sounds again.
            Assert.Equal(MoveSound.None, t.Update(10010000));
            Assert.Equal(MoveSound.None, t.Update(10015000)); // +0.05% from new ref
            Assert.Equal(MoveSound.Up, t.Update(10021000));   // > +0.10% from new ref
        }

        [Fact]
        public void Move_DownAtThreshold_Sounds()
        {
            var t = new MoveSoundTracker();
            t.Update(10000000);
            Assert.Equal(MoveSound.Down, t.Update(9990000));  // exactly -0.10%
            Assert.Equal(MoveSound.None, t.Update(9990000));
        }

        [Fact]
        public void Move_SlowDrift_AccumulatesAgainstReference()
        {
            var t = new MoveSoundTracker();
            t.Update(10000000);
            // Three +0.04% polls: silent, silent, then past 0.10% in total.
            Assert.Equal(MoveSound.None, t.Update(10004000));
            Assert.Equal(MoveSound.None, t.Update(10008000));
            Assert.Equal(MoveSound.Up, t.Update(10012000));
        }

        [Fact]
        public void Move_Reset_ForgetsReference()
        {
            var t = new MoveSoundTracker();
            t.Update(10000000);
            t.Reset();
            Assert.Equal(MoveSound.None, t.Update(11000000)); // first price again
        }

        // ---- TargetCrossingTracker: cross either way, re-arm 0.5% away ----

        [Fact]
        public void Target_FirstPrice_NeverSounds()
        {
            var t = new TargetCrossingTracker();
            Assert.False(t.Update(9000000, 9200000));  // already below target
            var t2 = new TargetCrossingTracker();
            Assert.False(t2.Update(9500000, 9200000)); // above target
        }

        [Fact]
        public void Target_CrossDown_FiresOnce()
        {
            var t = new TargetCrossingTracker();
            Assert.False(t.Update(9500000, 9200000));
            Assert.True(t.Update(9200000, 9200000));  // reaches target
            Assert.False(t.Update(9150000, 9200000)); // stays below: no repeat
            Assert.False(t.Update(9100000, 9200000));
        }

        [Fact]
        public void Target_CrossUp_FiresOnce()
        {
            var t = new TargetCrossingTracker();
            Assert.False(t.Update(8900000, 9200000)); // below, >0.5% away (armed)
            Assert.True(t.Update(9250000, 9200000));  // crosses up through target
            Assert.False(t.Update(9300000, 9200000));
        }

        [Fact]
        public void Target_Hovering_DoesNotRefire_UntilRearmed()
        {
            var t = new TargetCrossingTracker();
            Assert.False(t.Update(9300000, 9200000));
            Assert.True(t.Update(9190000, 9200000));  // cross down: chime
            Assert.False(t.Update(9210000, 9200000)); // cross back up, not re-armed
            Assert.False(t.Update(9190000, 9200000)); // and down again: still silent
            // Move 0.5%+ away (above 9,246,000) to re-arm, then cross again.
            Assert.False(t.Update(9250000, 9200000));
            Assert.True(t.Update(9190000, 9200000));
        }

        [Fact]
        public void Target_RearmBelow_ThenCrossUpFires()
        {
            var t = new TargetCrossingTracker();
            Assert.False(t.Update(9300000, 9200000));
            Assert.True(t.Update(9190000, 9200000));  // cross down: chime
            Assert.False(t.Update(9140000, 9200000)); // 0.65% below: re-arms here
            Assert.True(t.Update(9210000, 9200000));  // cross up: chime again
        }

        [Fact]
        public void Target_Reset_ForgetsSide()
        {
            var t = new TargetCrossingTracker();
            Assert.False(t.Update(9500000, 9200000));
            t.Reset(); // e.g. user changed the alert price
            Assert.False(t.Update(9000000, 9200000)); // first price again: silent
            Assert.True(t.Update(9300000, 9200000));  // a real crossing still fires
        }

        // ---- Settings: defaults and persistence ----

        [Fact]
        public void SoundSettings_Defaults_TargetOn_MoveOff()
        {
            var s = new UiSettings();
            Assert.True(s.SoundTarget);
            Assert.False(s.SoundMove);
        }

        [Fact]
        public void SoundSettings_RoundTrip_AndBadValuesFallBack()
        {
            string dir = Path.Combine(Path.GetTempPath(), "btcticker-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                var s = new UiSettings { SoundMove = true, SoundTarget = false };
                s.Save(dir);
                var loaded = UiSettings.Load(dir);
                Assert.True(loaded.SoundMove);
                Assert.False(loaded.SoundTarget);

                // An old ui.txt without the sound keys keeps the defaults.
                File.WriteAllText(Path.Combine(dir, UiSettings.FileName), "theme=light\n");
                var old = UiSettings.Load(dir);
                Assert.False(old.SoundMove);
                Assert.True(old.SoundTarget);

                // Hand-edited nonsense falls back to defaults too.
                File.WriteAllText(Path.Combine(dir, UiSettings.FileName),
                    "soundmove=maybe\nsoundtarget=maybe\n");
                var bad = UiSettings.Load(dir);
                Assert.False(bad.SoundMove);
                Assert.True(bad.SoundTarget);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }
    }
}
