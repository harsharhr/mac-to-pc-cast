using System.Text.Json;

namespace MacToPcCast.Core;

public sealed record AppSettings
{
    /// <summary>The name shown in the Mac's Screen Mirroring list.</summary>
    public string PcName { get; init; } = Environment.MachineName;

    /// <summary>Full path to uxplay.exe. Milestone 1 uses an engine that is already on the PC.</summary>
    public string EnginePath { get; init; } = string.Empty;
}

/// <summary>Loads and saves settings as a small JSON file.</summary>
public sealed class SettingsStore(string filePath)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public string FilePath { get; } = filePath;

    /// <summary>%APPDATA%\MacToPcCast\settings.json on Windows.</summary>
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MacToPcCast",
        "settings.json");

    /// <summary>Never throws: a missing or damaged file gives the defaults.</summary>
    public AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Options) ?? new AppSettings();
            }
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
        }

        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        string? folder = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, Options));
    }
}
