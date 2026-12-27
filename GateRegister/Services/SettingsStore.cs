using System.Text.Json;

namespace GateRegister.Services;

/// <summary>Settings that can be changed in the app (Settings page). Add new settings here.</summary>
// A positional record: OverstayHours becomes a read-only property; "with" creates a changed copy.
public record SiteSettings(int OverstayHours);

/// <summary>
/// Keeps the editable settings in a small JSON file next to the database (App_Data/settings.json,
/// or /app/data/settings.json in Docker), so they survive restarts and container updates without
/// a database change. Registered as a singleton: one instance for the whole app.
/// Defaults come from appsettings.json (Site:OverstayHours) and are used until someone saves.
/// </summary>
public class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _path;
    private readonly Lock _lock = new();       // only one request at a time may read/write the file
    private SiteSettings _current;

    public SettingsStore(string path, SiteSettings defaults)
    {
        _path = path;
        Defaults = defaults;
        _current = Load();
    }

    /// <summary>The values from appsettings.json, shown as "default" on the Settings page.</summary>
    public SiteSettings Defaults { get; }

    public SiteSettings Current
    {
        get { lock (_lock) return _current; }
    }

    public void Save(SiteSettings settings)
    {
        lock (_lock)
        {
            File.WriteAllText(_path, JsonSerializer.Serialize(settings, JsonOptions));
            _current = settings;
        }
    }

    // A missing or damaged file falls back to the defaults instead of stopping the app.
    private SiteSettings Load()
    {
        try
        {
            if (File.Exists(_path))
                return JsonSerializer.Deserialize<SiteSettings>(File.ReadAllText(_path)) ?? Defaults;
        }
        catch (JsonException) { }
        return Defaults;
    }
}
