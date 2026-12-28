using Kyuto.Core;
using Kyuto.Core.Discord;

namespace Kyuto.App.Services;

// What is told to Discord (Rich Presence). What the card says, and which parts of it, is decided by Presence in
// Kyuto.Core; DiscordPresenceService does the talking. PlaybackService is partial so this lives next to the feature
// and shares its state.
internal sealed partial class PlaybackService
{
    private readonly DiscordPresenceService? _discord;
    private readonly DiscordPrefs _discordPrefs;

    /// <summary>Settings changed (on or off, a part of the card): tell Discord now, not at the next poll.</summary>
    public void RefreshPresence() => PublishPresence();

    private void PublishPresence() => _discord?.Show(_discordPrefs.Enabled ? BuildPresence() : null);

    /// <summary>The card for what plays now, null when there is nothing to show (nothing loaded, or paused and not asked to keep it).</summary>
    private PresenceActivity? BuildPresence()
    {
        if (!IsLoaded || CurrentTrack is not { } track)
            return null;

        var direct = TrackSource.IsDirect(track.Id); // a link or a file: nothing to open
        var input = new PresenceInput(
            Presence.shown(direct, Duration > 0 ? Duration : track.DurationSeconds, track),
            direct ? "" : TrackSource.WatchUrl(track.Id),
            Tr.T("discord.button"),
            !Paused,
            Position,
            Clock.UnixNow());

        return Presence.build(_discordPrefs.Options, input) is { IsSome: true } card ? card.Value : null;
    }
}
