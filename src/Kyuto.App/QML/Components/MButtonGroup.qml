import QtQuick
import QtQuick.Controls.Basic

// Material 3 Expressive connected button group (replaces segmented buttons): the segments sit 2dp apart, the ends
// of the group are round and the inner corners small; the chosen segment becomes a pill. It wraps when narrow.
// options: [{ key, label }]; current: the chosen key; chosen(key) on click.
Flow {
    id: group

    readonly property var theme: Window.window ? Window.window.theme : null

    property var options: []
    property var current

    signal chosen(var key)

    spacing: 2

    Repeater {
        model: group.options

        delegate: AbstractButton {
            id: seg

            required property int index
            required property var modelData
            readonly property bool active: group.current === modelData.key
            readonly property color content: !group.theme ? "#000000"
                : active ? group.theme.inkPrimary : group.theme.inkSecondaryContainer
            readonly property real inner: down ? 4 : 8
            property real leadRadius: active || index === 0 ? height / 2 : inner
            property real trailRadius: active || index === group.options.length - 1 ? height / 2 : inner

            implicitHeight: 40
            implicitWidth: Math.max(56, label.implicitWidth + 32)
            hoverEnabled: true
            focusPolicy: Qt.StrongFocus
            Accessible.name: modelData.label
            onClicked: group.chosen(modelData.key)

            Behavior on leadRadius { Anim { type: Anim.FastSpatial } }
            Behavior on trailRadius { Anim { type: Anim.FastSpatial } }

            contentItem: Label {
                id: label
                text: seg.modelData.label
                color: seg.content
                font.pixelSize: 14
                font.weight: seg.active ? Font.DemiBold : Font.Medium
                horizontalAlignment: Text.AlignHCenter
                verticalAlignment: Text.AlignVCenter
            }

            background: Rectangle {
                color: !group.theme ? "transparent" : seg.active ? group.theme.primary : group.theme.secondaryContainer
                topLeftRadius: seg.leadRadius
                bottomLeftRadius: seg.leadRadius
                topRightRadius: seg.trailRadius
                bottomRightRadius: seg.trailRadius
                Behavior on color { ColorAnimation { duration: 150 } }

                Rectangle { // state layer
                    anchors.fill: parent
                    topLeftRadius: parent.topLeftRadius
                    bottomLeftRadius: parent.bottomLeftRadius
                    topRightRadius: parent.topRightRadius
                    bottomRightRadius: parent.bottomRightRadius
                    color: seg.content
                    opacity: seg.down || seg.visualFocus ? 0.10 : seg.hovered ? 0.08 : 0
                }
            }
        }
    }
}
