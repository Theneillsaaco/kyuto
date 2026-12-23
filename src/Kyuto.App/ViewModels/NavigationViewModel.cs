using System.Text.Json;
using Kyuto.App.Models;
using Kyuto.App.Services;
using Kyuto.App.ViewModels.Base;
using Kyuto.Core;
using Kyuto.Core.Contracts;
using Kyuto.Core.Domain;

namespace Kyuto.App.ViewModels;

internal union PageData(Shelf[], TrackCollection, ArtistPage);

/// <summary>
/// Where the user is: one of the three root sections (home, search, library) and, on top of it, a stack of
/// detail pages (album, playlist or mix, artist) with back. The app opens on Home. Instantiated once from
/// Main.qml as <c>NavigationViewModel { id: navVm }</c>. Pages load on the thread pool and are kept in memory
/// for a few minutes, so going back is instant; <see cref="Poll"/> applies what arrived, on the Qt thread.
/// Method names avoid Set/Reset: the bridge reads those as property setters.
/// </summary>
public class NavigationViewModel : ViewModelBase
{
    private readonly record struct Entry(string Page, string Id);

    private const long Ttl = 300;      // seconds a detail page stays fresh
    private const long HomeTtl = 120;
    private const int MaxCached = 40;

    private readonly BackgroundWork _work = new();
    private readonly List<Entry> _stack = [new("home", "")];
    private readonly Dictionary<string, (long At, PageData Value)> _cache = [];
    private readonly Dictionary<string, TrackLinks> _links = [];
    private Shelf[] _homeShelves = [];
    private IReadOnlyList<Track> _collection = [];
    private IReadOnlyList<Track> _artistSongs = [];
    private IReadOnlyList<Track> _artistVideos = [];
    private ArtistPage? _artist;
    private string _collectionArtistId = "";
    private string _artistChannelId = "";

    public NavigationViewModel()
    {
        AppServices.EnsureStarted();
        Show(); // starts on Home
    }

    /// <summary>The root section ("home", "search" or "library") the current page belongs to.</summary>
    public string Section { get; private set => Set(ref field, value); } = "home";
    /// <summary>What is on screen: home, search, library, album, collection (playlist or mix) or artist.</summary>
    public string Page { get; private set => Set(ref field, value); } = "home";
    public bool CanBack { get; private set => Set(ref field, value); }
    public string Title { get; private set => Set(ref field, value); } = "";
    /// <summary>Loading note or error of the page, "" when there is nothing to say.</summary>
    public string Status { get; private set => Set(ref field, value); } = "";
    public bool Failed { get; private set => Set(ref field, value); }
    /// <summary>Something is loading in the background, so the UI timer keeps polling.</summary>
    public bool Working { get; private set => Set(ref field, value); }
    /// <summary>A short message for the snackbar ("" when there is none).</summary>
    public string Message { get; private set => Set(ref field, value); } = "";

    // Home: a JSON array of shelves, [{title, items:[{kind, id, index, title, subtitle, art}]}]. QML parses it
    // for its rows of cards (a list inside a list does not go through the bridge as a model).
    public string HomeJson { get; private set => Set(ref field, value); } = "[]";

    // Album, playlist or mix.
    public TrackListModel Collection { get; } = new();
    public string CollectionTitle { get; private set => Set(ref field, value); } = "";
    public string CollectionSubtitle { get; private set => Set(ref field, value); } = "";
    public string CollectionArt { get; private set => Set(ref field, value); } = "";
    public int CollectionCount { get; private set => Set(ref field, value); }
    public bool CanOpenCollectionArtist { get; private set => Set(ref field, value); }

    // Artist.
    public string ArtistName { get; private set => Set(ref field, value); } = "";
    public string ArtistDescription { get; private set => Set(ref field, value); } = "";
    public string ArtistArt { get; private set => Set(ref field, value); } = "";
    public TrackListModel ArtistSongs { get; } = new();
    public string ArtistMonthly { get; private set => Set(ref field, value); } = "";
    public EntityListModel ArtistVideos { get; } = new();
    public bool MoreArtistSongs { get; private set => Set(ref field, value); }
    public bool MoreArtistVideos { get; private set => Set(ref field, value); }
    public bool MoreArtistAlbums { get; private set => Set(ref field, value); }
    public bool MoreArtistSingles { get; private set => Set(ref field, value); }
    /// <summary>The full list was asked for: that shelf shows as a grid.</summary>
    public bool AllArtistAlbums { get; private set => Set(ref field, value); }
    public bool AllArtistSingles { get; private set => Set(ref field, value); }
    public EntityListModel ArtistAlbums { get; } = new();
    public EntityListModel ArtistSingles { get; } = new();
    public EntityListModel ArtistRelated { get; } = new();
    /// <summary>The account follows the artist on screen.</summary>
    public bool ArtistSubscribed { get; private set => Set(ref field, value); }
    /// <summary>A session is open and the artist has a channel: the Follow button shows.</summary>
    public bool CanFollowArtist { get; private set => Set(ref field, value); }

    // ---- going places ----

    public void GoRoot(string section)
    {
        if (section is not ("home" or "search" or "library" or "history"))
            return;

        _stack.Clear();
        _stack.Add(new Entry(section, ""));
        Show();
    }

    public void GoBack()
    {
        if (_stack.Count <= 1)
            return;

        _stack.RemoveAt(_stack.Count - 1);
        Show();
    }

    /// <summary>Opens an album, artist or playlist (kind as the entity rows name it).</summary>
    public void OpenEntity(string kind, string id)
    {
        var page = kind switch { "album" => "album", "artist" => "artist", "playlist" => "collection", _ => "" };
        if (page.Length == 0 || id.Length == 0)
            return;

        if (_stack[^1] == new Entry(page, id))
            return;

        _stack.Add(new Entry(page, id));
        Show();
    }

    public void OpenTrackArtist(string videoId) => ResolveLink(videoId, artist: true);

    public void OpenTrackAlbum(string videoId) => ResolveLink(videoId, artist: false);

    public void OpenCollectionArtist() => OpenEntity("artist", _collectionArtistId);

    /// <summary>Follows or unfollows the artist on screen.</summary>
    public void ToggleFollowArtist()
    {
        if (AppServices.Account is not { } account || _artistChannelId.Length == 0 || _stack[^1].Page != "artist")
            return;

        var channel = _artistChannelId;
        var entry = _stack[^1];
        var follow = !ArtistSubscribed;
        ArtistSubscribed = follow; // at once; put back if YouTube refuses

        _work.Run(Task.Run(() => account.FollowAsync(channel, follow)),
            _ => _cache.Remove("artist:" + entry.Id), // the cached page has the old state
            error =>
            {
                if (_stack[^1] == entry)
                    ArtistSubscribed = !follow;

                Message = Tr.F("nav.followFailed", error.Message);
            });

        Working = true;
    }

    /// <summary>Asks again for the page on screen (after an error).</summary>
    public void Retry()
    {
        var entry = _stack[^1];
        _cache.Remove(entry.Page + ":" + entry.Id);
        Show();
    }

    public void DismissMessage() => Message = "";

    /// <summary>Shows a short note in the snackbar.</summary>
    public void Notify(string text) => Message = text;
    
    /// <summary>"page:id" of what is on screen; the pages use it to remember their scroll.</summary>
    public string PageKey { get; private set => Set(ref field, value); } = "home:";


    // ---- playing from the pages ----

    /// <summary>Plays a song of a Home shelf: the queue becomes the songs of that shelf, starting there.</summary>
    public void PlayHomeTrack(int shelf, int index)
    {
        if (shelf >= 0 && shelf < _homeShelves.Length)
            AppServices.Playback.PlayFrom(_homeShelves[shelf].Tracks, index);
    }

    public void AddHomeTrack(int shelf, int index)
    {
        if (shelf >= 0 && shelf < _homeShelves.Length)
            AppServices.Playback.AddFrom(_homeShelves[shelf].Tracks, index);
    }

    public void PlayNextHomeTrack(int shelf, int index)
    {
        if (shelf >= 0 && shelf < _homeShelves.Length)
            AppServices.Playback.PlayNextFrom(_homeShelves[shelf].Tracks, index);
    }

    public void PlayCollection(bool shuffle) => AppServices.Playback.PlayList(_collection, shuffle);

    public void PlayCollectionItem(int index) => AppServices.Playback.PlayFrom(_collection, index);

    public void AddCollectionItem(int index) => AppServices.Playback.AddFrom(_collection, index);

    public void PlayNextCollectionItem(int index) => AppServices.Playback.PlayNextFrom(_collection, index);

    /// <summary>The ticked rows (JSON array of indexes) go to the end of the queue.</summary>
    public void AddSelectedOfCollection(string indexes) => AppServices.Playback.AddMany(Selection.Pick(_collection, indexes), next: false);

    /// <summary>The ticked rows play right after the current song.</summary>
    public void PlayNextSelectedOfCollection(string indexes) => AppServices.Playback.AddMany(Selection.Pick(_collection, indexes), next: true);

    /// <summary>Hands the ticked rows to the playlist picker.</summary>
    public void StageSelectedOfCollection(string indexes) => AppServices.Staged = Selection.Pick(_collection, indexes);

    /// <summary>The ticked rows (JSON array of indexes) go to the end of the queue.</summary>
    public void AddSelectedOfArtist(string indexes) => AppServices.Playback.AddMany(Selection.Pick(_artistSongs, indexes), next: false);

    /// <summary>The ticked rows play right after the current song.</summary>
    public void PlayNextSelectedOfArtist(string indexes) => AppServices.Playback.AddMany(Selection.Pick(_artistSongs, indexes), next: true);

    /// <summary>Hands the ticked rows to the playlist picker.</summary>
    public void StageSelectedOfArtist(string indexes) => AppServices.Staged = Selection.Pick(_artistSongs, indexes);


    public void PlayArtist(bool shuffle) => AppServices.Playback.PlayList(_artistSongs, shuffle);

    public void PlayArtistSong(int index) => AppServices.Playback.PlayFrom(_artistSongs, index);

    public void AddArtistSong(int index) => AppServices.Playback.AddFrom(_artistSongs, index);

    public void PlayNextArtistSong(int index) => AppServices.Playback.PlayNextFrom(_artistSongs, index);

    public void PlayArtistVideo(int index) => AppServices.Playback.PlayFrom(_artistVideos, index);

    public void AddArtistVideo(int index) => AppServices.Playback.AddFrom(_artistVideos, index);

    public void PlayNextArtistVideo(int index) => AppServices.Playback.PlayNextFrom(_artistVideos, index);

    // ---- "show all" on the artist page ----

    public void OpenArtistSongs() => OpenEntity("playlist", _artist?.SongsId ?? "");

    public void OpenArtistVideos() => OpenEntity("playlist", _artist?.VideosId ?? "");

    public void ShowAllArtistAlbums() => LoadReleases(_artist?.MoreAlbums, singles: false);

    public void ShowAllArtistSingles() => LoadReleases(_artist?.MoreSingles, singles: true);

    private void LoadReleases(ReleasesLink? link, bool singles)
    {
        if (link is null || AppServices.Provider is not { } provider)
            return;

        var entry = _stack[^1];

        _work.Run(Task.Run(() => provider.ArtistReleases(link)),
            releases =>
            {
                if (_stack[^1] != entry || releases.Length == 0)
                    return;

                var rows = releases.Select(Rows.FromEntity);
                if (singles)
                {
                    ArtistSingles.Replace(rows);
                    AllArtistSingles = true;
                    MoreArtistSingles = false;
                }
                else
                {
                    ArtistAlbums.Replace(rows);
                    AllArtistAlbums = true;
                    MoreArtistAlbums = false;
                }
            },
            error => Message = Tr.F("status.error", error.Message));

        Working = true;
    }

    /// <summary>The song and its radio become the queue.</summary>
    public void StartRadio(string videoId)
    {
        if (videoId.Length != 11 || TrackSource.IsDirect(videoId) || AppServices.Provider is not { } provider)
            return;

        Message = Tr.T("radio.starting");

        _work.Run(Task.Run(async () =>
            {
                var seed = await provider.GetTrack(videoId);
                var more = await provider.Radio(videoId);
                Track[] all = [seed, .. more];
                return all;
            }),
            tracks => AppServices.Playback.PlayFrom(tracks, 0),
            error => Message = Tr.F("status.error", error.Message));

        Working = true;
    }
    
    /// <summary>Applies finished background work. QML calls it from a Timer while something loads.</summary>
    public void Poll()
    {
        _work.Drain();
        Working = _work.Busy;
    }

    // ---- loading ----

    private void Show()
    {
        var entry = _stack[^1];
        Section = _stack[0].Page;
        Page = entry.Page;
        PageKey = entry.Page + ":" + entry.Id;
        CanBack = _stack.Count > 1;
        Title = "";
        Status = "";
        Failed = false;

        if (entry.Page is "home" or "album" or "collection" or "artist")
            Load(entry);
    }

    private void Load(Entry entry)
    {
        var key = entry.Page + ":" + entry.Id;

        if (TryCached(key, entry.Page == "home" ? HomeTtl : Ttl, out var cached))
        {
            Apply(cached);
            return;
        }

        if (AppServices.Provider is not { } provider)
        {
            Status = Tr.T("nav.unavailable");
            Failed = true;
            return;
        }

        if (entry.Page is "album" or "collection")
            ApplyCollection(new TrackCollection("", "", "", "", "", []));
        else if (entry.Page == "artist")
            ApplyArtist(new ArtistPage("", "", "", "", "", [], [], [], [], "", false,
                [], "", new Dictionary<string, string>(), "", null, null));

        Status = Tr.T("status.loading");

        switch (entry.Page)
        {
            case "home": Fetch(entry, key, async () => await provider.Home()); break;
            case "album": Fetch(entry, key, async () => await provider.Album(entry.Id)); break;
            case "collection": Fetch(entry, key, async () => await provider.Collection(entry.Id)); break;
            case "artist": Fetch(entry, key, async () => await provider.Artist(entry.Id)); break;
        }
    }

    private void Fetch(Entry entry, string key, Func<Task<PageData>> call)
    {
        _work.Run(Task.Run(call),
            value =>
            {
                if (_cache.Count >= MaxCached)
                    _cache.Clear();

                _cache[key] = (Now(), value);

                if (_stack[^1] == entry)
                    Apply(value);
            },
            error =>
            {
                if (_stack[^1] != entry)
                    return;

                Status = error is AuthExpiredException
                    ? Tr.T("auth.reimport")
                    : Tr.F("status.error", error.Message);
                Failed = true;
            });

        Working = true;
    }

    private void Apply(PageData value)
    {
        Status = "";
        Failed = false;

        switch (value)
        {
            case Shelf[] shelves: ApplyHome(shelves); break;
            case TrackCollection collection: ApplyCollection(collection); break;
            case ArtistPage artist: ApplyArtist(artist); break;
        }
    }

    private void ApplyHome(Shelf[] shelves)
    {
        _homeShelves = shelves;

        var json = shelves.Select(shelf => new
        {
            title = shelf.Title,
            // A shelf of songs only (Quick picks) is a grid of rows; the rest are strips of cards.
            layout = shelf.Entities.Length == 0 && shelf.Tracks.Length >= 4 ? "grid" : "cards",
            items = shelf.Tracks
                .Select((t, i) => new { kind = "track", id = t.Id, index = i, title = t.Title, subtitle = t.Artist, art = t.ArtUrl })
                .Concat(shelf.Entities.Select(e => new { kind = KindName(e.Kind), id = e.Id, index = -1, title = e.Title, subtitle = e.Subtitle, art = e.ArtUrl }))
                .ToArray()
        }).ToArray();

        HomeJson = JsonSerializer.Serialize(json);
        Title = Tr.T("nav.home");
        Status = json.Length == 0 ? Tr.T("nav.noRecs") : "";
    }

    private static string KindName(EntityKind kind) =>
        kind switch { EntityKind.Artist => "artist", EntityKind.Playlist => "playlist", _ => "album" };

    private void ApplyCollection(TrackCollection collection)
    {
        _collection = collection.Tracks;
        _collectionArtistId = collection.ArtistId;
        Collection.Replace(collection.Tracks.Select(Rows.FromTrack));
        CollectionTitle = collection.Title;
        CollectionSubtitle = collection.Subtitle;
        CollectionArt = collection.ArtUrl;
        CollectionCount = collection.Tracks.Length;
        CanOpenCollectionArtist = collection.ArtistId.Length > 0;
        Title = collection.Title;

        if (collection.Title.Length > 0 && collection.Tracks.Length == 0)
            Status = Tr.T("list.empty");
    }

    private void ApplyArtist(ArtistPage artist)
    {
        _artistSongs = artist.Songs;
        ArtistName = artist.Name;
        ArtistDescription = artist.Description;
        ArtistArt = artist.ArtUrl;
        _artist = artist;
        _artistVideos = artist.Videos;
        ArtistMonthly = artist.MonthlyAudience.Length > 0 ? Tr.F("artist.monthly", artist.MonthlyAudience) : "";
        ArtistSongs.Replace(artist.Songs.Take(8).Select(t =>
        {
            var row = Rows.FromTrack(t);
            if (artist.Plays.TryGetValue(t.Id, out var plays))
                row.Artist += " · " + Tr.F("artist.plays", plays);
            return row;
        }));
        ArtistVideos.Replace(artist.Videos.Select(t => Rows.FromVideo(t,
            artist.Plays.TryGetValue(t.Id, out var views) ? Tr.F("stats.views", views) : "")));
        MoreArtistSongs = artist.SongsId.Length > 0;
        MoreArtistVideos = artist.VideosId.Length > 0;
        MoreArtistAlbums = artist.MoreAlbums is not null;
        MoreArtistSingles = artist.MoreSingles is not null;
        AllArtistAlbums = false;
        AllArtistSingles = false;
        ArtistAlbums.Replace(artist.Albums.Select(Rows.FromEntity));
        ArtistSingles.Replace(artist.Singles.Select(Rows.FromEntity));
        ArtistRelated.Replace(artist.Related.Select(Rows.FromEntity));
        _artistChannelId = artist.ChannelId;
        ArtistSubscribed = artist.Subscribed;
        CanFollowArtist = artist.ChannelId.Length > 0 && AppServices.Account?.SignedIn == true;
        Title = artist.Name;
    }

    /// <summary>A name in a list opens its page: first the ids behind the track are looked up.</summary>
    private void ResolveLink(string videoId, bool artist)
    {
        if (videoId.Length == 0 || TrackSource.IsDirect(videoId) || AppServices.Provider is not { } provider)
            return;

        if (_links.TryGetValue(videoId, out var known))
        {
            OpenLink(known, artist);
            return;
        }

        _work.Run(Task.Run(() => provider.Links(videoId)),
            links =>
            {
                _links[videoId] = links;
                OpenLink(links, artist);
            },
            error => Message = Tr.F("nav.openFailed", error.Message));

        Working = true;
    }

    private void OpenLink(TrackLinks links, bool artist)
    {
        var id = artist ? links.ArtistId : links.AlbumId;

        if (id.Length == 0)
            Message = Tr.T(artist ? "nav.noArtist" : "nav.noAlbum");
        else
            OpenEntity(artist ? "artist" : "album", id);
    }

    private bool TryCached(string key, long ttl, out PageData value)
    {
        if (_cache.TryGetValue(key, out var hit) && Now() - hit.At < ttl)
        {
            value = hit.Value;
            return true;
        }

        value = default!;
        return false;
    }

    private static long Now() => Clock.UnixNow();
}
