import QtQuick
import QtQuick.Layouts
import QtQuick.Controls.Basic
import "../Components"

// Asks for the Last.fm API key and shared secret while none is configured (Settings > Last.fm). They are saved
// to ~/.config/kyuto/lastfm.json and used at once. vm is the SettingsViewModel; theme the window's Theme.
ColumnLayout {
    id: root

    required property var vm
    required property var theme
    readonly property var i18n: Window.window ? Window.window.i18n : null

    function tr(key) { return i18n ? i18n.t(key) : key }

    spacing: 8

    Label {
        Layout.fillWidth: true
        text: root.tr("lastfm.keysHelp")
        color: root.theme.inkSurfaceVariant
        font.pixelSize: 12
        wrapMode: Text.Wrap
    }

    MTextField {
        Layout.fillWidth: true
        id: keyField
        placeholderText: root.tr("lastfm.apiKey")
    }

    MTextField {
        Layout.fillWidth: true
        id: secretField
        placeholderText: root.tr("lastfm.secret")
        echoMode: TextInput.Password
    }

    RowLayout {
        Layout.fillWidth: true

        Item { Layout.fillWidth: true }

        MButton {
            text: root.tr("action.save")
            enabled: keyField.text.trim().length > 0 && secretField.text.trim().length > 0
            onClicked: {
                root.vm.saveScrobbleKeys(keyField.text, secretField.text)
                secretField.text = ""
            }
        }
    }
}
