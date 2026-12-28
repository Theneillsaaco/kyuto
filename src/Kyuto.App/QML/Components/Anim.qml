import QtQuick
import "motion.js" as Motion

// Material 3 motion as one animation type, after the Anim of Caelestia but without its Tokens singleton: the
// numbers are the published M3 tokens. Spatial types move things (they overshoot a little, like a spring), effects
// types fade and recolor, Standard and Emphasized are the classic M3 curves.
//   Anim { target: item; property: "x"; to: 100; type: Anim.DefaultSpatial }
NumberAnimation {
    enum Type {
        Standard,
        Emphasized,
        FastSpatial,
        DefaultSpatial,
        SlowSpatial,
        FastEffects,
        DefaultEffects,
        SlowEffects
    }

    property int type: Anim.DefaultSpatial

    readonly property var spec: Motion.spec(type)

    duration: spec.duration
    easing.type: Easing.BezierSpline
    easing.bezierCurve: spec.curve
}
