using System.Globalization;
using Kyuto.Core.Playback;

namespace Kyuto.App.Services;

/// <summary>
/// The small playback settings: keep playing when the queue ends, level the volume between songs, the speed and
/// how many songs the disk cache keeps. Read once at start and written through to the settings table, so asking
/// for one never touches the database.
/// </summary>
internal sealed class PlaybackPrefs(SafeSettings settings)
{
    private const string AutoPlayKey = "playback.autoplay";
    private const string NormalizeKey = "playback.normalize";
    private const string SpeedKey = "playback.speed";
    private const string CacheKey = "cache.limit";
    private const string NotifyKey = "notifications.enabled";
    private const string TrayKey = "app.closeToTray";

    /// <summary>When the queue runs out, go on with similar music. On by default.</summary>
    public bool AutoPlay { get; private set; } = settings.Get(AutoPlayKey, fallback: true);

    /// <summary>Turn loud songs down to a common level. On by default (it needs a signed-in account to know the levels).</summary>
    public bool Normalize { get; private set; } = settings.Get(NormalizeKey, fallback: true);

    /// <summary>0.5 to 3, 1 is normal.</summary>
    public double Speed { get; private set; } =
        double.TryParse(settings.Get(SpeedKey), NumberStyles.Float, CultureInfo.InvariantCulture, out var speed)
            ? PlaybackSpeed.normalize(speed)
            : 1.0;

    /// <summary>How many songs the disk cache keeps; 0 turns it off.</summary>
    public int CacheLimit { get; private set; } =
        int.TryParse(settings.Get(CacheKey), NumberStyles.Integer, CultureInfo.InvariantCulture, out var limit)
            ? CachePolicy.normalizeLimit(limit)
            : CachePolicy.defaultLimit;

    /// <summary>A desktop notification for every song that starts. On by default.</summary>
    public bool Notify { get; private set; } = settings.Get(NotifyKey, fallback: true);

    /// <summary>Closing the window keeps the player running in the system tray. Off by default.</summary>
    public bool CloseToTray { get; private set; } = settings.Get(TrayKey, fallback: false);

    public void SaveAutoPlay(bool on) => settings.Set(AutoPlayKey, AutoPlay = on);

    public void SaveNormalize(bool on) => settings.Set(NormalizeKey, Normalize = on);

    public void SaveNotify(bool on) => settings.Set(NotifyKey, Notify = on);

    public void SaveCloseToTray(bool on) => settings.Set(TrayKey, CloseToTray = on);

    public void SaveCacheLimit(int limit)
    {
        CacheLimit = CachePolicy.normalizeLimit(limit);
        settings.Set(CacheKey, CacheLimit.ToString(CultureInfo.InvariantCulture));
    }

    public void SaveSpeed(double speed)
    {
        Speed = PlaybackSpeed.normalize(speed);
        settings.Set(SpeedKey, Speed.ToString("0.##", CultureInfo.InvariantCulture));
    }
}
