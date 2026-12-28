import QtQuick
import QtQuick.Layouts
import QtQuick.Controls.Basic

// In the middle of a page with nothing on it: why (empty, or the error) and, after an error, a button to try again.
// nav is the NavigationViewModel.
ColumnLayout {
    id: root

    required property var nav
    readonly property var theme: Window.window ? Window.window.theme : null
    readonly property var i18n: Window.window ? Window.window.i18n : null

    anchors.centerIn: parent
    width: parent.width - 48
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
        text: root.i18n ? root.i18n.t("action.retry") : ""
        onClicked: root.nav.retry()
    }
}
