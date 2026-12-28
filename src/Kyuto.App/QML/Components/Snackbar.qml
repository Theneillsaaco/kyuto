import QtQuick
import QtQuick.Controls.Basic

// Material 3 snackbar: a short message (added to the queue, this track has no album...) and, with `action`, a button.
// It shows while `text` has something. Anchor it at the bottom centre; it rises above the playback bar.
Rectangle {
    id: root

    required property var theme
    property string text: ""
    property string action: ""
    readonly property bool shown: text.length > 0

    signal triggered()

    anchors.bottomMargin: shown ? 124 : 108
    width: Math.min(label.implicitWidth + 40 + (button.visible ? button.width : 0), parent.width - 48)
    height: 48
    radius: 16
    color: theme.inverseSurface
    opacity: shown ? 1 : 0
    visible: opacity > 0

    Behavior on opacity { NumberAnimation { duration: root.theme.durationShort3; easing.type: Easing.BezierSpline; easing.bezierCurve: root.theme.easingStandard } }
    Behavior on anchors.bottomMargin { NumberAnimation { duration: root.theme.durationMedium1; easing.type: Easing.BezierSpline; easing.bezierCurve: root.theme.easingEmphasizedDecelerate } }

    Label {
        id: label
        anchors.left: parent.left
        anchors.leftMargin: 20
        anchors.right: button.visible ? button.left : parent.right
        anchors.rightMargin: button.visible ? 4 : 20
        anchors.verticalCenter: parent.verticalCenter
        text: root.text
        color: root.theme.inverseOnSurface
        font.pixelSize: 14
        elide: Text.ElideRight
    }
    MButton {
        id: button
        visible: root.action.length > 0
        anchors.right: parent.right
        anchors.rightMargin: 8
        anchors.verticalCenter: parent.verticalCenter
        kind: "text"
        cPrimary: root.theme.inversePrimary
        text: root.action
        onClicked: root.triggered()
    }
}
