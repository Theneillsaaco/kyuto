import QtQuick
import QtQuick.Layouts
import QtQuick.Controls.Basic

// The position of the track, the wavy slider that moves it and the length. playback is the PlaybackViewModel.
RowLayout {
    id: root

    required property var playback
    required property var theme

    function clock(seconds) {
        const total = Math.max(0, Math.floor(seconds))
        return Math.floor(total / 60) + ":" + String(total % 60).padStart(2, "0")
    }

    component Time: Label {
        color: root.theme.inkSurfaceVariant
        font.pixelSize: 12
        font.features: ({ "tnum": 1 }) // digits of the same width, so the bar does not wobble
    }

    spacing: 8

    Time { text: root.playback.positionText }
    MSlider {
        Layout.fillWidth: true
        from: 0
        to: Math.max(1, root.playback.duration)
        value: root.playback.position
        enabled: root.playback.isLoaded && root.playback.duration > 0
        expressive: true
        playing: root.playback.isLoaded && !root.playback.paused && !root.playback.audioWaiting
        valueLabel: root.clock(value)
        hoverFormat: (v) => root.clock(v)
        onChangedByUser: (v) => root.playback.seek(v)
    }
    Time { text: root.playback.durationText }
}
