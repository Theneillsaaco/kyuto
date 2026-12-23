import QtQuick

// The color roles of the current Material 3 scheme, one property per role. tokensJson is what the
// ThemeViewModel provides: a JSON object of "#rrggbb" strings. Until it arrives, and for any role it lacks,
// the light Tonal spot defaults below are used. Everything else in the UI reads these through the window:
// Window.window.theme (leaf components) or a theme property that Main.qml passes down (pages and dialogs).
//
// The "on" roles of Material (onSurface, onPrimary...) are called inkSurface, inkPrimary... here. Qt 6.12 reads a
// property named on<Uppercase> as a signal handler: its value was always black, which made every text and icon
// black (it only looked right on light surfaces). The keys of the JSON keep Material's names.
//
// Motion and type tokens are at the end. Do not name a token on<Uppercase> either.
QtObject {
    id: root

    property string tokensJson: ""
    // Google Sans ships in Fonts/ (Main.qml loads it); the window hands it down to every Label and control.
    readonly property string fontFamily: "Google Sans"

    // A choice in Settings applies at once: every step of a fade re-evaluates all the roles and every binding that
    // reads them, which feels slow after a click. Only a new cover (glide) fades from the old scheme to the new one.
    property bool glide: false
    // `blend` runs 0 -> 1 while it changes; every role is the mix of the old and the new value.
    property var tokens: ({})
    property var previousTokens: ({})
    property real blend: 1

    function parse(json) {
        try { return json.length > 0 ? JSON.parse(json) : ({}) } catch (e) { return ({}) }
    }
    function mix(from, to, t) {
        const a = Qt.color(from), b = Qt.color(to)
        return Qt.rgba(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, 1)
    }
    function role(name, fallback) {
        const value = tokens[name] ? tokens[name] : fallback
        if (blend >= 1)
            return value
        const old = previousTokens[name] ? previousTokens[name] : fallback
        return mix(old, value, blend)
    }

    onTokensJsonChanged: {
        const next = parse(tokensJson)
        const first = Object.keys(tokens).length === 0
        if (!first && glide) {
            // Start from what is on screen right now, in case a change interrupts another one.
            const shown = ({})
            for (const key in next)
                shown[key] = String(role(key, next[key]))
            previousTokens = shown
        }
        tokens = next
        fade.stop()
        if (first || !glide) {
            blend = 1
        } else {
            blend = 0
            fade.start()
        }
    }

    readonly property NumberAnimation fadeAnimation: NumberAnimation {
        id: fade
        target: root
        property: "blend"
        from: 0
        to: 1
        duration: 320
        easing.type: Easing.OutCubic
    }

    readonly property color background: role("background", "#fdf7ff")
    readonly property color surface: role("surface", "#fdf7ff")
    readonly property color surfaceDim: role("surfaceDim", "#ded8e0")
    readonly property color surfaceBright: role("surfaceBright", "#fdf7ff")
    readonly property color surfaceContainerLowest: role("surfaceContainerLowest", "#ffffff")
    readonly property color surfaceContainerLow: role("surfaceContainerLow", "#f8f2fa")
    readonly property color surfaceContainer: role("surfaceContainer", "#f2ecf4")
    readonly property color surfaceContainerHigh: role("surfaceContainerHigh", "#ece6ee")
    readonly property color surfaceContainerHighest: role("surfaceContainerHighest", "#e6e0e9")
    readonly property color surfaceVariant: role("surfaceVariant", "#e7e0eb")
    readonly property color surfaceTint: role("surfaceTint", "#65558f")
    readonly property color inkBackground: role("onBackground", "#1d1b20")
    readonly property color inkSurface: role("onSurface", "#1d1b20")
    readonly property color inkSurfaceVariant: role("onSurfaceVariant", "#49454e")
    readonly property color outline: role("outline", "#7a757f")
    readonly property color outlineVariant: role("outlineVariant", "#cac4cf")
    readonly property color inverseSurface: role("inverseSurface", "#322f35")
    readonly property color inverseOnSurface: role("inverseOnSurface", "#f5eff7")
    readonly property color inversePrimary: role("inversePrimary", "#cfbdfe")
    readonly property color scrim: role("scrim", "#000000")
    readonly property color shadow: role("shadow", "#000000")
    readonly property color primary: role("primary", "#65558f")
    readonly property color inkPrimary: role("onPrimary", "#ffffff")
    readonly property color primaryContainer: role("primaryContainer", "#e9ddff")
    readonly property color inkPrimaryContainer: role("onPrimaryContainer", "#4d3d75")
    readonly property color secondary: role("secondary", "#625b71")
    readonly property color inkSecondary: role("onSecondary", "#ffffff")
    readonly property color secondaryContainer: role("secondaryContainer", "#e8def8")
    readonly property color inkSecondaryContainer: role("onSecondaryContainer", "#4a4458")
    readonly property color tertiary: role("tertiary", "#7e5260")
    readonly property color inkTertiary: role("onTertiary", "#ffffff")
    readonly property color tertiaryContainer: role("tertiaryContainer", "#ffd9e3")
    readonly property color inkTertiaryContainer: role("onTertiaryContainer", "#633b48")
    readonly property color error: role("error", "#ba1a1a")
    readonly property color inkError: role("onError", "#ffffff")
    readonly property color errorContainer: role("errorContainer", "#ffdad6")
    readonly property color inkErrorContainer: role("onErrorContainer", "#93010a")
    readonly property color inkPrimaryFixed: role("onPrimaryFixed", "#201047")
    readonly property color inkPrimaryFixedVariant: role("onPrimaryFixedVariant", "#4d3d75")
    readonly property color inkSecondaryFixed: role("onSecondaryFixed", "#1e192b")
    readonly property color inkSecondaryFixedVariant: role("onSecondaryFixedVariant", "#4a4458")
    readonly property color inkTertiaryFixed: role("onTertiaryFixed", "#31101d")
    readonly property color inkTertiaryFixedVariant: role("onTertiaryFixedVariant", "#633b48")
    readonly property color primaryFixed: role("primaryFixed", "#e9ddff")
    readonly property color primaryFixedDim: role("primaryFixedDim", "#cfbdfe")
    readonly property color secondaryFixed: role("secondaryFixed", "#e8def8")
    readonly property color secondaryFixedDim: role("secondaryFixedDim", "#cbc2db")
    readonly property color tertiaryFixed: role("tertiaryFixed", "#ffd9e3")
    readonly property color tertiaryFixedDim: role("tertiaryFixedDim", "#efb8c8")

    // ---- motion (Material 3 duration and easing tokens) ----
    // Use them as: duration: theme.durationMedium1
    //              easing.type: Easing.BezierSpline; easing.bezierCurve: theme.easingStandard
    // Qt wants the curve in groups of six numbers (two control points and the end point 1,1).
    readonly property int durationShort1: 50
    readonly property int durationShort2: 100
    readonly property int durationShort3: 150
    readonly property int durationShort4: 200
    readonly property int durationMedium1: 250
    readonly property int durationMedium2: 300
    readonly property int durationMedium3: 350
    readonly property int durationMedium4: 400
    readonly property int durationLong1: 450
    readonly property int durationLong2: 500

    readonly property var easingStandard: [0.2, 0.0, 0.0, 1.0, 1.0, 1.0]
    readonly property var easingStandardDecelerate: [0.0, 0.0, 0.0, 1.0, 1.0, 1.0]
    readonly property var easingStandardAccelerate: [0.3, 0.0, 1.0, 1.0, 1.0, 1.0]
    readonly property var easingEmphasizedDecelerate: [0.05, 0.7, 0.1, 1.0, 1.0, 1.0]
    readonly property var easingEmphasizedAccelerate: [0.3, 0.0, 0.8, 0.15, 1.0, 1.0]

    // ---- shape scale (Material 3 Expressive corner radii; "full" is height / 2) ----
    readonly property int cornerExtraSmall: 4
    readonly property int cornerSmall: 8
    readonly property int cornerMedium: 12
    readonly property int cornerLarge: 16
    readonly property int cornerLargeIncreased: 20
    readonly property int cornerExtraLarge: 28
    readonly property int cornerExtraLargeIncreased: 32
    readonly property int cornerExtraExtraLarge: 48

    // ---- type scale (Material 3 sizes, in pixels). Emphasized text uses the same sizes, heavier. ----
    readonly property int typeDisplaySmall: 36
    readonly property int typeHeadlineMedium: 28
    readonly property int typeHeadlineSmall: 24
    readonly property int typeTitleLarge: 22
    readonly property int typeTitleMedium: 16
    readonly property int typeTitleSmall: 14
    readonly property int typeBodyLarge: 16
    readonly property int typeBodyMedium: 14
    readonly property int typeBodySmall: 12
    readonly property int typeLabelLarge: 14
    readonly property int typeLabelMedium: 12
    readonly property int typeLabelSmall: 11
}
