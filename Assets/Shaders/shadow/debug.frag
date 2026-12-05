#version 400 core

out vec4 FragColor;

in vec2 texCoord;

uniform sampler2D depthMap;

void main()
{
    float depth = texture(depthMap, texCoord).r;
    FragColor = vec4(vec3(depth), 1.0);
}