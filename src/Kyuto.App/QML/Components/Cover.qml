import QtQuick
import QtQuick.Shapes

// Cover art with rounded corners and a placeholder while it loads. The picture is the fill of a rounded shape:
// real clipping, so it does not depend on the color behind it and costs no extra texture.
// The picture fades in when it is ready, so a new cover does not pop.
Item {
    id: root

    readonly property var theme: Window.window ? Window.window.theme : null

    property string source: ""
    property real radius: 12
    property int pixels: 96 // size the picture is asked for and decoded at
    property string icon: "music"
    property bool cookie: false // a dithered cookie when there is no cover; for one big cover, not for lists

    // The sidecar gives Google's covers at 544 px. The image service resizes, so a list row downloads only what it shows.
    readonly property string sized: pixels < 544 ? source.replace(/=w544-h544(?=-|$)/, "=w" + pixels + "-h" + pixels) : source

    readonly property real r: Math.max(0, Math.min(radius, width / 2, height / 2))

    implicitWidth: 48
    implicitHeight: 48

    Rectangle {
        anchors.fill: parent
        radius: root.r
        color: root.theme ? root.theme.surfaceContainerHighest : "#E6E0E9"
    }

    // Not while a cover is loading.
    Loader {
        anchors.centerIn: parent
        width: Math.min(root.width, root.height) * 0.8
        height: width
        active: root.cookie && root.theme !== null && (root.source === "" || img.status === Image.Error)
        sourceComponent: Dither {
            form: Dither.Cookie
            colorA: root.theme.primaryContainer
            colorB: Qt.tint(root.theme.primaryContainer, Qt.alpha(root.theme.primary, 0.35))
        }
    }

    Icon {
        anchors.centerIn: parent
        name: root.icon
        size: Math.max(16, Math.min(40, root.width * 0.4))
        tint: root.theme ? root.theme.inkSurfaceVariant : "#49454F"
        visible: img.status !== Image.Ready
    }

    // The cropped picture is rendered once into this layer, and the layer is what fills the shape.
    Item {
        id: cropped
        width: root.width
        height: root.height
        visible: false
        layer.enabled: true
        layer.smooth: true

        Image {
            id: img
            anchors.fill: parent
            source: root.sized
            asynchronous: true
            fillMode: Image.PreserveAspectCrop
            sourceSize.width: root.pixels
            sourceSize.height: root.pixels
        }
    }

    Shape {
        anchors.fill: parent
        opacity: img.status === Image.Ready ? 1 : 0
        visible: opacity > 0
        preferredRendererType: Shape.CurveRenderer

        Behavior on opacity { Anim { type: Anim.DefaultEffects } }

        ShapePath {
            strokeColor: "transparent"
            fillItem: cropped
            PathSvg {
                path: "M" + root.r + ",0 H" + (root.width - root.r)
                    + " A" + root.r + "," + root.r + " 0 0 1 " + root.width + "," + root.r
                    + " V" + (root.height - root.r)
                    + " A" + root.r + "," + root.r + " 0 0 1 " + (root.width - root.r) + "," + root.height
                    + " H" + root.r
                    + " A" + root.r + "," + root.r + " 0 0 1 0," + (root.height - root.r)
                    + " V" + root.r
                    + " A" + root.r + "," + root.r + " 0 0 1 " + root.r + ",0 Z"
            }
        }
    }
}
