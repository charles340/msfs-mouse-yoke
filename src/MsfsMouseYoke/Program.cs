using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.UI;

namespace MsfsMouseYoke;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Two copies would fight over the same mouse buttons.
        using var mutex = new Mutex(initiallyOwned: true, @"Local\MsfsMouseYoke.SingleInstance", out bool first);
        if (!first)
        {
            MessageBox.Show("MSFS Mouse Yoke is already running.", "MSFS Mouse Yoke",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        AppLog.Start();
        Application.ThreadException += (_, e) => AppLog.Write("Unexpected error: " + e.Exception);

        var store = new SettingsStore(SettingsStore.DefaultPath);
        var settings = store.Load();
        if (store.LoadError is { } error)
            AppLog.Write(error);

        try
        {
            Application.Run(new MainForm(store, settings));
        }
        finally
        {
            AppLog.Stop();
        }
    }
}
