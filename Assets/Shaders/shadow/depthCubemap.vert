#version 400 core

layout(location = 0) in vec3 aPos;
layout(location = 3) in vec4 aJointIDs;
layout(location = 4) in vec4 aWeights;

uniform mat4 model;
uniform mat4 shadowMatrix;

const int MAX_JOINTS = 100;
uniform mat4 jointTransforms[MAX_JOINTS];
uniform int jointCount;
const int MAX_WEIGHTS = 4;

out vec3 worldPos;

vec4 SkinnedPosition()
{
    vec4 localPosition = vec4(aPos, 1.0);
    float totalWeight = dot(aWeights, vec4(1.0));
    if (totalWeight > 0.0001)
    {
        vec4 skinnedPosition = vec4(0.0);
        float validWeight = 0.0;

        for (int i = 0; i < MAX_WEIGHTS; ++i)
        {
            int jointID = int(round(aJointIDs[i]));
            float weight = aWeights[i];
            if (weight > 0.0 && jointID >= 0 && jointID < jointCount)
            {
                skinnedPosition += (jointTransforms[jointID] * vec4(aPos, 1.0)) * weight;
                validWeight += weight;
            }
        }

        if (validWeight > 0.0001)
            localPosition = skinnedPosition / validWeight;
    }
    return localPosition;
}

void main()
{
    vec4 worldPosition = model * SkinnedPosition();
    worldPos = worldPosition.xyz;
    gl_Position = shadowMatrix * worldPosition;
}