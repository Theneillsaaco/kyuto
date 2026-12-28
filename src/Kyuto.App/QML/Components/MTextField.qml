import QtQuick
import QtQuick.Controls.Basic

// Material 3 outlined text field.
TextField {
    id: field

    readonly property var theme: Window.window ? Window.window.theme : null

    implicitHeight: 48
    leftPadding: 16
    rightPadding: 16
    verticalAlignment: TextInput.AlignVCenter
    font.pixelSize: 14
    color: theme ? theme.inkSurface : "#1D1B20"
    placeholderTextColor: theme ? theme.inkSurfaceVariant : "#49454F"
    selectByMouse: true

    background: Rectangle {
        radius: 12
        color: "transparent"
        border.width: field.activeFocus ? 2 : 1
        border.color: !field.theme ? "#79747E" : field.activeFocus ? field.theme.primary : field.theme.outline
    }
}
