import QtQuick
import QtQuick.Controls.Basic

// Material 3 Expressive menu: surface container low, 16dp corners, soft shadow. Put MMenuItem children inside it.
// Declare it inside the item it belongs to (the theme is found through that item's window).
Menu {
    id: menu

    readonly property var theme: parent && parent.Window.window ? parent.Window.window.theme : null

    padding: 4
    modal: false
    focus: true
    closePolicy: Popup.CloseOnEscape | Popup.CloseOnPressOutside

    enter: Transition {
        ParallelAnimation {
            Anim { property: "opacity"; from: 0; to: 1; type: Anim.FastEffects }
            Anim { property: "scale"; from: 0.9; to: 1; type: Anim.FastSpatial }
        }
    }
    exit: Transition { NumberAnimation { property: "opacity"; from: 1; to: 0; duration: 80 } }

    background: Rectangle {
        implicitWidth: 240
        radius: 16
        color: menu.theme ? menu.theme.surfaceContainerLow : "#F8F2FA"

        Rectangle { // shadow, two translucent layers
            x: -1; y: 2; z: -1
            width: parent.width + 2
            height: parent.height + 1
            radius: 17
            color: "#000000"
            opacity: 0.10
        }
        Rectangle {
            x: 3; y: 6; z: -1
            width: parent.width - 6
            height: parent.height
            radius: 16
            color: "#000000"
            opacity: 0.06
        }
    }
}
