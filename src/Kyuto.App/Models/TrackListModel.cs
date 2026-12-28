using Kyuto.App.Services;
using Kyuto.Core.Domain;

namespace Kyuto.App.Models;

/// <summary>
/// A list of songs and what can be done with it, so every page plays, queues and selects the same way and QML asks the
/// list itself (<c>vm.results.play(index)</c>). Playing a song makes the whole list the queue. Lists whose rows are
/// not songs to play (the playlists of the library, the queue) are only filled with <c>Replace</c>.
/// </summary>
public class TrackListModel : RowListModel<TrackRow>
{
    private IReadOnlyList<Track> _tracks = [];

    /// <summary>Shows these songs. <paramref name="rows"/> when they are not one plain row per song.</summary>
    [Qt.Ignore]
    internal void Show(IReadOnlyList<Track> tracks, IEnumerable<TrackRow>? rows = null)
    {
        _tracks = tracks;
        Replace(rows ?? tracks.Select(Rows.FromTrack));
    }

    /// <summary>Replaces the queue with the list, in order or shuffled.</summary>
    public void PlayAll(bool shuffle) => AppServices.Playback.PlayList(_tracks, shuffle);

    public void Play(int index) => AppServices.Playback.PlayFrom(_tracks, index);

    public void AddToQueue(int index) => AppServices.Playback.AddFrom(_tracks, index);

    public void PlayNext(int index) => AppServices.Playback.PlayNextFrom(_tracks, index);

    /// <summary>The ticked rows (a JSON array of indexes) go to the end of the queue.</summary>
    public void AddPicked(string indexes) => AppServices.Playback.AddMany(Selection.Pick(_tracks, indexes), next: false);

    /// <summary>The ticked rows play right after the current song.</summary>
    public void PlayNextPicked(string indexes) => AppServices.Playback.AddMany(Selection.Pick(_tracks, indexes), next: true);

    /// <summary>Hands the ticked rows to the playlist picker.</summary>
    public void StagePicked(string indexes) => AppServices.Staged = Selection.Pick(_tracks, indexes);
}
