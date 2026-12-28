import QtQuick

// Ordered (Bayer) dithering between two colors of the theme. A background texture only: not for controls or
// behind lyrics. By default it is a gradient from colorA (top) to colorB (bottom) that fills the item.
// form: Dither.Wash, Dither.Corners (paints only outside the rounded rect, to round a picture that lies on a
// wash: give it the same colors, and offsetY / spanHeight to line it up) or Dither.Cookie.
ShaderEffect {
    id: root

    enum Form { Wash, Corners, Cookie }

    property color colorA: "#E8DEF8"
    property color colorB: "#FDF7FF"
    property int form: Dither.Wash
    property int dot: 2 // size of a dot; 1 for a wash behind content
    property real radius: 0
    property real offsetY: 0
    property real spanHeight: height

    // Names the shader reads
    readonly property real shape: form
    readonly property size itemSize: Qt.size(width, height)
    // Whole physical pixels: with a fractional scale the dots would come out uneven.
    readonly property real cell: Math.max(1, Math.round(dot * Screen.devicePixelRatio))

    // Qt.resolvedUrl: a plain string would be resolved against the file that uses Dither, not this one.
    fragmentShader: Qt.resolvedUrl("shaders/dither.frag.qsb")
}
