import QtQuick
import QtQuick.Layouts
import QtQuick.Controls.Basic

// Material 3 Expressive floating toolbar (vibrant) that floats at the bottom of a list while rows are ticked: how many, then what to do with them.
// Put it in the page: it anchors itself at the bottom centre. picks is the PickState of the list; what is ticked goes
// to its model (a TrackListModel).
Rectangle {
    id: root

    readonly property var theme: Window.window ? Window.window.theme : null
    readonly property var i18n: Window.window ? Window.window.i18n : null

    required property PickState picks
    readonly property int count: picks.count
    readonly property color ink: theme ? theme.inkPrimaryContainer : "#4D3D75"
    // Adding to a playlist needs a signed-in account.
    readonly property bool canPlaylist: Window.window && Window.window.canLikeId ? Window.window.canLikeId("aaaaaaaaaaa") : false

    function tr(key) { return i18n ? i18n.t(key) : key }

    // Does something with the ticked rows, says so and ends the selection.
    function apply(action, note) {
        action(picks.json())
        if (note !== "") Window.window.toast(tr(note))
        picks.clear()
    }

    anchors.horizontalCenter: parent.horizontalCenter
    anchors.bottom: parent.bottom
    anchors.bottomMargin: 16

    width: Math.min(row.implicitWidth + 40, parent ? parent.width - 32 : row.implicitWidth + 40)
    height: 64
    radius: 32
    color: theme ? theme.primaryContainer : "#E9DDFF"
    opacity: count > 0 ? 1 : 0
    visible: opacity > 0
    z: 30
    Behavior on opacity { Anim { type: Anim.FastEffects } }

    // Clicks on the bar must not reach the rows behind it.
    MouseArea { anchors.fill: parent }

    RowLayout {
        id: row
        anchors.verticalCenter: parent.verticalCenter
        anchors.left: parent.left
        anchors.leftMargin: 20
        spacing: 4

        Label {
            Layout.rightMargin: 8
            text: root.tr("select.count").replace("{0}", root.count)
            color: root.ink
            font.pixelSize: 14
            font.weight: Font.Medium
        }
        MButton {
            kind: "text"
            text: root.tr("select.queue")
            cPrimary: root.ink
            onClicked: root.apply((rows) => root.picks.tracks.addPicked(rows), "queue.added")
        }
        MButton {
            kind: "text"
            text: root.tr("select.next")
            cPrimary: root.ink
            onClicked: root.apply((rows) => root.picks.tracks.playNextPicked(rows), "queue.addedNext")
        }
        MButton {
            visible: root.canPlaylist
            kind: "text"
            text: root.tr("select.playlist")
            cPrimary: root.ink
            onClicked: {
                root.apply((rows) => root.picks.tracks.stagePicked(rows), "")
                Window.window.pickPlaylistStaged()
            }
        }
        MIconButton {
            glyph: "close"
            tip: root.tr("select.clear")
            cOnSurfaceVariant: root.ink
            onClicked: root.picks.clear()
        }
    }
}
