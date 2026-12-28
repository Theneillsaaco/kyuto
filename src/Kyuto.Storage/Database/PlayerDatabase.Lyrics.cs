using Kyuto.Core;

namespace Kyuto.Storage.Database;

// The lyrics cache. PlayerDatabase is partial so this lives next to the feature and shares its connection and lock.
public sealed partial class PlayerDatabase
{
    public CachedLyrics? GetLyrics(string trackId)
    {
        lock (_gate)
            return Query(r => new CachedLyrics(r.GetString(0), r.GetString(1), r.GetString(2), r.GetInt64(3)),
                "SELECT kind, source, body, fetched_at FROM lyrics_cache WHERE track_id = $id", ("$id", trackId)).FirstOrDefault();
    }

    /// <summary>Saves (or replaces) the lyrics of a track, stamped with the current time.</summary>
    public void SaveLyrics(string trackId, string kind, string source, string body)
    {
        lock (_gate)
            Run("""
                INSERT INTO lyrics_cache (track_id, kind, source, body, fetched_at)
                VALUES ($id, $kind, $source, $body, $at)
                ON CONFLICT(track_id) DO UPDATE SET kind = $kind, source = $source, body = $body, fetched_at = $at
                """,
                ("$id", trackId), ("$kind", kind), ("$source", source), ("$body", body),
                ("$at", Clock.UnixNow()));
    }
}