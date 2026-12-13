using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace MsfsMouseYoke.Sim;

/// <summary>
/// Finds SimConnect.dll at runtime. A copy from the MSFS SDK is built into
/// the exe (see third_party/SimConnect), but a file picked in the settings
/// or placed next to the exe wins, so a newer SDK copy can be dropped in.
/// </summary>
internal static class SimConnectLibrary
{
    public const string FileName = "SimConnect.dll";

    /// <summary>The name the built-in copy has in the assembly's resources.</summary>
    private const string ResourceName = "SimConnect.dll";

    private static readonly Lazy<string?> Bundled = new(ExtractBundled);
    private static bool _registered;
    private static string? _overridePath;

    /// <summary>Where the library was loaded from, once it has been loaded.</summary>
    public static string? LoadedFrom { get; private set; }

    /// <summary>Why the built-in copy could not be used, if it could not.</summary>
    public static string? BundledError { get; private set; }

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

    public static bool IsBundled(string? path) =>
        path is not null && Bundled.IsValueCreated && string.Equals(path, Bundled.Value, StringComparison.OrdinalIgnoreCase);

    /// <summary>A short description of a path from <see cref="Find"/>, for the UI.</summary>
    public static string Describe(string? path) => path switch
    {
        null => "Not found",
        _ when IsBundled(path) => "Built-in copy from the MSFS SDK",
        _ => path,
    };

    public static IEnumerable<string> CandidatePaths()
    {
        if (!string.IsNullOrWhiteSpace(_overridePath))
        {
            yield return Directory.Exists(_overridePath)
                ? Path.Combine(_overridePath, FileName)
                : _overridePath;
        }

        yield return Path.Combine(AppContext.BaseDirectory, FileName);

        if (Bundled.Value is { } bundled)
            yield return bundled;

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

    /// <summary>
    /// Writes the built-in copy to a folder named after its hash, unless an
    /// identical file is already there. Windows can only load a DLL from a
    /// file, and a single-file publish has no folder of its own to put it in.
    /// </summary>
    private static string? ExtractBundled()
    {
        try
        {
            using var stream = typeof(SimConnectLibrary).Assembly.GetManifestResourceStream(ResourceName);
            if (stream is null)
                return null;

            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);
            byte[] hash = SHA256.HashData(bytes);

            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MsfsMouseYoke", "SimConnect", Convert.ToHexStringLower(hash)[..16]);
            string path = Path.Combine(dir, FileName);

            if (File.Exists(path) && SHA256.HashData(File.ReadAllBytes(path)).AsSpan().SequenceEqual(hash))
                return path;

            Directory.CreateDirectory(dir);
            string temp = $"{path}.{Environment.ProcessId}.tmp";
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, path, overwrite: true);
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            BundledError = ex.Message;
            return null;
        }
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
