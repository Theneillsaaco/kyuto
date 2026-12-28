import QtQuick

// The keyboard of the main window (ShortcutsDialog lists it for the user). The single keys (space, M, the arrows, ?)
// stay out of the way while a text field has the focus or the settings are open.
Item {
    id: root

    required property var playback
    required property var nav
    required property var settings
    required property var help
    required property var searchField

    readonly property var win: Window.window
    readonly property bool singleKeys: win !== null && !win.typing && !settings.visible

    // Escape leaves the maximized player.
    Shortcut {
        sequence: "Esc"
        enabled: root.win !== null && root.win.lyricsFull && !root.settings.opened
        onActivated: root.win.lyricsFull = false
    }
    Shortcut {
        sequence: "Esc"
        enabled: root.win !== null && root.win.playerMode === "full" && !root.settings.opened && !root.win.lyricsFull
        onActivated: root.win.playerMode = "page"
    }
    Shortcut {
        sequence: "Alt+Left"
        enabled: root.win !== null && !root.win.miniWindow
        onActivated: root.win.goBack()
    }
    Shortcut {
        sequence: "Ctrl+M"
        onActivated: root.win.toggleMini()
    }
    Shortcut {
        sequence: "Ctrl+Shift+F"
        enabled: root.win !== null && !root.win.miniWindow
        onActivated: root.win.lyricsFull = !root.win.lyricsFull
    }
    Shortcut {
        sequence: "Space"
        enabled: root.singleKeys
        onActivated: root.playback.toggle()
    }
    Shortcut {
        sequence: "Ctrl+Right"
        onActivated: root.playback.next()
    }
    Shortcut {
        sequence: "Ctrl+Left"
        onActivated: root.playback.previous()
    }
    Shortcut {
        sequence: "Ctrl+F"
        onActivated: { root.searchField.forceActiveFocus(); root.searchField.selectAll() }
    }
    Shortcut {
        sequence: "Ctrl+L"
        onActivated: root.win.queueOpen = !root.win.queueOpen
    }
    Shortcut {
        sequence: "Ctrl+Shift+L"
        onActivated: root.win.lyricsOpen = !root.win.lyricsOpen
    }
    Shortcut {
        sequence: "Ctrl+,"
        enabled: root.win !== null && !root.win.miniWindow
        onActivated: root.settings.open()
    }

    Shortcut {
        sequence: "Left"
        enabled: root.singleKeys && root.playback.isLoaded
        onActivated: root.playback.seek(Math.max(0, root.playback.position - 5))
    }
    Shortcut {
        sequence: "Right"
        enabled: root.singleKeys && root.playback.isLoaded
        onActivated: root.playback.seek(Math.min(root.playback.duration, root.playback.position + 5))
    }
    Shortcut {
        sequence: "Ctrl+Up"
        onActivated: root.playback.setVolume(Math.min(100, root.playback.volume + 5))
    }
    Shortcut {
        sequence: "Ctrl+Down"
        onActivated: root.playback.setVolume(Math.max(0, root.playback.volume - 5))
    }
    Shortcut {
        sequence: "M"
        enabled: root.singleKeys
        onActivated: root.win.toggleMute()
    }
    // Reload the page on screen (Home, an album, an artist...).
    Shortcut {
        sequence: "F5"
        onActivated: root.nav.retry()
    }
    Shortcut {
        sequences: ["?", "Shift+/"]
        enabled: root.singleKeys
        onActivated: root.help.open()
    }
}
