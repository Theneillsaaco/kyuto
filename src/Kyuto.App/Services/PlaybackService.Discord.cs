using Kyuto.Core;
using Kyuto.Core.Discord;
using Kyuto.Core.Domain;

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

    private void PublishPresence()
    {
        if (_discord is not { } discord)
            return;

        discord.Show(_discordPrefs.Enabled ? BuildPresence() : null);
    }

    /// <summary>The card for what plays now, null when there is nothing to show (nothing loaded, or paused and not asked to keep it).</summary>
    private PresenceActivity? BuildPresence()
    {
        if (!IsLoaded || CurrentTrack is not { } track)
            return null;

        // A link or a file has no title worth showing (it would be the address or the path) and nothing to open.
        var direct = TrackSource.IsDirect(track.Id);
        var duration = Duration > 0 ? Duration : track.DurationSeconds;
        var shown = direct
            ? new Track(track.Id, "", "", [], "", duration, "", track.Kind)
            : new Track(track.Id, track.Title, track.Artist, track.Artists, track.Album, duration, track.ArtUrl, track.Kind);

        var input = new PresenceInput(
            shown,
            direct ? "" : "https://music.youtube.com/watch?v=" + track.Id,
            Tr.T("discord.button"),
            !Paused,
            Position,
            Clock.UnixNow());

        var card = Presence.build(_discordPrefs.Options, input);
        return card.IsSome ? card.Value : null;
    }
}
