using System.Text.Json;
using Kyuto.Core.Contracts;
using Kyuto.Core.Domain;
using Kyuto.Core.Localization;
using static Kyuto.Providers.YoutubeMusic.TrackMapper;

namespace Kyuto.Providers.YoutubeMusic;

// The browsing half of the provider (home, album, artist, typed search...). YtSidecarProvider is partial so this
// lives next to the feature and shares its process and its saved cookie.
public partial class YtSidecarProvider : IBrowseProvider
{
    /// <summary>Home shelves: personalized when a session is saved, generic otherwise (or when Google rejects it).</summary>
    public async Task<Shelf[]> Home()
    {
        bool signed;
        lock (_gate) signed = _cookie is not null;

        JsonElement result;
        try
        {
            result = await CallAsync("home", new { limit = 4 }, SidecarProtocol.ResolveTimeout, signedIn: signed);
        }
        catch (AuthExpiredException) when (signed)
        {
            result = await CallAsync("home", new { limit = 4, anonymous = true }, SidecarProtocol.ResolveTimeout);
        }

        return
        [
            .. result.EnumerateArray()
                .Select(s => new Shelf(Text(s, "title"), ReadTracks(s.GetProperty("items")), ReadEntities(s.GetProperty("items"))))
                .Where(s => s.Tracks.Length + s.Entities.Length > 0)
        ];
    }

    public async Task<TrackCollection> Album(string id) =>
        ToCollection(await CallAsync("album", new { id }, SidecarProtocol.ResolveTimeout));

    public async Task<TrackCollection> Collection(string id) =>
        ToCollection(await CallAsync("collection", new { id }, SidecarProtocol.ResolveTimeout));

    public async Task<ArtistPage> Artist(string id)
    {
        var r = await CallAsync("artist", new { id }, SidecarProtocol.ResolveTimeout);

        return new ArtistPage(
            Text(r, "id"),
            Text(r, "name"),
            Text(r, "description"),
            Text(r, "art"),
            Text(r, "songsId"),
            [.. r.GetProperty("songs").EnumerateArray().Select(ToTrack)],
            ReadEntities(r.GetProperty("albums")),
            ReadEntities(r.GetProperty("singles")),
            ReadEntities(r.GetProperty("related")),
            Text(r, "channelId"),
            r.TryGetProperty("subscribed", out var subscribed) && subscribed.ValueKind == JsonValueKind.True,
            [.. r.GetProperty("videos").EnumerateArray().Select(ToTrack)],
            Text(r, "videosId"),
            r.GetProperty("plays").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? ""),
            Text(r, "monthly"),
            ToReleases(r, "moreAlbums"),
            ToReleases(r, "moreSingles"));
    }

    public async Task<Entity[]> ArtistReleases(ReleasesLink link) =>
        ReadEntities(await CallAsync("artist_releases", new { id = link.Id, @params = link.Parameters },
            SidecarProtocol.ResolveTimeout));

    private static ReleasesLink? ToReleases(JsonElement r, string name) =>
        r.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Object
            ? new ReleasesLink(Text(v, "id"), Text(v, "params"))
            : null;

    public async Task<SearchHits> SearchTyped(string query, string filter)
    {
        var r = await CallAsync("search_typed", new { query, filter, limit = 30 });
        var first = r.GetArrayLength() > 0 ? r[0] : default;
        var topEntity = first.ValueKind == JsonValueKind.Object && !first.TryGetProperty("track", out _);
        return new SearchHits(ReadTracks(r), ReadEntities(r), topEntity);
    }

    /// <summary>The songs that follow a track in its radio (what autoplay adds when the queue ends).</summary>
    public async Task<Track[]> Radio(string id)
    {
        var r = await CallAsync("radio", new { id, limit = 25 }, SidecarProtocol.ResolveTimeout);
        return [.. r.EnumerateArray().Select(ToTrack)];
    }

    public async Task<string[]> Suggestions(string query)
    {
        var r = await CallAsync("search_suggestions", new { query });
        return [.. r.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!)];
    }

    /// <summary>Views and likes of a track; 0 for what YouTube does not say.</summary>
    public async Task<TrackStats> Stats(string id)
    {
        var r = await CallAsync("stats", new { id }, SidecarProtocol.ResolveTimeout);
        return new TrackStats(Count(r, "views"), Count(r, "likes"));
    }

    private static long Count(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : 0;

    public async Task<TrackLinks> Links(string trackId)
    {
        var r = await CallAsync("track_links", new { id = trackId });
        return new TrackLinks(Text(r, "artistId"), Text(r, "artistName"), Text(r, "albumId"), Text(r, "albumName"));
    }

    private static TrackCollection ToCollection(JsonElement r) =>
        new(
            Text(r, "id"),
            Text(r, "title"),
            Text(r, "subtitle"),
            Text(r, "art"),
            Text(r, "artistId"),
            [.. r.GetProperty("tracks").EnumerateArray().Select(ToTrack)]);

    /// <summary>The tracks of a mixed list ({"type":"track","track":{...}} entries).</summary>
    private static Track[] ReadTracks(JsonElement list) =>
        [.. list.EnumerateArray().Where(i => i.TryGetProperty("track", out _)).Select(i => ToTrack(i.GetProperty("track")))];

    private static Entity[] ReadEntities(JsonElement list) =>
        [.. list.EnumerateArray().Select(ToEntity).OfType<Entity>()];

    /// <summary>Null for a track entry or a kind the player has no page for.</summary>
    private static Entity? ToEntity(JsonElement e)
    {
        if (e.TryGetProperty("track", out _))
            return null;

        EntityKind kind;
        switch (Text(e, "type"))
        {
            case "album": kind = EntityKind.Album; break;
            case "artist": kind = EntityKind.Artist; break;
            case "playlist": kind = EntityKind.Playlist; break;
            default: return null;
        }

        var id = Text(e, "id");
        if (id.Length == 0)
            return null;

        var extra = Text(e, "monthly") is { Length: > 0 } monthly ? I18n.tf("artist.monthly", [monthly])
            : Text(e, "subscribers") is { Length: > 0 } subs ? I18n.tf("entity.subscribers", [subs])
            : JsonRead.Number(e, "count") is var count and > 0 ? I18n.tf("playlist.songs.many", [(int)count])
            : "";
        var subtitle = Text(e, "subtitle");
        if (extra.Length > 0)
            subtitle = subtitle.Length > 0 ? subtitle + " · " + extra : extra;

        var title = Text(e, "title");
        return new Entity(kind, id, title.Length > 0 ? title : I18n.t("entity.untitled"), subtitle, Text(e, "art"));
    }
}
