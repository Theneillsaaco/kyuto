import QtQuick
import QtQuick.Shapes
import "icons.js" as Icons

// One icon by name (see icons.js), drawn as a shape in the tint color.

Item {
    id: root
    readonly property var theme: Window.window ? Window.window.theme : null

    property string name: "play"
    property color tint: theme ? theme.inkSurface : "#1D1B20"
    property real size: 24

    implicitWidth: size
    implicitHeight: size

    Shape {
        width: 24
        height: 24
        scale: root.size / 24
        transformOrigin: Item.TopLeft
        preferredRendererType: Shape.CurveRenderer

        ShapePath {
            fillColor: root.tint
            strokeColor: "transparent"
            fillRule: ShapePath.WindingFill
            PathSvg { path: Icons.path(root.name) }
        }
    }
}
