using System.Windows.Threading;
using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Engine;

namespace MsfsMouseYoke.UI.ViewModels;

/// <summary>
/// The settings being shown in the window. Every change goes to the
/// engine at once and is saved a moment later, so there is no OK button
/// to forget.
/// </summary>
internal sealed class SettingsSession
{
    private readonly SettingsStore _store;
    private readonly ControlEngine _engine;
    private readonly DispatcherTimer _saveTimer = new() { Interval = TimeSpan.FromMilliseconds(400) };

    public SettingsSession(SettingsStore store, AppSettings settings, ControlEngine engine)
    {
        _store = store;
        _engine = engine;
        Current = settings;
        _saveTimer.Tick += (_, _) => Save();
    }

    /// <summary>Only edit through <see cref="Edit"/>, so the change is applied and saved.</summary>
    public AppSettings Current { get; private set; }

    public string FilePath => _store.FilePath;

    public event EventHandler? Changed;

    public void Edit(Action<AppSettings> change)
    {
        change(Current);
        Commit();
    }

    public void Replace(AppSettings settings)
    {
        Current = settings;
        Commit();
    }

    /// <summary>Saves now if a save is waiting. Call before the app exits.</summary>
    public void Flush()
    {
        if (_saveTimer.IsEnabled)
            Save();
    }

    private void Commit()
    {
        Current.Normalize();
        _engine.ApplySettings(Current);
        // Sliders change many times a second while dragged; save once they stop.
        _saveTimer.Stop();
        _saveTimer.Start();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Save()
    {
        _saveTimer.Stop();
        try
        {
            _store.Save(Current);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLog.Write("Could not save settings: " + ex.Message);
        }
    }
}
