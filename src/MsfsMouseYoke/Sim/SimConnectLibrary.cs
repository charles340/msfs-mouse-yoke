using System.Reflection;
using System.Runtime.InteropServices;

namespace MsfsMouseYoke.Sim;

/// <summary>
/// Finds SimConnect.dll at runtime. The library ships with the MSFS SDK
/// and is not part of this repo, so the app looks for it in a few places
/// instead of linking against it at build time.
/// </summary>
internal static class SimConnectLibrary
{
    public const string FileName = "SimConnect.dll";

    private static bool _registered;
    private static string? _overridePath;

    /// <summary>Where the library was loaded from, once it has been loaded.</summary>
    public static string? LoadedFrom { get; private set; }

    /// <summary>
    /// Hooks up the search. Call before the first SimConnect call.
    /// <paramref name="overridePath"/> is a file or folder picked in the settings.
    /// </summary>
    public static void Register(string? overridePath)
    {
        _overridePath = overridePath;
        if (_registered)
            return;
        NativeLibrary.SetDllImportResolver(typeof(SimConnectLibrary).Assembly, Resolve);
        _registered = true;
    }

    /// <summary>The first place the library exists, or null.</summary>
    public static string? Find() => CandidatePaths().FirstOrDefault(File.Exists);

    public static IEnumerable<string> CandidatePaths()
    {
        if (!string.IsNullOrWhiteSpace(_overridePath))
        {
            yield return Directory.Exists(_overridePath)
                ? Path.Combine(_overridePath, FileName)
                : _overridePath;
        }

        yield return Path.Combine(AppContext.BaseDirectory, FileName);

        // The SDK installers set these. MSFS 2024 uses its own variable.
        foreach (string variable in new[] { "MSFS2024_SDK", "MSFS_SDK" })
        {
            string? root = Environment.GetEnvironmentVariable(variable);
            if (!string.IsNullOrWhiteSpace(root))
                yield return Path.Combine(root, "SimConnect SDK", "lib", FileName);
        }

        yield return @"C:\MSFS 2024 SDK\SimConnect SDK\lib\" + FileName;
        yield return @"C:\MSFS SDK\SimConnect SDK\lib\" + FileName;
    }

    private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (!libraryName.Equals(FileName, StringComparison.OrdinalIgnoreCase)
            && !libraryName.Equals("SimConnect", StringComparison.OrdinalIgnoreCase))
        {
            return IntPtr.Zero;
        }

        foreach (string path in CandidatePaths())
        {
            if (File.Exists(path) && NativeLibrary.TryLoad(path, out IntPtr handle))
            {
                LoadedFrom = path;
                return handle;
            }
        }

        // Fall back to the normal search, which ends in DllNotFoundException.
        return IntPtr.Zero;
    }
}
