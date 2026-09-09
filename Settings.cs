using System.Text.Json;

namespace NetMonitor;

public sealed class Settings
{
    public int UpdateIntervalMs { get; set; } = 1000;
    public bool ShowBits { get; set; } = false;
    public bool ShowWidget { get; set; } = true;
    public bool DockToTray { get; set; } = true;
    public int WidgetX { get; set; } = 8;
    public int WidgetY { get; set; } = 8;
    public bool AlwaysOnTop { get; set; } = true;
    public bool LockedPosition { get; set; } = false;
    public string ThemeName { get; set; } = "Dark";
    public bool StartupHintShown { get; set; } = false;
    public bool AdminHintShown { get; set; } = false;
    public string InterfaceName { get; set; } = string.Empty;
    public string ProgramSortMode { get; set; } = "Speed";

    private static readonly string ConfigPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "NetMonitor", "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                var s = JsonSerializer.Deserialize<Settings>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (s != null)
                {
                    s.Clamp();
                    return s;
                }
            }
        }
        catch
        {
            // Fall back to defaults on any error.
        }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath)!);
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Ignore persistence errors.
        }
    }

    public void ResetToDefaults()
    {
        UpdateIntervalMs = 1000;
        ShowBits = false;
        ShowWidget = true;
        DockToTray = true;
        WidgetX = 8;
        WidgetY = 8;
        AlwaysOnTop = true;
        LockedPosition = false;
        ThemeName = "Dark";
        InterfaceName = string.Empty;
        ProgramSortMode = "Speed";
    }

    private void Clamp()
    {
        if (UpdateIntervalMs < 200) UpdateIntervalMs = 200;
        if (UpdateIntervalMs > 5000) UpdateIntervalMs = 5000;
    }
}
