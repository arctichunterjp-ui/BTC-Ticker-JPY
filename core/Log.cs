using System;
using System.IO;

namespace BTCTicker
{
    /// <summary>
    /// Tiny error log so "it stopped updating" reports can be diagnosed.
    /// Writes to %LOCALAPPDATA%\BTCTicker\error.log (the Store version's copy lives in
    /// its private app folder). Keeps at most ~256 KB: when full, the old log is
    /// renamed to error.old.log and a new one is started. Never throws.
    /// </summary>
    public static class Log
    {
        const long MaxBytes = 256 * 1024;
        static readonly object Gate = new object();

        public static string Folder
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BTCTicker");
            }
        }

        public static string FilePath { get { return Path.Combine(Folder, "error.log"); } }

        public static void Error(string where, Exception ex)
        {
            // Full ToString(): type, message, stack trace and inner exceptions.
            // 1.2.0/1.2.1 failed Store certification with only "ArgumentException:
            // Parameter is not valid" in the log - the stack is what names the
            // exact line, so never throw it away again.
            Write(where + ": " + (ex == null ? "(no details)" : ex.ToString()));
        }

        public static void Write(string message)
        {
            try
            {
                lock (Gate)
                {
                    Directory.CreateDirectory(Folder);
                    var fi = new FileInfo(FilePath);
                    if (fi.Exists && fi.Length > MaxBytes)
                    {
                        string old = Path.Combine(Folder, "error.old.log");
                        File.Delete(old);
                        File.Move(FilePath, old);
                    }
                    File.AppendAllText(FilePath,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine);
                }
            }
            catch { }
        }
    }
}
