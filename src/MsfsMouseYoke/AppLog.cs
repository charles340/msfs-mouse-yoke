using System.Globalization;
using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke;

/// <summary>Writes to log.txt next to settings.json and passes each line to the main window.</summary>
internal static class AppLog
{
    private static readonly object Gate = new();
    private static StreamWriter? _writer;

    public static string FilePath { get; } = Path.Combine(SettingsStore.DefaultDirectory, "log.txt");

    public static event Action<string>? LineWritten;

    public static void Start()
    {
        try
        {
            Directory.CreateDirectory(SettingsStore.DefaultDirectory);
            // A fresh file each run keeps it short.
            _writer = new StreamWriter(FilePath, append: false) { AutoFlush = true };
        }
        catch (IOException)
        {
            // Another copy may hold the file. Logging to the window still works.
            _writer = null;
        }
        catch (UnauthorizedAccessException)
        {
            _writer = null;
        }
    }

    public static void Write(string message)
    {
        string line = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + message;
        lock (Gate)
        {
            _writer?.WriteLine(line);
        }
        LineWritten?.Invoke(line);
    }

    public static void Stop()
    {
        lock (Gate)
        {
            _writer?.Dispose();
            _writer = null;
        }
    }
}
