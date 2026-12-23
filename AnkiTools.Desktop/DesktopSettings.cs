namespace AnkiTools.Desktop;

using System.IO;
using System.Text.Json;

public sealed class DesktopSettings
{
    public List<string> Decks { get; set; } = new();
    public string DefaultDeck { get; set; } = "";
    public string DefaultLevel { get; set; } = "A1";
    public string AnkiConnectUrl { get; set; } = "http://localhost:8765";
    public string ImageModel { get; set; } = "gpt-image-2.5-flare";
    public bool ImagesByDefault { get; set; }
    public bool SyncAfterAdd { get; set; } = true;

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AnkiTools", "desktop-settings.json");

    public static DesktopSettings Load()
    {
        if (!File.Exists(SettingsPath)) return new DesktopSettings();
        var settings = JsonSerializer.Deserialize<DesktopSettings>(File.ReadAllText(SettingsPath))
            ?? throw new InvalidDataException("La configuration est vide.");
        if (settings.Decks is null || settings.Decks.Any(string.IsNullOrWhiteSpace) ||
            string.IsNullOrWhiteSpace(settings.DefaultLevel) || string.IsNullOrWhiteSpace(settings.ImageModel) ||
            !Uri.TryCreate(settings.AnkiConnectUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new InvalidDataException("La configuration de l'interface est invalide.");
        return settings;
    }

    public void Save()
    {
        var directory = Path.GetDirectoryName(SettingsPath)!;
        Directory.CreateDirectory(directory);
        var tempPath = Path.Combine(directory, $"desktop-settings-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(tempPath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tempPath, SettingsPath, true);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }
}
