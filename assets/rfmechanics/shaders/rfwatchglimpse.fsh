#version 330 core
uniform sampler2D entityTex;
uniform vec3 clipMin;
uniform vec3 clipMax;
uniform float glimpseAlpha;
uniform vec3 glimpseColor;
uniform vec3 bandFrequency;
uniform vec2 brokenEdge;
uniform vec2 feetFade;
uniform vec2 topFade;
uniform float discardAlpha;
in vec2 uv;
in vec3 relativeWorld;
in float vertexAlpha;
out vec4 outColor;
void main() {
    // Geometry outside the CPU-checked viewing volume can never contribute a pixel.
    if (any(lessThan(relativeWorld, clipMin)) || any(greaterThan(relativeWorld, clipMax))) discard;
    float textureAlpha = texture(entityTex, uv).a * vertexAlpha;
    if (textureAlpha < 0.1) discard;
    vec3 p = (relativeWorld - clipMin) / max(clipMax - clipMin, vec3(0.001));
    // Broad interrupted bands keep the actual animated profile recognisable but incomplete.
    float band = sin(p.y * bandFrequency.y + p.x * bandFrequency.x + p.z * bandFrequency.z);
    float broken = smoothstep(brokenEdge.x, brokenEdge.y, band);
    float edge = smoothstep(feetFade.x, feetFade.y, p.y) * (1.0 - smoothstep(topFade.x, topFade.y, p.y));
    float a = glimpseAlpha * textureAlpha * broken * edge;
    if (a < discardAlpha) discard;
    outColor = vec4(glimpseColor, a);
}
