import QtQuick
import QtQuick.Controls.Basic

// Material 3 Expressive navigation rail. Collapsed (96dp): icon in a 56x32 pill with a label under it. Expanded
// (220dp): icon and label side by side in a 56dp pill. The button on top switches between both, and the items
// travel there along a spring.
// current is the key of the active destination; chosen(key) fires on a click, expandToggled() on the top button.
Item {
    id: rail

    readonly property var theme: Window.window ? Window.window.theme : null
    readonly property var i18n: Window.window ? Window.window.i18n : null

    property string current: ""
    property bool expanded: false
    property color cActive: theme ? theme.secondaryContainer : "#E8DEF8"
    property color cOnActive: theme ? theme.inkSecondaryContainer : "#1D192B"
    property color cOnSurface: theme ? theme.inkSurface : "#1D1B20"
    property color cOnSurfaceVariant: theme ? theme.inkSurfaceVariant : "#49454F"

    signal chosen(string key)
    signal expandToggled()

    function tr(key) { return i18n ? i18n.t(key) : key }

    implicitWidth: expanded ? 220 : 96
    Behavior on implicitWidth { Anim { type: Anim.DefaultSpatial } }

    // 0 collapsed .. 1 expanded, for what moves inside the items
    property real open: expanded ? 1 : 0
    Behavior on open { Anim { type: Anim.DefaultSpatial } }

    readonly property var destinations: [
        { key: "home", glyph: "home", label: "nav.home" },
        { key: "search", glyph: "search", label: "nav.search" },
        { key: "library", glyph: "library", label: "nav.library" },
        { key: "history", glyph: "history", label: "nav.history" }
    ]

    MIconButton {
        id: toggle
        x: 24
        y: 4
        containerSize: 48
        glyph: rail.expanded ? "menu_open" : "menu"
        tip: rail.tr("tip.more")
        onClicked: rail.expandToggled()
    }

    Column {
        anchors.top: toggle.bottom
        anchors.topMargin: 12
        width: parent.width
        spacing: 4

        Repeater {
            model: rail.destinations

            delegate: AbstractButton {
                id: dest

                required property var modelData
                readonly property bool active: rail.current === modelData.key
                readonly property real o: Math.max(0, Math.min(1, rail.open))

                width: rail.width
                height: 64 - 8 * o
                hoverEnabled: true
                focusPolicy: Qt.StrongFocus
                Accessible.name: rail.tr(modelData.label)
                onClicked: rail.chosen(modelData.key)

                background: null

                contentItem: Item {
                    Item { // the pill: around the icon when collapsed, around the whole row when expanded
                        id: pill
                        x: 20
                        width: 56 + (dest.width - 40 - 56) * dest.o
                        height: 32 + 24 * dest.o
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
                            Behavior on width { enabled: rail.open === 0 || rail.open === 1; Anim { type: Anim.FastSpatial } }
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
                        Label {
                            x: 52
                            anchors.verticalCenter: parent.verticalCenter
                            width: Math.max(0, parent.width - 64)
                            visible: opacity > 0
                            opacity: Math.max(0, dest.o * 2 - 1)
                            text: rail.tr(dest.modelData.label)
                            font.pixelSize: 14
                            font.weight: dest.active ? Font.DemiBold : Font.Medium
                            color: dest.active ? rail.cOnActive : rail.cOnSurfaceVariant
                            elide: Text.ElideRight
                        }
                    }

                    Label {
                        y: 36
                        width: 96
                        horizontalAlignment: Text.AlignHCenter
                        visible: opacity > 0
                        opacity: Math.max(0, 1 - dest.o * 2)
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
