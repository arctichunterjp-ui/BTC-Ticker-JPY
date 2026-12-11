using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace BTCTicker
{
    /// <summary>
    /// Loads Bit's pictures from the embedded resources, once, and caches them.
    /// Every load is guarded: graphics code failed Store certification before
    /// (1.2.0 / 1.2.1), so a missing or unreadable picture is logged ONCE and
    /// simply means "no mascot" - it can never stop the ticker from starting.
    /// </summary>
    static class MoodAssets
    {
        static readonly Dictionary<Mood, Bitmap> faces = new Dictionary<Mood, Bitmap>();
        static readonly Dictionary<Mood, Icon> icons = new Dictionary<Mood, Icon>();

        static string Name(string kind, Mood mood, string ext)
        {
            return "BTCTicker.Assets." + kind + "-" + mood.ToString().ToLowerInvariant() + "." + ext;
        }

        /// <summary>True when the mascot pictures could be loaded.</summary>
        public static bool Available { get { return Face(Mood.Flat) != null; } }

        /// <summary>The picture shown in the ticker window for a mood, or null.</summary>
        public static Bitmap Face(Mood mood)
        {
            Bitmap b;
            if (faces.TryGetValue(mood, out b)) return b;
            b = LoadBitmap(Name("bit", mood, "png"));
            faces[mood] = b; // null is cached too: a failure is logged once, never retried
            return b;
        }

        /// <summary>The tray icon for a mood, or null.</summary>
        public static Icon TrayIcon(Mood mood)
        {
            Icon i;
            if (icons.TryGetValue(mood, out i)) return i;
            i = LoadIcon(Name("tray", mood, "ico"));
            icons[mood] = i;
            return i;
        }

        static Bitmap LoadBitmap(string name)
        {
            try
            {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                {
                    if (stream == null) { Log.Write("Mascot picture missing: " + name); return null; }
                    // Copy it: a Bitmap made from a stream needs that stream for life.
                    using (var tmp = new Bitmap(stream)) return new Bitmap(tmp);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Mascot picture " + name, ex);
                return null;
            }
        }

        static Icon LoadIcon(string name)
        {
            try
            {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                {
                    if (stream == null) { Log.Write("Mascot icon missing: " + name); return null; }
                    try { return new Icon(stream, SystemInformation.SmallIconSize); }
                    catch
                    {
                        stream.Position = 0;
                        return new Icon(stream);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("Mascot icon " + name, ex);
                return null;
            }
        }
    }
}
