using System.Text.Json;
using Kyuto.Core.Domain;
using static Kyuto.Providers.JsonRead;

namespace Kyuto.Providers.YoutubeMusic;

/// <summary>Turns the sidecar's JSON objects into domain types.</summary>
internal static class TrackMapper
{
    public static Track ToTrack(JsonElement e)
    {
        var artist = Text(e, "artist");
        var artists = Strings(e, "artists");

        return new Track(
            Text(e, "id"),
            Text(e, "title"),
            artist,
            artists.Length > 0 ? artists : artist.Length > 0 ? [artist] : [],
            Text(e, "album"),
            Number(e, "seconds"),
            Text(e, "art"),
            Text(e, "kind") == "video" ? TrackKind.Video : TrackKind.Song);
    }
}
