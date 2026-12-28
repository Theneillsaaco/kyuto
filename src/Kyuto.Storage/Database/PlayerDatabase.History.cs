using Kyuto.Core.Domain;

namespace Kyuto.Storage.Database;

// The listening history. PlayerDatabase is partial so this lives next to the feature and shares its connection and lock.
public sealed partial class PlayerDatabase
{
    /// <summary>The newest listens first.</summary>
    public IReadOnlyList<HistoryEntry> GetHistory(int limit)
    {
        lock (_gate)
            return Query(
                r => new HistoryEntry(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3),
                    r.GetDouble(4), r.GetDouble(5), r.GetString(6)),
                """
                SELECT started_at, artist, title, album, duration, listened, track_id
                FROM history ORDER BY started_at DESC, id DESC LIMIT $n
                """,
                ("$n", limit));
    }

    /// <summary>Puts cleared entries back (newest first, as <see cref="GetHistory"/> gives them): all of them or none.</summary>
    public void RestoreHistory(IReadOnlyList<HistoryEntry> entries)
    {
        lock (_gate)
        {
            using var tx = _db.BeginTransaction();

            foreach (var e in entries.Reverse()) // oldest first, so the ids keep their order
                InsertHistory(e.StartedAt, e.Artist, e.Title, e.Album, e.Duration, e.Listened, e.TrackId);

            tx.Commit();
        }
    }

    public void AddHistory(Listen listen, double listenedSeconds, string trackId)
    {
        lock (_gate)
            InsertHistory(listen.StartedAt, listen.Artist, listen.Title, listen.Album, listen.DurationSeconds, listenedSeconds, trackId);
    }

    private void InsertHistory(long startedAt, string artist, string title, string album, double duration, double listened, string trackId) =>
        Run("""
            INSERT INTO history (started_at, artist, title, album, duration, listened, track_id)
            VALUES ($at, $artist, $title, $album, $duration, $listened, $id)
            """,
            ("$at", startedAt), ("$artist", artist), ("$title", title), ("$album", album),
            ("$duration", duration), ("$listened", listened), ("$id", trackId));

    public void ClearHistory()
    {
        lock (_gate)
            Run("DELETE FROM history");
    }
}
