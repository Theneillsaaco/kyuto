import QtQuick
import QtQuick.Controls.Basic

// Material 3 Expressive navigation rail (96dp): icon in a 56x32 pill with a label under it.
// current is the key of the active destination; chosen(key) fires on a click.
Item {
    id: rail

    readonly property var theme: Window.window ? Window.window.theme : null
    readonly property var i18n: Window.window ? Window.window.i18n : null

    property string current: ""
    property color cActive: theme ? theme.secondaryContainer : "#E8DEF8"
    property color cOnActive: theme ? theme.inkSecondaryContainer : "#1D192B"
    property color cOnSurface: theme ? theme.inkSurface : "#1D1B20"
    property color cOnSurfaceVariant: theme ? theme.inkSurfaceVariant : "#49454F"

    signal chosen(string key)

    function tr(key) { return i18n ? i18n.t(key) : key }

    implicitWidth: 96

    readonly property var destinations: [
        { key: "home", glyph: "home", label: "nav.home" },
        { key: "search", glyph: "search", label: "nav.search" },
        { key: "library", glyph: "library", label: "nav.library" },
        { key: "history", glyph: "history", label: "nav.history" }
    ]

    Column {
        anchors.top: parent.top
        anchors.topMargin: 12
        width: parent.width
        spacing: 4

        Repeater {
            model: rail.destinations

            delegate: AbstractButton {
                id: dest

                required property var modelData
                readonly property bool active: rail.current === modelData.key

                width: rail.width
                height: 64
                hoverEnabled: true
                focusPolicy: Qt.StrongFocus
                Accessible.name: rail.tr(modelData.label)
                onClicked: rail.chosen(modelData.key)

                background: null

                contentItem: Item {
                    Item { // the pill around the icon
                        id: pill
                        x: 20
                        width: 56
                        height: 32
                        scale: dest.down ? 0.96 : 1
                        Behavior on scale { Anim { type: Anim.FastSpatial } }

                        Rectangle { // state layer
                            anchors.fill: parent
                            radius: height / 2
                            color: rail.cOnSurface
                            opacity: dest.active ? 0 : dest.down || dest.visualFocus ? 0.10 : dest.hovered ? 0.08 : 0
                            Behavior on opacity { NumberAnimation { duration: 100 } }
                        }

                        Rectangle { // active indicator: grows from the middle with a little overshoot
                            anchors.centerIn: parent
                            width: dest.active ? parent.width : parent.width * 0.4
                            height: parent.height
                            radius: height / 2
                            color: rail.cActive
                            opacity: dest.active ? 1 : 0
                            Behavior on width { Anim { type: Anim.FastSpatial } }
                            Behavior on opacity { Anim { type: Anim.FastEffects } }
                        }

                        Icon {
                            x: 16
                            anchors.verticalCenter: parent.verticalCenter
                            name: dest.modelData.glyph
                            size: 24
                            tint: dest.active ? rail.cOnActive : rail.cOnSurfaceVariant
                            Behavior on tint { ColorAnimation { duration: 150 } }
                        }
                    }

                    Label {
                        y: 36
                        width: 96
                        horizontalAlignment: Text.AlignHCenter
                        text: rail.tr(dest.modelData.label)
                        font.pixelSize: 12
                        font.weight: dest.active ? Font.DemiBold : Font.Medium
                        color: dest.active ? rail.cOnSurface : rail.cOnSurfaceVariant
                    }
                }
            }
        }
    }
}
