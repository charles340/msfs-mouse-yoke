using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MsfsMouseYoke.Core.Settings;

/// <summary>Loads and saves <see cref="AppSettings"/> as a JSON file.</summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        // Keep "+" readable in bindings like "Ctrl+Y". The file is only read locally.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters =
        {
            new JsonStringEnumConverter(),
            new InputBindingJsonConverter(),
        },
    };

    public SettingsStore(string path)
    {
        FilePath = path;
    }

    public static string DefaultDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MsfsMouseYoke");

    public static string DefaultPath { get; } = Path.Combine(DefaultDirectory, "settings.json");

    public string FilePath { get; }

    /// <summary>Set when the last <see cref="Load"/> had to throw away an unreadable file.</summary>
    public string? LoadError { get; private set; }

    public AppSettings Load()
    {
        LoadError = null;
        if (!File.Exists(FilePath))
            return Defaults();

        try
        {
            var settings = Deserialize(File.ReadAllText(FilePath));
            settings.Normalize();
            return settings;
        }
        catch (JsonException ex)
        {
            // Keep the broken file around so the user can see what was wrong with it.
            string backup = FilePath + ".bad";
            File.Copy(FilePath, backup, overwrite: true);
            LoadError = $"Could not read {FilePath} ({ex.Message}). It was copied to {backup} and defaults were loaded.";
            return Defaults();
        }
    }

    public void Save(AppSettings settings)
    {
        string? dir = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        // Write to a temp file first so a crash halfway through cannot leave a truncated file.
        string temp = FilePath + ".tmp";
        File.WriteAllText(temp, Serialize(settings));
        File.Move(temp, FilePath, overwrite: true);
    }

    public static string Serialize(AppSettings settings) => JsonSerializer.Serialize(settings, Options);

    public static AppSettings Deserialize(string json)
    {
        var settings = JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings();
        settings.Normalize();
        return settings;
    }

    private static AppSettings Defaults()
    {
        var settings = new AppSettings();
        settings.Normalize();
        return settings;
    }
}
