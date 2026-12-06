#version 400 core
layout(location = 0) in vec3 aPos;
layout (location = 1) in vec2 aTexCoord;
layout (location = 2) in vec3 aNormal;
layout (location = 3) in vec4 aJointIDs;
layout (location = 4) in vec4 aWeights;

out vec3 FragPos;
out vec4 FragPosLightSpace;
out vec2 TexCoord;
out vec3 Normal;

uniform mat4 model;
uniform mat4 view;
uniform mat4 projection;
uniform mat4 lightSpaceMatrix;

const int MAX_JOINTS = 100;
uniform mat4 jointTransforms[MAX_JOINTS];
uniform int jointCount;

const int MAX_WEIGHTS = 4;

void main()
{
    vec4 localPosition = vec4(aPos, 1.0);
    vec3 localNormal = aNormal;

    float totalWeight = dot(aWeights, vec4(1.0));
    if (totalWeight > 0.0001)
    {
        vec4 skinnedPosition = vec4(0.0);
        vec3 skinnedNormal = vec3(0.0);
        float validWeight = 0.0;

        for (int i = 0; i < MAX_WEIGHTS; ++i)
        {
            int jointID = int(round(aJointIDs[i]));
            float weight = aWeights[i];

            if (weight > 0.0 && jointID >= 0 && jointID < jointCount)
            {
                skinnedPosition += (jointTransforms[jointID] * vec4(aPos, 1.0)) * weight;
                skinnedNormal += mat3(jointTransforms[jointID]) * aNormal * weight;
                validWeight += weight;
            }
        }

        if (validWeight > 0.0001)
        {
            localPosition = skinnedPosition / validWeight;
            localNormal = normalize(skinnedNormal / validWeight);
        }
    }

    vec4 worldPosition = model * localPosition;
    vec3 worldNormal = mat3(transpose(inverse(model))) * localNormal;

    gl_Position =  projection * view * worldPosition;
    FragPos = vec3(worldPosition);
    FragPosLightSpace = lightSpaceMatrix * worldPosition;

    TexCoord = aTexCoord;
    Normal = worldNormal;
}