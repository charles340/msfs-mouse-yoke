using System.ComponentModel;
using System.Diagnostics;

namespace MsfsMouseYoke.UI;

internal static class Shell
{
    /// <summary>Opens a folder in Explorer or a link in the browser.</summary>
    public static void Open(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
        }
        catch (Win32Exception ex)
        {
            AppLog.Write($"Could not open {target}: {ex.Message}");
        }
    }
}
