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
}
