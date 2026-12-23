import QtQuick
import QtQuick.Controls.Basic

// Material 3 Expressive button. size: "xs" 32dp | "s" 40dp (default) | "m" 56dp; glyph adds a leading icon.
// State layers: hover 8%, focus 10%, pressed 10% of the content color.
// Round at rest; a pressed button morphs to a rounded square along a spring.
// Imports the Basic style explicitly so no system style (Breeze, Oxygen...) can change it.
// kind: "filled" | "tonal" | "outlined" | "text"
Button {
    id: control

    readonly property var theme: Window.window ? Window.window.theme : null

    property string kind: "filled"
    property string size: "s"
    property string glyph: ""
    readonly property bool medium: size === "m"
    property color cPrimary: theme ? theme.primary : "#6750A4"
    property color cOnPrimary: theme ? theme.inkPrimary : "#FFFFFF"
    property color cSecondaryContainer: theme ? theme.secondaryContainer : "#E8DEF8"
    property color cOnSecondaryContainer: theme ? theme.inkSecondaryContainer : "#1D192B"
    property color cOutline: theme ? theme.outline : "#79747E"
    property color cOnSurface: theme ? theme.inkSurface : "#1D1B20"

    readonly property color content: kind === "filled" ? cOnPrimary
                                   : kind === "tonal" ? cOnSecondaryContainer : cPrimary
    readonly property color container: kind === "filled" ? cPrimary
                                     : kind === "tonal" ? cSecondaryContainer : "transparent"
    readonly property bool hasContainer: kind === "filled" || kind === "tonal"

    // The corner radius follows a spring: pill at rest, squarer while pressed.
    property real shapeRadius: down ? (medium ? 12 : 8) : height / 2
    Behavior on shapeRadius { Anim { type: Anim.FastSpatial } }

    implicitHeight: medium ? 56 : size === "xs" ? 32 : 40
    implicitWidth: Math.max(64, contentItem.implicitWidth + leftPadding + rightPadding)
    leftPadding: medium ? 24 : kind === "text" || size === "xs" ? 12 : 16
    rightPadding: leftPadding
    hoverEnabled: true
    focusPolicy: Qt.StrongFocus

    contentItem: Item {
        id: content
        readonly property real iconRoom: control.glyph.length > 0 ? icon.size + (control.text.length > 0 ? row.spacing : 0) : 0

        implicitWidth: iconRoom + Math.ceil(label.implicitWidth)
        implicitHeight: row.implicitHeight

        Row {
            id: row
            anchors.centerIn: parent
            spacing: 8

            Icon {
                id: icon
                anchors.verticalCenter: parent.verticalCenter
                visible: control.glyph.length > 0
                name: control.glyph
                size: control.medium ? 24 : 20
                tint: label.color
            }
            Label {
                id: label
                anchors.verticalCenter: parent.verticalCenter
                width: Math.min(Math.ceil(implicitWidth), Math.max(0, content.width - content.iconRoom))
                text: control.text
                font.pixelSize: control.medium ? 16 : 14
                font.weight: control.medium ? Font.DemiBold : Font.Medium
                font.letterSpacing: 0.1
                color: control.enabled ? control.content : Qt.alpha(control.cOnSurface, 0.38)
                elide: Text.ElideRight
            }
        }
    }

    background: Rectangle {
        radius: Math.max(0, control.shapeRadius)
        color: !control.hasContainer ? "transparent"
             : control.enabled ? control.container : Qt.alpha(control.cOnSurface, 0.12)
        border.width: control.kind === "outlined" ? 1 : 0
        border.color: control.enabled ? control.cOutline : Qt.alpha(control.cOnSurface, 0.12)

        Behavior on color { ColorAnimation { duration: 150 } }

        Rectangle { // state layer
            anchors.fill: parent
            radius: parent.radius
            color: control.content
            opacity: !control.enabled ? 0
                   : control.down ? 0.10
                   : control.visualFocus ? 0.10
                   : control.hovered ? 0.08 : 0
            Behavior on opacity { NumberAnimation { duration: 100 } }
        }
        Rectangle { // focus indicator: 3dp ring, 2dp outside the container
            anchors.fill: parent
            anchors.margins: -5
            radius: parent.radius + 5
            color: "transparent"
            border.width: 3
            border.color: control.cPrimary
            visible: control.visualFocus
        }
    }
}
