using System;

namespace BTCTicker
{
    /// <summary>What the UI should do after a new price arrives.</summary>
    public struct AlertResult
    {
        /// <summary>Price is at or below the alert price.</summary>
        public bool AtAlert;
        /// <summary>Play the alert sound now (first time reaching the level since it re-armed).</summary>
        public bool ShouldBeep;
        /// <summary>How far the price is above the alert, in percent of the current price.</summary>
        public double PercentAbove;
        /// <summary>
        /// Signed distance of the alert from the current price, in percent of
        /// the current price, rounded to 1 decimal: positive = alert is above
        /// the price, negative = alert is below it, 0.0 = at the alert (or
        /// within 0.05% of it). This is what the subtext line shows, so an
        /// alert set above the price (a target) reads "22.3% above" instead
        /// of claiming the price is at the alert.
        /// </summary>
        public double DistancePercent;
    }

    /// <summary>
    /// Price-alert rules, kept free of any UI code so they can be unit-tested.
    /// The alert fires once when the price falls to the alert level, and re-arms
    /// only after the price rises RearmMargin (0.5%) above it.
    /// </summary>
    public class AlertState
    {
        public const double RearmMargin = 0.005;

        public long AlertPrice { get; private set; }
        public bool Alerted { get; private set; }

        public AlertState(long alertPrice)
        {
            SetAlertPrice(alertPrice);
        }

        /// <summary>Change the alert level; always re-arms the alert.</summary>
        public void SetAlertPrice(long alertPrice)
        {
            if (alertPrice <= 0) throw new ArgumentOutOfRangeException(nameof(alertPrice));
            AlertPrice = alertPrice;
            Alerted = false;
        }

        public AlertResult Evaluate(long price)
        {
            if (price <= 0) throw new ArgumentOutOfRangeException(nameof(price));

            var r = new AlertResult();
            r.DistancePercent = AlertDistance.Percent(AlertPrice, price);
            if (price <= AlertPrice)
            {
                r.AtAlert = true;
                if (!Alerted)
                {
                    Alerted = true;
                    r.ShouldBeep = true;
                }
            }
            else
            {
                if (price > AlertPrice * (1 + RearmMargin))
                    Alerted = false;
                r.PercentAbove = Math.Round((price - AlertPrice) / (double)price * 100, 1);
            }
            return r;
        }
    }

    /// <summary>
    /// Signed distance math shared by the subtext line and the Set alert
    /// price dialog's live distance line / quick-set buttons. Pure functions
    /// (no alert state), so typing in the dialog never beeps or re-arms.
    /// </summary>
    public static class AlertDistance
    {
        /// <summary>
        /// How far the alert is from the current price, in percent of the
        /// current price, rounded to 1 decimal. Positive = alert above the
        /// price, negative = below, 0.0 = at it (within 0.05%).
        /// </summary>
        public static double Percent(long alertPrice, long currentPrice)
        {
            if (currentPrice <= 0) throw new ArgumentOutOfRangeException(nameof(currentPrice));
            return Math.Round((alertPrice - currentPrice) / (double)currentPrice * 100, 1);
        }

        /// <summary>Quick-set price: percentBelow % under the current price (0 = current).</summary>
        public static long QuickSetPrice(long currentPrice, double percentBelow)
        {
            return (long)Math.Round(currentPrice * (1 - percentBelow / 100.0));
        }

        /// <summary>Step the value by delta, clamped to [min, max].</summary>
        public static long Adjust(long value, long delta, long min, long max)
        {
            long v = value + delta;
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }

    /// <summary>
    /// The subtext line under the price: always the signed distance between
    /// the alert and the current price ("alert ¥9,030,180 is 22.3% above"),
    /// whichever side the alert is on. Shared by the Windows and Linux UIs
    /// so both say exactly the same thing.
    /// </summary>
    public static class AlertSubtext
    {
        public static string Format(UiStrings s, long alertPrice, AlertResult result)
        {
            string price = alertPrice.ToString("N0");
            double d = result.DistancePercent;
            if (d > 0)
                return string.Format(s.SpotAboveFormat, price, d.ToString("0.0"));
            if (d < 0)
                return string.Format(s.SpotBelowFormat, price, (-d).ToString("0.0"));
            return string.Format(s.AtAlertFormat, price, "0.0");
        }

        /// <summary>
        /// The dialog's live distance line, e.g. "21.2% below the current
        /// price." Same signed percent as the subtext.
        /// </summary>
        public static string FormatDistance(UiStrings s, long alertPrice, long currentPrice)
        {
            double d = AlertDistance.Percent(alertPrice, currentPrice);
            if (d > 0) return string.Format(s.DialogDistanceAboveFormat, d.ToString("0.0"));
            if (d < 0) return string.Format(s.DialogDistanceBelowFormat, (-d).ToString("0.0"));
            return string.Format(s.DialogDistanceAtFormat, "0.0");
        }
    }
}
