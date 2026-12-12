using System;

namespace BTCTicker
{
    /// <summary>Which move sound (if any) a new price should trigger.</summary>
    public enum MoveSound
    {
        None,
        Up,
        Down,
    }

    /// <summary>
    /// Price up/down sound rules, kept free of any UI code so they can be
    /// unit-tested. A sound fires only on a meaningful move: the price must
    /// change by at least Threshold (0.10%) since the reference price, and
    /// the reference then moves to the new price - so the ticker does not
    /// chirp on every 15-second poll, only when the market actually moves.
    /// The first price after launch only sets the reference, never sounds.
    /// </summary>
    public class MoveSoundTracker
    {
        public const double Threshold = 0.001; // 0.10%

        long reference; // 0 = no price seen yet

        public MoveSound Update(long price)
        {
            if (price <= 0) throw new ArgumentOutOfRangeException(nameof(price));
            if (reference <= 0)
            {
                reference = price;
                return MoveSound.None;
            }
            double change = (price - reference) / (double)reference;
            if (change >= Threshold)
            {
                reference = price;
                return MoveSound.Up;
            }
            if (change <= -Threshold)
            {
                reference = price;
                return MoveSound.Down;
            }
            return MoveSound.None;
        }

        public void Reset()
        {
            reference = 0;
        }
    }

    /// <summary>
    /// Target-reached sound rules. The chime fires once when the price
    /// crosses the alert (target) price in either direction, and re-arms
    /// only after the price moves at least RearmMargin (0.5%) away from the
    /// target - so hovering around the target does not chime repeatedly.
    /// The first price after launch only records which side of the target
    /// the price is on; it never sounds by itself.
    /// </summary>
    public class TargetCrossingTracker
    {
        public const double RearmMargin = 0.005; // 0.5%

        bool armed = true;
        int side; // +1 above target, -1 at or below target, 0 = unknown yet

        /// <summary>True exactly once per crossing (while armed).</summary>
        public bool Update(long price, long targetPrice)
        {
            if (price <= 0) throw new ArgumentOutOfRangeException(nameof(price));
            if (targetPrice <= 0) throw new ArgumentOutOfRangeException(nameof(targetPrice));

            int newSide = price > targetPrice ? 1 : -1;
            bool crossed = side != 0 && newSide != side;
            side = newSide;

            bool fire = crossed && armed;
            if (fire) armed = false;

            // Re-arm once the price is clearly away from the target again.
            if (Math.Abs(price - targetPrice) >= targetPrice * RearmMargin)
                armed = true;

            return fire;
        }

        /// <summary>Forget the side and re-arm (e.g. the target price changed).</summary>
        public void Reset()
        {
            side = 0;
            armed = true;
        }
    }
}
