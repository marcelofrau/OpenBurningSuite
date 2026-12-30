using System;
using System.IO;

namespace OpenBurningSuite.Helpers;

public static class Logger
{
    // Null when no writable log directory exists; messages then go to stderr only.
    private static readonly string? LogPath;
    private static readonly object _lock = new();

    static Logger()
    {
        // The application directory can be read-only (AppImage, Flatpak, Snap, /usr/lib),
        // so logs go to the per-user data directory, with the temp directory as a fallback.
        // This constructor must never throw: that would stop the application from starting.
        var logDir = TryCreateLogDir(() => Environment.GetFolderPath(
                         Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create))
                     ?? TryCreateLogDir(Path.GetTempPath);

        if (logDir != null)
            LogPath = Path.Combine(logDir, $"obs_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.log");
    }

    private static string? TryCreateLogDir(Func<string> getBaseDir)
    {
        try
        {
            var baseDir = getBaseDir();
            if (string.IsNullOrEmpty(baseDir))
                return null;

            var dir = Path.Combine(baseDir, "OpenBurningSuite", "logs");
            Directory.CreateDirectory(dir);
            return dir;
        }
        catch
        {
            return null;
        }
    }

    public static void Info(string message) => Write("INFO", message);
    public static void Warn(string message) => Write("WARN", message);
    public static void Error(string message) => Write("ERROR", message);
    public static void Error(Exception ex, string context = "") => Write("FATAL", $"{context}: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");

    private static void Write(string level, string message)
    {
        lock (_lock)
        {
            try
            {
                var line = $"[{DateTime.Now:HH:mm:ss.fff}] [{level}] {message}";
                Console.Error.WriteLine(line);
                if (LogPath != null)
                    File.AppendAllText(LogPath, line + Environment.NewLine);
            }
            catch
            {
            }
        }
    }
}
