import QtQuick
import QtQuick.Layouts
import QtQuick.Controls.Basic
import "../Components"

// What was listened to, newest first (the songs that counted as a listen). vm is the HistoryViewModel.
Item {
    id: root

    required property var vm
    readonly property var theme: Window.window ? Window.window.theme : null
    readonly property var i18n: Window.window ? Window.window.i18n : null

    function tr(key) { return i18n ? i18n.t(key) : key }

    PickState { id: pick; tracks: root.vm.items }

    ColumnLayout {
        anchors.fill: parent
        spacing: 0

        RowLayout {
            Layout.fillWidth: true
            Layout.margins: 20
            Layout.bottomMargin: 8
            Layout.rightMargin: 12
            spacing: 8

            Label {
                Layout.fillWidth: true
                text: root.tr("history.title") + (root.vm.count > 0 ? " · " + root.vm.count : "")
                color: root.theme ? root.theme.inkSurface : "#1D1B20"
                font.pixelSize: 28
                font.weight: Font.Bold
                elide: Text.ElideRight
            }
            MButton {
                kind: "text"
                visible: root.vm.count > 0
                text: root.tr("history.clear")
                onClicked: {
                    root.vm.clearAll()
                    if (Window.window && Window.window.toastUndo)
                        Window.window.toastUndo(root.tr("history.cleared"), () => root.vm.undoClear())
                }
            }
        }

        ListView {
            id: view
            Layout.fillWidth: true
            Layout.fillHeight: true
            clip: true
            boundsBehavior: Flickable.StopAtBounds
            model: root.vm.items
            ScrollBar.vertical: MScrollBar {}

            delegate: SongRow {
                width: ListView.view.width
                tracks: root.vm.items
                picks: pick
            }

            EmptyState {
                anchors.centerIn: parent
                width: parent.width - 48
                visible: view.count === 0
                glyph: "history"
                title: root.tr("empty.history")
                body: root.tr("history.empty")
            }
        }
    }

    SelectionBar { picks: pick }
}
