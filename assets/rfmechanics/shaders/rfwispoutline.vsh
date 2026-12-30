#version 330 core
layout(location = 0) in vec3 vertexPosition;
layout(location = 1) in vec2 uvIn;
layout(location = 2) in vec4 colorIn;
layout(location = 5) in int jointId;
layout(std140) uniform WatchAnimation { mat4 joints[230]; };
uniform mat4 projectionMatrix;
uniform mat4 viewMatrix;
uniform mat4 modelMatrix;
uniform int jointCount;
uniform vec3 outlineCentre;
uniform float outlinePush;
// x amplitude, y speed, z spatial frequency.
uniform vec3 outlineWave;
uniform float outlineTime;
out vec2 uv;
out vec3 relativeWorld;
out float vertexAlpha;
void main() {
    int joint = clamp(jointId, 0, max(0, jointCount - 1));
    vec4 world = modelMatrix * joints[joint] * vec4(vertexPosition, 1.0);
    vec3 away = world.xyz - outlineCentre;
    float reach = length(away);
    vec3 outward = reach > 0.0001 ? away / reach : vec3(0.0, 1.0, 0.0);
    // The mesh has no normals, so the outline grows away from the body centre instead of along them.
    float push = outlinePush + outlineWave.x * sin(outlineTime * outlineWave.y + dot(away, vec3(1.0, 1.7, 0.6)) * outlineWave.z);
    world.xyz += outward * push;
    relativeWorld = world.xyz;
    uv = uvIn;
    vertexAlpha = colorIn.a;
    gl_Position = projectionMatrix * viewMatrix * world;
}
