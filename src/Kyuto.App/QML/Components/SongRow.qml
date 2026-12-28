import QtQuick

// A row of a TrackListModel: shows the song and plays, queues or ticks it. Use it as the delegate of a list whose
// model is `tracks`; picks is the PickState of that list.
TrackItem {
    id: song

    required property int index
    required property var model
    required property var tracks
    required property PickState picks

    heading: model.title
    supporting: model.artist
    trailing: model.duration
    artUrl: model.artUrl
    videoId: model.videoId
    showAdd: true
    pickable: true
    selecting: picks.active
    picked: picks.has(index)

    onPickToggled: picks.toggle(index)
    onActivated: tracks.play(index)
    onAddRequested: tracks.addToQueue(index)
    onPlayNextRequested: tracks.playNext(index)
}
