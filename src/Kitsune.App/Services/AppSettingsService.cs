using System.IO;
using System.Text.Json;

namespace Kitsune.App.Services;

public sealed class SavedEditorEntry
{
    public string Name { get; set; } = string.Empty;
    public string ExecutablePath { get; set; } = string.Empty;
}

public sealed class AppSettings
{
    public const int CurrentThemeSchemaVersion = 2;

    public int ThemeSchemaVersion { get; set; } = CurrentThemeSchemaVersion;
    public string ThemeToneId { get; set; } = "swiss";
    public string CustomBaseHex { get; set; } = "#0A0A0A";
    public string ButtonAccentId { get; set; } = "monochrome";
    public string CustomButtonStartHex { get; set; } = "#FAFAFA";
    public string CustomButtonEndHex { get; set; } = "#FAFAFA";
    public string? LastExternalEditorPath { get; set; }
    public List<SavedEditorEntry> CustomExternalEditors { get; set; } = new();
}

public static class AppSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string SettingsFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Kitsune",
        "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
            {
                return new AppSettings();
            }

            using var doc = JsonDocument.Parse(File.ReadAllText(SettingsFilePath));
            bool hasSchema = doc.RootElement.TryGetProperty(nameof(AppSettings.ThemeSchemaVersion), out var schemaProp)
                             && schemaProp.TryGetInt32(out int ver)
                             && ver >= AppSettings.CurrentThemeSchemaVersion;

            var settings = JsonSerializer.Deserialize<AppSettings>(doc.RootElement.GetRawText(), JsonOptions) ?? new AppSettings();
            if (!hasSchema)
            {
                // Migrate legacy v0.1.0–v0.1.7 glass/gradient theme settings to v0.1.8 Swiss Editorial Dark Monochrome.
                settings.ThemeSchemaVersion = AppSettings.CurrentThemeSchemaVersion;
                settings.ThemeToneId = "swiss";
                settings.CustomBaseHex = "#0A0A0A";
                settings.ButtonAccentId = "monochrome";
                settings.CustomButtonStartHex = "#FAFAFA";
                settings.CustomButtonEndHex = "#FAFAFA";
                Save(settings);
            }

            return settings;
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            settings.ThemeSchemaVersion = AppSettings.CurrentThemeSchemaVersion;
            var dir = Path.GetDirectoryName(SettingsFilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(SettingsFilePath, json);
        }
        catch
        {
            // Ignore transient persistence failures so UI remains responsive.
        }
    }
}
