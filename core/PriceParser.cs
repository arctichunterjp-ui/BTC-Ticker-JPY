using System.Globalization;
using System.Text;

namespace BTCTicker
{
    /// <summary>
    /// Turns what a person typed into a yen price. Accepts ASCII and
    /// full-width digits (a Japanese IME types full-width digits and commas
    /// by default), thousands separators (, and the full-width comma), a yen
    /// sign (half- or full-width) or the character for yen at the end, and
    /// spaces. Anything else (letters, a decimal point, a minus sign)
    /// is rejected. No UI dependencies, so it is unit-tested.
    /// </summary>
    public static class PriceParser
    {
        public static bool TryParse(string text, long min, long max, out long value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;

            var digits = new StringBuilder();
            foreach (char c in text)
            {
                if (c >= '0' && c <= '9')
                    digits.Append(c);
                else if (c >= '\uFF10' && c <= '\uFF19')      // full-width 0-9
                    digits.Append((char)('0' + (c - '\uFF10')));
                else if (c == ',' || c == '\uFF0C' || c == '\u3001'   // comma variants
                         || c == '\u00A5' || c == '\uFFE5'            // yen signs
                         || c == '\u5186'                              // the yen character
                         || char.IsWhiteSpace(c))                     // includes U+3000
                    continue;
                else
                    return false;
            }
            if (digits.Length == 0) return false;

            long v;
            if (!long.TryParse(digits.ToString(), NumberStyles.None,
                    CultureInfo.InvariantCulture, out v))
                return false; // too many digits for a long
            if (v < min || v > max) return false;
            value = v;
            return true;
        }
    }
}
