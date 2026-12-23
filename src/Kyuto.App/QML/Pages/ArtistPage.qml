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

    // A section title with "show all" at its right.
    component SectionHeader: RowLayout {
        id: sectionHeader

        property string heading: ""
        property bool more: false

        signal moreRequested()

        Layout.fillWidth: true
        spacing: 8

        SectionTitle { Layout.fillWidth: true; text: sectionHeader.heading; elide: Text.ElideRight }
        MButton {
            Layout.topMargin: 12
            Layout.rightMargin: 20
            visible: sectionHeader.more
            kind: "tonal"
            text: root.tr("artist.seeAll")
            onClicked: sectionHeader.moreRequested()
        }
    }

    // A horizontal shelf of cards; it hides itself when its model is empty. `expanded` (the full list) wraps the
    // cards into a grid.
    component Shelf: ColumnLayout {
        id: shelf

        property string heading: ""
        property var shelfModel: null
        property bool round: false
        property bool video: false
        property bool more: false
        property bool expanded: false
        readonly property int cardHeight: (video ? 135 : 148) + 56

        signal activated(string kind, string entityId, int position)
        signal moreRequested()
        signal addRequested(int position)
        signal playNextRequested(int position)

        Layout.fillWidth: true
        visible: cards.count > 0
        spacing: 12

        SectionHeader { heading: shelf.heading; more: shelf.more; onMoreRequested: shelf.moreRequested() }

        ListView {
            id: strip
            visible: !shelf.expanded
            Layout.fillWidth: true
            Layout.preferredHeight: shelf.cardHeight + 4
            orientation: ListView.Horizontal
            clip: true
            spacing: 16
            leftMargin: 20
            rightMargin: 20
            boundsBehavior: Flickable.StopAtBounds
            model: shelf.expanded ? null : shelf.shelfModel
            delegate: card
        }

        Flow {
            visible: shelf.expanded
            Layout.fillWidth: true
            Layout.leftMargin: 20
            Layout.rightMargin: 20
            spacing: 16

            Repeater {
                id: grid
                model: shelf.expanded ? shelf.shelfModel : null
                delegate: card
            }
        }

        QtObject {
            id: cards
            readonly property int count: shelf.expanded ? grid.count : strip.count
        }

        Component {
            id: card

            EntityCard {
                required property var model
                required property int index
                heading: model.title
                supporting: model.subtitle
                artUrl: model.artUrl
                round: shelf.round
                video: shelf.video
                showAdd: shelf.video
                videoId: shelf.video ? model.entityId : ""
                onActivated: shelf.activated(model.kind, model.entityId, index)
                onAddRequested: shelf.addRequested(index)
                onPlayNextRequested: shelf.playNextRequested(index)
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
                    Label {
                        Layout.fillWidth: true
                        visible: root.nav.artistMonthly !== ""
                        text: root.nav.artistMonthly
                        color: root.theme ? root.theme.inkSurfaceVariant : "#49454F"
                        font.pixelSize: 14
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

            SectionHeader {
                visible: songs.count > 0
                heading: root.tr("artist.songs")
                more: root.nav.moreArtistSongs
                onMoreRequested: root.nav.openArtistSongs()
            }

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
                heading: root.tr("artist.videos")
                shelfModel: root.nav.artistVideos
                video: true
                more: root.nav.moreArtistVideos
                onMoreRequested: root.nav.openArtistVideos()
                onActivated: (kind, entityId, position) => root.nav.playArtistVideo(position)
                onAddRequested: (position) => root.nav.addArtistVideo(position)
                onPlayNextRequested: (position) => root.nav.playNextArtistVideo(position)
            }
            Shelf {
                heading: root.tr("artist.albums")
                shelfModel: root.nav.artistAlbums
                more: root.nav.moreArtistAlbums
                expanded: root.nav.allArtistAlbums
                onMoreRequested: root.nav.showAllArtistAlbums()
                onActivated: (kind, entityId) => root.entityActivated(kind, entityId)
            }
            Shelf {
                heading: root.tr("artist.singles")
                shelfModel: root.nav.artistSingles
                more: root.nav.moreArtistSingles
                expanded: root.nav.allArtistSingles
                onMoreRequested: root.nav.showAllArtistSingles()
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
