using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Native;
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

        // The UI timer drives the control updates. At the default 15.6 ms
        // timer resolution a 16 ms interval only fires every 31 ms, which
        // halves the update rate. Since Windows 10 2004 this only affects
        // this process.
        WinMm.timeBeginPeriod(1);
        try
        {
            Application.Run(new MainForm(store, settings));
        }
        finally
        {
            WinMm.timeEndPeriod(1);
            AppLog.Stop();
        }
    }
}
