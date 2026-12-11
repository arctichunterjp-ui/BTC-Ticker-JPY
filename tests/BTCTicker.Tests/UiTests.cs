using System;
using System.IO;
using System.Reflection;
using BTCTicker;
using Xunit;

namespace BTCTicker.Tests
{
    public class UiTests
    {
        static string[] AllStrings(UiStrings s)
        {
            var fields = typeof(UiStrings).GetFields(BindingFlags.Public | BindingFlags.Instance);
            var values = new string[fields.Length];
            for (int i = 0; i < fields.Length; i++)
                values[i] = (string)fields[i].GetValue(s);
            return values;
        }

        [Theory]
        [InlineData("en")]
        [InlineData("ja")]
        public void EveryString_IsFilled(string lang)
        {
            foreach (string v in AllStrings(UiStrings.Get(lang)))
                Assert.False(string.IsNullOrWhiteSpace(v));
        }

        [Theory]
        [InlineData("en")]
        [InlineData("ja")]
        public void FormatStrings_HaveTheirPlaceholders(string lang)
        {
            var s = UiStrings.Get(lang);
            Assert.Contains("{0}", s.SpotBelowFormat);
            Assert.Contains("{1}", s.SpotBelowFormat);
            Assert.Contains("{0}", s.OfflineLastUpdateFormat);
            Assert.Contains("{0}", s.AboutBodyFormat);
            Assert.Contains("{0}", s.BalloonTextFormat);
        }

        [Fact]
        public void Languages_ReallyDiffer()
        {
            Assert.NotEqual(UiStrings.Get("en").Connecting, UiStrings.Get("ja").Connecting);
            Assert.NotEqual(UiStrings.Get("en").MenuExit, UiStrings.Get("ja").MenuExit);
            // Unknown languages fall back to English.
            Assert.Equal(UiStrings.Get("en").Connecting, UiStrings.Get("fr").Connecting);
        }

        [Fact]
        public void ResolveLanguage_ExplicitValuesWin()
        {
            Assert.Equal("en", UiSettings.ResolveLanguage("en"));
            Assert.Equal("ja", UiSettings.ResolveLanguage("ja"));
            string auto = UiSettings.ResolveLanguage("auto");
            Assert.True(auto == "en" || auto == "ja");
        }

        [Fact]
        public void UiSettings_RoundTrips_AndClampsBadValues()
        {
            string dir = Path.Combine(Path.GetTempPath(), "btcticker-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                var s = new UiSettings { Language = "ja", Theme = "light", Size = "large", Opacity = 75, TopMost = false, Mascot = false };
                s.Save(dir);
                var loaded = UiSettings.Load(dir);
                Assert.Equal("ja", loaded.Language);
                Assert.Equal("light", loaded.Theme);
                Assert.Equal("large", loaded.Size);
                Assert.Equal(75, loaded.Opacity);
                Assert.False(loaded.TopMost);
                Assert.False(loaded.Mascot);

                // Hand-edited nonsense falls back to safe values.
                File.WriteAllText(Path.Combine(dir, UiSettings.FileName),
                    "lang=xx\ntheme=neon\nsize=huge\nopacity=999\ntopmost=maybe\nmascot=maybe\n");
                var clamped = UiSettings.Load(dir);
                Assert.Equal("auto", clamped.Language);
                Assert.Equal("dark", clamped.Theme);
                Assert.Equal("compact", clamped.Size);
                Assert.Equal(100, clamped.Opacity);
                Assert.True(clamped.TopMost);
                Assert.True(clamped.Mascot);

                File.WriteAllText(Path.Combine(dir, UiSettings.FileName), "opacity=10\n");
                Assert.Equal(50, UiSettings.Load(dir).Opacity); // floor is 50%
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void UiSettings_MissingFile_GivesDefaults()
        {
            string dir = Path.Combine(Path.GetTempPath(), "btcticker-tests-" + Guid.NewGuid().ToString("N"));
            var s = UiSettings.Load(dir);
            Assert.Equal("auto", s.Language);
            Assert.Equal("dark", s.Theme);
            Assert.Equal("compact", s.Size);
            Assert.Equal(100, s.Opacity);
            Assert.True(s.TopMost);
            Assert.True(s.Mascot);
        }
    }
}
