using System.Collections.ObjectModel;
using System.Reflection;
using System.Windows.Threading;
using MsfsMouseYoke.Engine;

namespace MsfsMouseYoke.UI.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private const int MaxLogLines = 300;
    private const int RecentLines = 6;

    private readonly Dispatcher _dispatcher;

    internal MainViewModel(SettingsSession session, ControlEngine engine)
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        Engine = engine;
        Session = session;
        Settings = new SettingsViewModel(session);
        Live = new LiveViewModel(engine);
        foreach (string line in AppLog.Attach(OnLogLine))
            AddLine(line);
    }

    public SettingsViewModel Settings { get; }

    public LiveViewModel Live { get; }

    public ObservableCollection<string> Log { get; } = new();

    public ObservableCollection<string> RecentLog { get; } = new();

    public string SimConnectSource => Engine.SimConnectSource;

    public string Version { get; } = "Version " + (Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "unknown");

    public string SettingsFolder => Path.GetDirectoryName(Session.FilePath) ?? "";

    internal ControlEngine Engine { get; }

    internal SettingsSession Session { get; }

    // Lines come from the engine thread as well as this one.
    private void OnLogLine(string line) => _dispatcher.BeginInvoke(() => AddLine(line));

    private void AddLine(string line)
    {
        Log.Add(line);
        while (Log.Count > MaxLogLines)
            Log.RemoveAt(0);
        RecentLog.Add(line);
        while (RecentLog.Count > RecentLines)
            RecentLog.RemoveAt(0);
    }
}
