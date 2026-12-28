using Kyuto.Core;
using Kyuto.Storage.Database;

namespace Kyuto.App.Services;

/// <summary>
/// The settings table with every failure swallowed and logged. Reading gives null and writing does nothing when the
/// database is missing or fails, so no caller needs its own try/catch. Pass <see cref="Get"/> and <see cref="Set"/>
/// wherever a service takes read and write functions.
/// </summary>
internal sealed class SafeSettings(PlayerDatabase? db)
{
    public string? Get(string key)
    {
        try { return db?.GetSetting(key); }
        catch (Exception ex)
        {
            Log.Warn("settings", "read " + key, ex);
            return null;
        }
    }

    /// <summary>A switch, stored as "1" or "0"; <paramref name="fallback"/> when it was never touched.</summary>
    public bool Get(string key, bool fallback) => Get(key) switch { "1" => true, "0" => false, _ => fallback };

    public void Set(string key, string value)
    {
        try { db?.SetSetting(key, value); }
        catch (Exception ex) { Log.Warn("settings", "save " + key, ex); }
    }

    public void Set(string key, bool on) => Set(key, on ? "1" : "0");

    public void Remove(string key)
    {
        try { db?.RemoveSetting(key); }
        catch (Exception ex) { Log.Warn("settings", "remove " + key, ex); }
    }
}
