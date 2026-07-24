using System.Text;

namespace TimeKeeper;

internal static class AppLog
{
    private static readonly object Sync = new();
    private static string _path = string.Empty;

    public static void Initialize()
    {
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TimeKeeper", "Logs");
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, $"timekeeper-{DateTime.UtcNow:yyyyMMdd}.log");
        Info($"Application started. Version={Application.ProductVersion}");
    }

    public static void Info(string message) => Write("INFO", message);
    public static void Error(Exception ex) => Write("ERROR", ex.ToString());

    private static void Write(string level, string message)
    {
        try
        {
            lock (Sync)
                File.AppendAllText(_path, $"{DateTime.UtcNow:O} [{level}] {message}{Environment.NewLine}", Encoding.UTF8);
        }
        catch { /* Logging must not crash the time clock. */ }
    }
}
