using System.Globalization;
using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke;

/// <summary>
/// Writes to log.txt next to settings.json and passes each line to the
/// window. Safe to call from any thread.
/// </summary>
internal static class AppLog
{
    private const int HistoryLines = 300;

    private static readonly object Gate = new();
    private static readonly Queue<string> History = new();
    private static StreamWriter? _writer;
    private static Action<string>? _listeners;

    public static string FilePath { get; } = Path.Combine(SettingsStore.DefaultDirectory, "log.txt");

    /// <summary>
    /// Adds a listener and returns the lines written so far, in one step so
    /// no line is missed or seen twice. Listeners run on the writing thread.
    /// </summary>
    public static IReadOnlyList<string> Attach(Action<string> listener)
    {
        lock (Gate)
        {
            _listeners += listener;
            return History.ToArray();
        }
    }

    public static void Detach(Action<string> listener)
    {
        lock (Gate)
        {
            _listeners -= listener;
        }
    }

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
        Action<string>? listeners;
        lock (Gate)
        {
            _writer?.WriteLine(line);
            History.Enqueue(line);
            while (History.Count > HistoryLines)
                History.Dequeue();
            listeners = _listeners;
        }
        listeners?.Invoke(line);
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
