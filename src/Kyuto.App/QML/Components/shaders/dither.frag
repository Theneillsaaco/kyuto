#version 440
// Ordered (Bayer 4x4) dithering between two theme colors. Kyuto.App.csproj compiles it on every build.

layout(location = 0) in vec2 qt_TexCoord0;
layout(location = 0) out vec4 fragColor;

layout(std140, binding = 0) uniform buf {
    mat4 qt_Matrix;
    float qt_Opacity;
    float cell;        // dot size, in physical pixels
    float radius;      // corner radius of the area
    float shape;       // 0: rounded rectangle, 1: only its corners, 2: cookie
    vec2 itemSize;
    float offsetY;     // where this item starts inside the gradient
    float spanHeight;  // height of the whole gradient
    vec4 colorA;
    vec4 colorB;
};

float bayer2(vec2 p) {
    p = floor(p);
    return fract(p.x / 2.0 + p.y * p.y * 0.75);
}

void main() {
    vec2 pos = qt_TexCoord0 * itemSize;
    vec2 half_ = itemSize * 0.5;
    vec2 p = pos - half_;

    float t;
    float alpha;
    if (shape > 1.5) {
        // Material 3 Expressive "9-sided cookie": a circle with a soft wave on its edge, filled diagonally.
        float outer = min(half_.x, half_.y);
        float edge = outer * (0.93 + 0.07 * cos(9.0 * atan(p.x, -p.y)));
        alpha = clamp(edge - length(p) + 0.5, 0.0, 1.0);
        t = clamp((qt_TexCoord0.x + qt_TexCoord0.y) * 0.5, 0.0, 1.0);
    } else {
        float r = min(radius, min(half_.x, half_.y));
        vec2 q = abs(p) - half_ + r;
        float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
        alpha = clamp(0.5 - d, 0.0, 1.0);
        if (shape > 0.5)
            alpha = 1.0 - alpha;
        t = clamp((offsetY + pos.y) / max(spanHeight, 1.0), 0.0, 1.0);
    }

    vec2 dot_ = gl_FragCoord.xy / max(cell, 1.0);
    float threshold = bayer2(0.5 * dot_) * 0.25 + bayer2(dot_) + 1.0 / 32.0;
    fragColor = mix(colorA, colorB, step(threshold, smoothstep(0.0, 1.0, t))) * alpha * qt_Opacity;
}
