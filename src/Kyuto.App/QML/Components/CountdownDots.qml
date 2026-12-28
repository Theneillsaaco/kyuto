import QtQuick

// The last seconds of a long intro: three dots that light up one by one as the time runs out.
Row {
    id: root

    required property int seconds
    property real dot: 10
    property color color: "#FFFFFF"

    spacing: dot

    Repeater {
        model: 3

        Rectangle {
            required property int index
            readonly property bool lit: root.seconds <= 3 - index

            width: root.dot
            height: root.dot
            radius: root.dot / 2
            color: root.color
            opacity: lit ? 1 : 0.3
            scale: lit ? 1.15 : 0.85
            Behavior on opacity { Anim { type: Anim.FastEffects } }
            Behavior on scale { Anim { type: Anim.FastSpatial } }
        }
    }
}
