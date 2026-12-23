import QtQuick
import QtQuick.Layouts
import QtQuick.Controls.Basic
import "../Components"

// An artist: round photo and name, Reproducir / Aleatorio, their top songs and horizontal shelves of albums,
// singles and related artists (entityActivated opens them). nav is the NavigationViewModel.
Item {
    id: root

    required property var nav
    readonly property var theme: Window.window ? Window.window.theme : null
    readonly property var i18n: Window.window ? Window.window.i18n : null

    signal entityActivated(string kind, string entityId)

    PickState { id: pick }
    Connections {
        target: root.nav.artistSongs
        function onModelReset() { pick.clear() }
    }

    ScrollMemory { id: memory; view: flick; key: root.nav.pageKey }
    Connections {
        target: root.nav.artistRelated // lo último que ApplyArtist rellena
        function onModelReset() { if (root.nav.artistName !== "") memory.contentReady() }
    }
    
    function tr(key) { return i18n ? i18n.t(key) : key }

    component SectionTitle: Label {
        Layout.leftMargin: 20
        Layout.topMargin: 12
        color: root.theme ? root.theme.inkSurface : "#1D1B20"
        font.pixelSize: 24
        font.weight: Font.Bold
    }

    // A horizontal shelf of cards; it hides itself when its model is empty.
    component Shelf: ColumnLayout {
        id: shelf

        property string heading: ""
        property var shelfModel: null
        property bool round: false

        signal activated(string kind, string entityId)

        Layout.fillWidth: true
        visible: strip.count > 0
        spacing: 12

        SectionTitle { text: shelf.heading }

        ListView {
            id: strip
            Layout.fillWidth: true
            Layout.preferredHeight: 148 + 56 + 4
            orientation: ListView.Horizontal
            clip: true
            spacing: 16
            leftMargin: 20
            rightMargin: 20
            boundsBehavior: Flickable.StopAtBounds
            model: shelf.shelfModel

            delegate: EntityCard {
                required property var model
                heading: model.title
                supporting: model.subtitle
                artUrl: model.artUrl
                round: shelf.round
                onActivated: shelf.activated(model.kind, model.entityId)
            }
        }
    }

    Flickable {
        id: flick
        anchors.fill: parent
        clip: true
        contentWidth: width
        contentHeight: column.implicitHeight + 32
        boundsBehavior: Flickable.StopAtBounds
        ScrollBar.vertical: MScrollBar {}

        Rectangle { // the wash: the primary container fading into the page
            width: flick.width
            height: 240
            z: -1
            visible: root.nav.artistName !== ""
            gradient: Gradient {
                GradientStop { position: 0.0; color: root.theme ? Qt.tint(root.theme.surface, Qt.alpha(root.theme.primaryContainer, 0.6)) : "#E8DEF8" }
                GradientStop { position: 1.0; color: root.theme ? root.theme.surface : "#FDF7FF" }
            }
        }

        ColumnLayout {
            id: column
            width: flick.width
            spacing: 8

            // Header
            RowLayout {
                Layout.fillWidth: true
                Layout.margins: 20
                spacing: 20
                visible: root.nav.artistName !== ""

                Cover {
                    Layout.preferredWidth: 136
                    Layout.preferredHeight: 136
                    radius: 68
                    source: root.nav.artistArt
                    pixels: 272
                    icon: "album"
                }

                ColumnLayout {
                    Layout.fillWidth: true
                    Layout.alignment: Qt.AlignVCenter
                    spacing: 8

                    Label {
                        Layout.fillWidth: true
                        text: root.nav.artistName
                        color: root.theme ? root.theme.inkSurface : "#1D1B20"
                        font.pixelSize: 40
                        font.weight: Font.Bold
                        elide: Text.ElideRight
                    }

                    RowLayout {
                        spacing: 8
                        MButton {
                            size: "m"
                            glyph: "play"
                            text: root.tr("action.play")
                            enabled: songs.count > 0
                            onClicked: root.nav.playArtist(false)
                        }
                        MButton {
                            kind: "tonal"
                            size: "m"
                            glyph: "shuffle"
                            text: root.tr("action.shuffle")
                            enabled: songs.count > 0
                            onClicked: root.nav.playArtist(true)
                        }
                        MButton {
                            visible: root.nav.canFollowArtist
                            size: "m"
                            kind: root.nav.artistSubscribed ? "outlined" : "tonal"
                            text: root.tr(root.nav.artistSubscribed ? "artist.following" : "artist.follow")
                            onClicked: root.nav.toggleFollowArtist()
                        }
                    }
                }
            }

            Label {
                Layout.fillWidth: true
                Layout.leftMargin: 20
                Layout.rightMargin: 20
                visible: root.nav.artistDescription !== ""
                text: root.nav.artistDescription
                color: root.theme ? root.theme.inkSurfaceVariant : "#49454F"
                font.pixelSize: 13
                wrapMode: Text.Wrap
                maximumLineCount: 3
                elide: Text.ElideRight
            }

            SectionTitle { visible: songs.count > 0; text: root.tr("artist.songs") }

            Repeater {
                id: songs
                model: root.nav.artistSongs

                delegate: TrackItem {
                    required property int index
                    required property var model
                    Layout.fillWidth: true
                    heading: model.title
                    supporting: model.artist
                    trailing: model.duration
                    artUrl: model.artUrl
                    videoId: model.videoId
                    showAdd: true
                    pickable: true
                    selecting: pick.active
                    picked: pick.has(index)
                    onPickToggled: pick.toggle(index)
                    onActivated: root.nav.playArtistSong(index)
                    onAddRequested: root.nav.addArtistSong(index)
                    onPlayNextRequested: root.nav.playNextArtistSong(index)
                }
            }

            Shelf {
                heading: root.tr("artist.albums")
                shelfModel: root.nav.artistAlbums
                onActivated: (kind, entityId) => root.entityActivated(kind, entityId)
            }
            Shelf {
                heading: root.tr("artist.singles")
                shelfModel: root.nav.artistSingles
                onActivated: (kind, entityId) => root.entityActivated(kind, entityId)
            }
            Shelf {
                heading: root.tr("artist.related")
                shelfModel: root.nav.artistRelated
                round: true
                onActivated: (kind, entityId) => root.entityActivated(kind, entityId)
            }
        }
    }

    SelectionBar {
        anchors.horizontalCenter: parent.horizontalCenter
        anchors.bottom: parent.bottom
        anchors.bottomMargin: 16
        count: pick.count
        onQueueRequested: { root.nav.addSelectedOfArtist(pick.json()); Window.window.toast(root.tr("queue.added")); pick.clear() }
        onNextRequested: { root.nav.playNextSelectedOfArtist(pick.json()); Window.window.toast(root.tr("queue.addedNext")); pick.clear() }
        onPlaylistRequested: { root.nav.stageSelectedOfArtist(pick.json()); Window.window.pickPlaylistStaged(); pick.clear() }
        onCleared: pick.clear()
    }

    // Loading or error, while there is nothing to show yet.
    SkeletonRows {
        anchors.top: parent.top
        anchors.left: parent.left
        anchors.right: parent.right
        header: true
        round: true
        rows: 5
        visible: root.nav.artistName === "" && root.nav.working && !root.nav.failed
    }

    ColumnLayout {
        anchors.centerIn: parent
        width: parent.width - 48
        visible: root.nav.artistName === "" && root.nav.status !== "" && (root.nav.failed || !root.nav.working)
        spacing: 16

        Label {
            Layout.fillWidth: true
            horizontalAlignment: Text.AlignHCenter
            wrapMode: Text.Wrap
            text: root.nav.status
            color: root.theme ? root.theme.inkSurfaceVariant : "#49454F"
            font.pixelSize: 14
        }
        MButton {
            Layout.alignment: Qt.AlignHCenter
            visible: root.nav.failed
            kind: "tonal"
            text: root.tr("action.retry")
            onClicked: root.nav.retry()
        }
    }
}
