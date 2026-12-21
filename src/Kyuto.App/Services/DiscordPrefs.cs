using Kyuto.Core.Discord;

namespace Kyuto.App.Services;

/// <summary>
/// The Discord Rich Presence settings: whether it is on, which parts of the card it shows and the Application ID of
/// the Discord app that owns the card. Read once at start and written through to the settings table.
/// </summary>
internal sealed class DiscordPrefs
{
    /// <summary>
    /// The Application ID of Kyuto's app in the Discord developer portal (discord.com/developers/applications).
    /// Leave it empty to use KYUTO_DISCORD_CLIENT_ID or the one pasted in settings instead.
    /// </summary>
    private const string DefaultClientId = "1584399657037992029";

    private const string EnvName = "KYUTO_DISCORD_CLIENT_ID";
    private const string EnabledKey = "discord.enabled";
    private const string ClientIdKey = "discord.clientId";

    private readonly SafeSettings _settings;

    public DiscordPrefs(SafeSettings settings)
    {
        _settings = settings;
        Enabled = settings.Get(EnabledKey) != "0";

        var defaults = Presence.defaults;
        Options = new PresenceOptions(
            On("title", defaults.ShowTitle),
            On("artist", defaults.ShowArtist),
            On("album", defaults.ShowAlbum),
            On("cover", defaults.ShowCover),
            On("progress", defaults.ShowProgress),
            On("button", defaults.ShowButton),
            On("paused", defaults.KeepWhenPaused));

        ClientId = Resolve();
    }

    /// <summary>Show what plays on Discord. On by default (it still needs an Application ID and a running Discord).</summary>
    public bool Enabled { get; private set; }

    /// <summary>What the card shows.</summary>
    public PresenceOptions Options { get; private set; }

    /// <summary>The Application ID in use, "" when there is none.</summary>
    public string ClientId { get; private set; }

    public void SaveEnabled(bool on)
    {
        Enabled = on;
        _settings.Set(EnabledKey, on ? "1" : "0");
    }

    /// <summary>One of: title, artist, album, cover, progress, button, paused. Anything else is ignored.</summary>
    public void SaveOption(string name, bool on)
    {
        if (KeyOf(name) is not { } key)
            return;

        var o = Options;
        Options = name switch
        {
            "title" => new PresenceOptions(on, o.ShowArtist, o.ShowAlbum, o.ShowCover, o.ShowProgress, o.ShowButton, o.KeepWhenPaused),
            "artist" => new PresenceOptions(o.ShowTitle, on, o.ShowAlbum, o.ShowCover, o.ShowProgress, o.ShowButton, o.KeepWhenPaused),
            "album" => new PresenceOptions(o.ShowTitle, o.ShowArtist, on, o.ShowCover, o.ShowProgress, o.ShowButton, o.KeepWhenPaused),
            "cover" => new PresenceOptions(o.ShowTitle, o.ShowArtist, o.ShowAlbum, on, o.ShowProgress, o.ShowButton, o.KeepWhenPaused),
            "progress" => new PresenceOptions(o.ShowTitle, o.ShowArtist, o.ShowAlbum, o.ShowCover, on, o.ShowButton, o.KeepWhenPaused),
            "button" => new PresenceOptions(o.ShowTitle, o.ShowArtist, o.ShowAlbum, o.ShowCover, o.ShowProgress, on, o.KeepWhenPaused),
            _ => new PresenceOptions(o.ShowTitle, o.ShowArtist, o.ShowAlbum, o.ShowCover, o.ShowProgress, o.ShowButton, on)
        };

        _settings.Set(key, on ? "1" : "0");
    }

    /// <summary>Keeps an Application ID pasted in settings. False (nothing saved) when it does not look like one.</summary>
    public bool SaveClientId(string id)
    {
        var value = id.Trim();
        if (!IsValid(value))
            return false;

        _settings.Set(ClientIdKey, value);
        ClientId = Resolve();
        return true;
    }

    /// <summary>A Discord Application ID is a snowflake: 17 to 20 digits.</summary>
    public static bool IsValid(string? id) => id is { Length: >= 17 and <= 20 } && id.All(char.IsAsciiDigit);

    private static string? KeyOf(string name) => name switch
    {
        "title" or "artist" or "album" or "cover" or "progress" or "button" or "paused" => "discord." + name,
        _ => null
    };

    private bool On(string name, bool fallback) => _settings.Get("discord." + name) switch
    {
        "1" => true,
        "0" => false,
        _ => fallback
    };

    /// <summary>The environment first (so a packager can set it), then what was pasted in settings, then the built-in one.</summary>
    private string Resolve()
    {
        foreach (var candidate in new[] { Environment.GetEnvironmentVariable(EnvName), _settings.Get(ClientIdKey), DefaultClientId })
            if (candidate?.Trim() is { } id && IsValid(id))
                return id;

        return "";
    }
}
