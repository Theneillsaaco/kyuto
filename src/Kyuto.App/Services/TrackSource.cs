using Kyuto.Core.Domain;

namespace Kyuto.App.Services;

/// <summary>What the id of a track is, and what mpv or a browser opens for it.</summary>
internal static class TrackSource
{
    /// <summary>A link or an absolute path plays directly; anything else is a YouTube Music id.</summary>
    public static bool IsDirect(string id) =>
        id.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || id.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
        || id.StartsWith('/');

    /// <summary>A YouTube id: eleven characters that are not a short path.</summary>
    public static bool IsVideoId(string id) => id.Length == 11 && !IsDirect(id);

    public static string WatchUrl(string id) => "https://music.youtube.com/watch?v=" + id;

    public static string SourceOf(Track t) => IsDirect(t.Id) ? t.Id : WatchUrl(t.Id);
}
