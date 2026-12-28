.pragma library

// Duration in ms and bezier curve of each Anim.Type, in the order of the enum. Qt wants the curve in groups of six
// numbers: two control points and the end point (1, 1). A library is loaded once and shared by every animation.
const specs = [
    { duration: 300, curve: [0.2, 0.0, 0.0, 1.0, 1.0, 1.0] },    // Standard
    { duration: 500, curve: [0.05, 0.7, 0.1, 1.0, 1.0, 1.0] },   // Emphasized
    { duration: 350, curve: [0.42, 1.67, 0.21, 0.90, 1.0, 1.0] }, // FastSpatial
    { duration: 500, curve: [0.38, 1.21, 0.22, 1.00, 1.0, 1.0] }, // DefaultSpatial
    { duration: 650, curve: [0.39, 1.29, 0.35, 0.98, 1.0, 1.0] }, // SlowSpatial
    { duration: 150, curve: [0.31, 0.94, 0.34, 1.00, 1.0, 1.0] }, // FastEffects
    { duration: 200, curve: [0.34, 0.80, 0.34, 1.00, 1.0, 1.0] }, // DefaultEffects
    { duration: 300, curve: [0.34, 0.88, 0.34, 1.00, 1.0, 1.0] }  // SlowEffects
]

function spec(type) { return specs[Math.max(0, Math.min(type, specs.length - 1))] }
