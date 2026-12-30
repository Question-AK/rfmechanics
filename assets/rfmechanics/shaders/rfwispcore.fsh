#version 330 core
uniform vec4 coreColor;
uniform float coreEdge;
in vec2 uv;
out vec4 outColor;
void main() {
    // Faces fade out toward their own edges, so three overlapping cubes read as one soft glow, not hard boxes.
    vec2 d = min(uv, 1.0 - uv);
    float alpha = coreColor.a * smoothstep(0.0, coreEdge, min(d.x, d.y));
    if (alpha < 0.002) discard;
    outColor = vec4(coreColor.rgb, alpha);
}
