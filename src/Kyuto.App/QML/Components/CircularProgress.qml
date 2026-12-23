import QtQuick
import QtQuick.Shapes

// Material 3 Expressive circular progress, indeterminate: a wavy arc that turns while it grows and shrinks.
// Two animated numbers and one polyline; it stops by itself when hidden.
Item {
    id: root

    readonly property var theme: Window.window ? Window.window.theme : null

    property bool running: true
    property real size: 48
    property real thickness: Math.max(2, Math.round(size / 12))
    property color color: theme ? theme.primary : "#65558f"

    implicitWidth: size
    implicitHeight: size

    property real spin: 0 // the constant turn, degrees
    property real t: 0    // 0 .. 4: four grow-and-shrink cycles, so the 270 degrees each one advances add up to whole turns

    readonly property int cycle: Math.floor(t)
    readonly property real p: t - cycle

    function ease(x) { return x < 0.5 ? 4 * x * x * x : 1 - Math.pow(-2 * x + 2, 3) / 2 }

    readonly property real head: 20 + 270 * ease(Math.min(1, p / 0.6))
    readonly property real tail: 270 * ease(Math.max(0, (p - 0.4) / 0.6))

    readonly property int waves: size < 32 ? 6 : 9
    readonly property real amplitude: size * 0.035

    function arc(start, sweep) {
        const radius = (size - thickness) / 2 - amplitude
        const steps = Math.max(2, Math.ceil(sweep / 4))
        const out = []
        for (let i = 0; i <= steps; i++) {
            const a = (start + sweep * i / steps) * Math.PI / 180
            const r = radius + amplitude * Math.sin(waves * a)
            out.push(Qt.point(size / 2 + r * Math.cos(a), size / 2 + r * Math.sin(a)))
        }
        return out
    }

    NumberAnimation on spin {
        from: 0
        to: 360
        duration: 1568
        loops: Animation.Infinite
        running: root.running && root.visible
    }

    NumberAnimation on t {
        from: 0
        to: 4
        duration: 4 * 1333
        loops: Animation.Infinite
        running: root.running && root.visible
    }

    Shape {
        anchors.fill: parent
        rotation: root.spin
        preferredRendererType: Shape.CurveRenderer

        ShapePath {
            strokeColor: root.color
            strokeWidth: root.thickness
            fillColor: "transparent"
            capStyle: ShapePath.RoundCap
            joinStyle: ShapePath.RoundJoin
            PathPolyline { path: root.arc(root.cycle * 270 + root.tail - 90, root.head - root.tail) }
        }
    }
}
