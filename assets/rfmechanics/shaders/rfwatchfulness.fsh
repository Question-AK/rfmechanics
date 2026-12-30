#version 330 core
uniform vec4 ellipseA;
uniform vec2 edgeA;
uniform vec4 ellipseB;
uniform vec2 edgeB;
uniform float weightB;
uniform float discardAlpha;
in vec2 uv;
in vec4 color;
out vec4 outColor;
void main() {
    vec2 p = uv * 2.0 - 1.0;
    float a = 1.0 - smoothstep(edgeA.x, edgeA.y, length((p - ellipseA.xy) / ellipseA.zw));
    float b = 1.0 - smoothstep(edgeB.x, edgeB.y, length((p - ellipseB.xy) / ellipseB.zw));
    float alpha = color.a * max(a, b * weightB);
    if (alpha < discardAlpha) discard;
    outColor = vec4(color.rgb, alpha);
}
