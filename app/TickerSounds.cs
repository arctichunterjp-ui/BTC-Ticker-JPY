using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Reflection;

namespace BTCTicker
{
    /// <summary>
    /// The ticker's optional sounds: a soft rising chime when the price
    /// moves up, a soft falling tone when it moves down, and a brighter
    /// three-note chime when the target price is reached. The WAVs are
    /// small original tones embedded as resources (composed for this app -
    /// no third-party audio). Every load and playback is guarded: an audio
    /// failure is logged once and simply means silence, it can never crash
    /// the ticker.
    /// </summary>
    static class TickerSounds
    {
        static readonly Dictionary<string, SoundPlayer> players =
            new Dictionary<string, SoundPlayer>();

        public static void PlayUp() { Play("sound-up"); }
        public static void PlayDown() { Play("sound-down"); }
        public static void PlayTarget() { Play("sound-target"); }

        static void Play(string name)
        {
            try
            {
                SoundPlayer player = Load(name);
                if (player != null) player.Play(); // asynchronous
            }
            catch (Exception ex) { Log.Error("Play sound " + name, ex); }
        }

        /// <summary>
        /// Loads (but does not play) all three sounds. Used by the CI
        /// smoke self-test so a missing or corrupt embedded WAV fails the
        /// build instead of reaching users. True when all three loaded.
        /// </summary>
        internal static bool SelfTestLoad()
        {
            return Load("sound-up") != null &&
                   Load("sound-down") != null &&
                   Load("sound-target") != null;
        }

        static SoundPlayer Load(string name)
        {
            SoundPlayer player;
            if (players.TryGetValue(name, out player)) return player;
            player = LoadFresh(name);
            players[name] = player; // null is cached too: logged once, never retried
            return player;
        }

        static SoundPlayer LoadFresh(string name)
        {
            string resource = "BTCTicker.Assets." + name + ".wav";
            try
            {
                using (var stream = Assembly.GetExecutingAssembly()
                        .GetManifestResourceStream(resource))
                {
                    if (stream == null)
                    {
                        Log.Write("Sound missing: " + resource);
                        return null;
                    }
                    // Copy it: SoundPlayer needs its stream for life, and
                    // the manifest stream is disposed with the using block.
                    var copy = new MemoryStream();
                    stream.CopyTo(copy);
                    copy.Position = 0;
                    var player = new SoundPlayer(copy);
                    player.Load(); // synchronous; throws on an invalid WAV
                    return player;
                }
            }
            catch (Exception ex)
            {
                Log.Error("Load sound " + resource, ex);
                return null;
            }
        }
    }
}
