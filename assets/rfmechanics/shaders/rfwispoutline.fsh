#version 330 core
uniform sampler2D entityTex;
uniform vec3 clipMin;
uniform vec3 clipMax;
uniform float glimpseAlpha;
uniform vec3 glimpseColor;
uniform float discardAlpha;
// 1 stencil shape (colour masked), 2 stencil outline, 3 rim fallback.
uniform int outlineMode;
uniform float outlineRim;
uniform vec3 eyePosition;
in vec2 uv;
in vec3 relativeWorld;
in float vertexAlpha;
out vec4 outColor;
void main() {
    // Derivatives before any discard: they are undefined in non-uniform control flow.
    vec3 facing = normalize(cross(dFdx(relativeWorld), dFdy(relativeWorld)));
    // Geometry outside the CPU-checked viewing volume can never contribute a pixel.
    if (any(lessThan(relativeWorld, clipMin)) || any(greaterThan(relativeWorld, clipMax))) discard;
    float textureAlpha = texture(entityTex, uv).a * vertexAlpha;
    if (textureAlpha < 0.1) discard;
    if (outlineMode == 1) { outColor = vec4(0.0); return; }
    float a = glimpseAlpha;
    if (outlineMode == 3) a *= smoothstep(outlineRim, 1.0, 1.0 - abs(dot(facing, normalize(eyePosition - relativeWorld))));
    if (a < discardAlpha) discard;
    outColor = vec4(glimpseColor, a);
}
