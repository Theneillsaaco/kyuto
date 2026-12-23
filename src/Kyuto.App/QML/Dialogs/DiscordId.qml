import QtQuick
import QtQuick.Layouts
import QtQuick.Controls.Basic
import "../Components"

// Asks for the Application ID of Kyuto's app in the Discord developer portal while there is none, or Discord did
// not accept it (Settings > Discord). It is kept in the settings and used at once. vm is the SettingsViewModel;
// theme the window's Theme.
ColumnLayout {
    id: root

    required property var vm
    required property var theme
    readonly property var i18n: Window.window ? Window.window.i18n : null

    function tr(key) { return i18n ? i18n.t(key) : key }

    spacing: 8

    Label {
        Layout.fillWidth: true
        text: root.tr("discord.idHelp")
        color: root.theme.inkSurfaceVariant
        font.pixelSize: 12
        wrapMode: Text.Wrap
    }

    TextField {
        id: idField
        Layout.fillWidth: true
        implicitHeight: 48
        placeholderText: root.tr("discord.idPlaceholder")
        placeholderTextColor: root.theme.inkSurfaceVariant
        color: root.theme.inkSurface
        font.pixelSize: 14
        selectByMouse: true
        leftPadding: 16
        rightPadding: 16
        verticalAlignment: TextInput.AlignVCenter
        inputMethodHints: Qt.ImhDigitsOnly
        onAccepted: if (saveButton.enabled) saveButton.clicked()
        background: Rectangle {
            radius: 12
            color: "transparent"
            border.width: idField.activeFocus ? 2 : 1
            border.color: idField.activeFocus ? root.theme.primary : root.theme.outline
        }
    }

    RowLayout {
        Layout.fillWidth: true

        Item { Layout.fillWidth: true }

        MButton {
            id: saveButton
            text: root.tr("action.save")
            enabled: /^\d{17,20}$/.test(idField.text.trim())
            onClicked: {
                root.vm.saveDiscordClientId(idField.text)
                idField.text = ""
            }
        }
    }
}
