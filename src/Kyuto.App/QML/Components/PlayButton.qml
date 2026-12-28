import QtQuick

// The play / pause button: a circle that turns into a rounded square while the music plays.
MIconButton {
    id: root

    required property var playback
    readonly property var i18n: Window.window ? Window.window.i18n : null
    readonly property bool playing: playback.isLoaded && !playback.paused

    glyph: playing ? "pause" : "play"
    tip: i18n ? i18n.t(playing ? "tip.pause" : "tip.play") : ""
    filled: true
    square: playing
    onClicked: playback.toggle()
}
