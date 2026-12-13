using BTCTicker;
using Xunit;

namespace BTCTicker.Tests
{
    public class PriceParserTests
    {
        const long Min = 1;
        const long Max = 1000000000;

        [Theory]
        [InlineData("9200000", 9200000L)]
        [InlineData("9,200,000", 9200000L)]
        [InlineData("\u00A59,200,000", 9200000L)]
        [InlineData(" 9 200 000 ", 9200000L)]
        [InlineData("9200000\u5186", 9200000L)]
        // Japanese IME: full-width digits, comma, yen sign and ideographic space.
        [InlineData("\uFF19\uFF12\uFF10\uFF10\uFF10\uFF10\uFF10", 9200000L)]
        [InlineData("\uFF19\uFF0C\uFF12\uFF10\uFF10\uFF0C\uFF10\uFF10\uFF10", 9200000L)]
        [InlineData("\uFFE5\uFF19\uFF0C\uFF12\uFF10\uFF10\uFF0C\uFF10\uFF10\uFF10", 9200000L)]
        [InlineData("\u30009200000\u3000", 9200000L)]
        [InlineData("1", 1L)]
        [InlineData("1000000000", 1000000000L)]
        public void Valid_Input_IsParsed(string text, long expected)
        {
            long v;
            Assert.True(PriceParser.TryParse(text, Min, Max, out v));
            Assert.Equal(expected, v);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        [InlineData("abc")]
        [InlineData("9200000.5")]
        [InlineData("-5")]
        [InlineData("+9200000")]
        [InlineData("9,2OO,000")]            // letter O instead of zero
        [InlineData("0")]                    // below the minimum
        [InlineData("1000000001")]           // above the maximum
        [InlineData("99999999999999999999")] // overflows a long
        [InlineData("\u00A5")]               // a yen sign alone
        public void Invalid_Input_IsRejected(string text)
        {
            long v;
            Assert.False(PriceParser.TryParse(text, Min, Max, out v));
            Assert.Equal(0L, v);
        }
    }
}
