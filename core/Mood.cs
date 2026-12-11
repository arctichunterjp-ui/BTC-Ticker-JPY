namespace BTCTicker
{
    /// <summary>How the Bit mascot feels about the price right now.</summary>
    public enum Mood
    {
        /// <summary>Quiet market (or offline): sleepy.</summary>
        Flat = 0,
        /// <summary>Price ticked up: happy.</summary>
        Up = 1,
        /// <summary>Price ticked down: worried.</summary>
        Down = 2,
        /// <summary>Price is close to the alert level: alert eyes.</summary>
        Near = 3,
        /// <summary>Price is at or below the alert level: panic.</summary>
        Alert = 4,
    }

    /// <summary>
    /// Turns each new price (plus the result of the alert rules) into a Mood.
    /// Priority: Alert, then Near, then Up/Down, then Flat. It builds on
    /// AlertState instead of repeating its rules, so the mascot panics at
    /// exactly the moment the alert fires, and no UI code is needed here.
    /// </summary>
    public class MoodTracker
    {
        /// <summary>"Near" = the percentage shown on the second line is at most this.</summary>
        public const double NearPercent = 3.0;

        /// <summary>Price must repeat this many polls in a row to become Flat.</summary>
        public const int FlatAfterUnchangedPolls = 4;

        long previous;
        int unchanged;
        Mood direction = Mood.Flat;

        public Mood Update(long price, AlertResult alert)
        {
            if (previous > 0)
            {
                if (price > previous)
                {
                    direction = Mood.Up;
                    unchanged = 0;
                }
                else if (price < previous)
                {
                    direction = Mood.Down;
                    unchanged = 0;
                }
                else if (++unchanged >= FlatAfterUnchangedPolls)
                {
                    direction = Mood.Flat;
                }
            }
            previous = price;

            if (alert.AtAlert) return Mood.Alert;
            if (alert.PercentAbove <= NearPercent) return Mood.Near;
            return direction;
        }

        public void Reset()
        {
            previous = 0;
            unchanged = 0;
            direction = Mood.Flat;
        }
    }
}
