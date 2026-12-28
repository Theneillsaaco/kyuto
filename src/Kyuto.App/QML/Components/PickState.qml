import QtQuick

// The rows ticked in one list. Row indexes are the ones of the model the list shows. active: something is ticked,
// so the list is in selection mode (a plain click ticks instead of playing). json() is what the model takes.
// tracks is that model (a TrackListModel): when its rows are replaced the ticks go away.
QtObject {
    id: root

    required property var tracks
    property var picked: ({})
    readonly property int count: Object.keys(picked).length
    readonly property bool active: count > 0

    readonly property Connections watcher: Connections {
        target: root.tracks
        function onModelReset() { root.clear() }
    }

    function has(index) { return picked[index] === true }

    function toggle(index) {
        const next = Object.assign({}, picked)
        if (next[index]) delete next[index]
        else next[index] = true
        picked = next
    }

    function clear() { picked = ({}) }

    function json() { return JSON.stringify(Object.keys(picked).map(Number)) }
}
