import QtQuick

// Three bars that dance while a song plays and freeze when it is paused: they follow Window.window.motion, which only
// advances with the music. Shown over the cover of the current row.
Row {
    id: root

    property color color: "#FFFFFF"
    readonly property real motion: visible && Window.window ? Window.window.motion : 0

    spacing: 2
    height: 14

    Repeater {
        model: 3

        Rectangle {
            required property int index

            width: 3
            radius: 1.5
            height: 9 - 5 * Math.cos(Math.PI * root.motion / (0.36 + index * 0.11) + index) // 4 .. 14
            y: root.height - height
            color: root.color
        }
    }
}
