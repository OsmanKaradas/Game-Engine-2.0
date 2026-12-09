#version 400 core

out vec4 FragColor;

in vec3 FragPos;
in vec4 FragPosLightSpace;

in vec2 TexCoord;
in vec3 Normal;

struct Material {
    sampler2D diffuse;
    sampler2D specular;

    float shininess;
    bool useTexture;
};

struct DirectionalLight {
    vec3 direction;

    vec3 ambient;
    vec3 diffuse;
    vec3 specular;

    bool castShadow;
    bool isActive;
};

struct PointLight {
    vec3 position;

    vec3 ambient;
    vec3 diffuse;
    vec3 specular;

    float constant;
    float linear;
    float quadratic;

    bool castShadow;
    bool isActive;
};

struct SpotLight {
    vec3 position;
    vec3 direction;

    vec3 ambient;
    vec3 diffuse;
    vec3 specular;

    float constant;
    float linear;
    float quadratic;

    float innerCutOff;
    float outerCutOff;

    bool castShadow;
    bool isActive;
};

uniform vec3 viewPos;

uniform Material material;

uniform DirectionalLight directionalLight;

const int NR_POINT_LIGHTS = 20;
uniform int pointLightsCount;
uniform PointLight pointLights[NR_POINT_LIGHTS];

const int NR_SPOT_LIGHTS = 20;
uniform int spotLightsCount;
uniform SpotLight spotLights[NR_SPOT_LIGHTS];

uniform float farPlane;

uniform sampler2D dirShadowTexture;

const int NR_SHADOWS = 5;
uniform samplerCubeArray pointShadowTexture;

uniform sampler2DArray spotShadowTexture;
uniform mat4 spotLightSpaceMatrices[NR_SHADOWS];

uniform float Bias;
uniform int Samples;
uniform float Radius;

float rand(vec2 co) {
    return fract(sin(dot(co.xy, vec2(12.9898,78.233))) * 43758.5453);
}

const vec2 poissonDisk[16] = vec2[](
    vec2(-0.94201624, -0.39906216),
    vec2( 0.94558609, -0.76890725),
    vec2(-0.09418410, -0.92938870),
    vec2( 0.34495938,  0.29387760),

    vec2(-0.91588581,  0.45771432),
    vec2(-0.81544232, -0.87912464),
    vec2(-0.38277543,  0.27676845),
    vec2( 0.97484398,  0.75648379),

    vec2( 0.44323325, -0.97511554),
    vec2( 0.53742981, -0.47373420),
    vec2(-0.26496911, -0.41893023),
    vec2( 0.79197514,  0.19090188),

    vec2(-0.24188840,  0.99706507),
    vec2(-0.81409955,  0.91437590),
    vec2( 0.19984126,  0.78641367),
    vec2( 0.14383161, -0.14100790)
);

vec3 offsets[25] = vec3[]
(
    vec3(0, 0, 0),    vec3(0, 1, 1),    vec3(0, -1, 1),
    vec3(0, -1, -1),  vec3(0, 1, -1),   vec3(0, 0, -1),
    vec3(0, 0, 1),    vec3(0, -1, 0),   vec3(0, 1, 0),

    vec3(1, 0, 0),                      vec3(1, -1, 1),
    vec3(1, -1, -1),  vec3(1, 1, -1),   vec3(1, 0, -1),
    vec3(1, 0, 1),    vec3(1, -1, 0),   vec3(1, 1, 0),

    vec3(-1, 0, 0),   vec3(-1, 1, 1),   vec3(-1, -1, -1),
                      vec3(-1, 1, 0),   vec3(-1, 0, -1),
    vec3(-1, 0, 1),   vec3(-1, -1, 0),  vec3(-1, 1, 0)

);

float shadowCalc(int index, vec3 lightPos)
{
    if(!pointLights[index].castShadow || !pointLights[index].isActive) return 0.0f;

    vec3 fragToLight = FragPos - lightPos;

    float shadow = 0.0;
    float bias = Bias;
    int samples = Samples;
    float radius = Radius;

    radius *= clamp(length(viewPos - FragPos), 0.2, 6);
    for(int i = 0; i < samples; ++i) {
        float depth = texture(pointShadowTexture, vec4(fragToLight + offsets[i] * radius, index)).r;
        depth *= farPlane;
        shadow += (depth + bias < length(fragToLight)) ? 1.0 : 0.0;
    }

    return shadow / float(samples);
}

float CalculateDirShadow(vec3 normal, vec3 lightDir)
{
    if(!directionalLight.castShadow || !directionalLight.isActive) return 0.0f;

    vec3 projCoords = FragPosLightSpace.xyz / FragPosLightSpace.w;
    projCoords = projCoords * 0.5 + 0.5;

    if (projCoords.z > 1.0 ||
        projCoords.x < 0.0 || projCoords.x > 1.0 ||
        projCoords.y < 0.0 || projCoords.y > 1.0)
    {
        return 0.0;
    }

    // Slope-scaled bias
    float cosTheta = max(dot(normal, lightDir), 0.0);

    float bias = max(
        0.01 * (1.0 - cosTheta),
        0.001
    );

    // Shadow map texel size
    vec2 texelSize = 1.0 / vec2(textureSize(dirShadowTexture, 0));

    // Rotation angle
    float angle = rand(gl_FragCoord.xy) * 6.2831853;

    mat2 rotation = mat2(
        cos(angle), -sin(angle),
        sin(angle),  cos(angle)
    );

    // PCF settings
    float shadow = 0.0;

    const int SAMPLE_COUNT = 16;

    float radius = 2.0;

    for (int i = 0; i < SAMPLE_COUNT; i++)
    {
        vec2 offset = rotation * poissonDisk[i];

        vec2 sampleCoords =
            projCoords.xy + offset * texelSize * radius;

        // Ignore samples outside the shadow map
        if (sampleCoords.x < 0.0 || sampleCoords.x > 1.0 ||
            sampleCoords.y < 0.0 || sampleCoords.y > 1.0)
        {
            continue;
        }

        float closestDepth = texture(
            dirShadowTexture,
            sampleCoords
        ).r;

        shadow += (projCoords.z - bias > closestDepth) ? 1.0 : 0.0;
    }

    return shadow / float(SAMPLE_COUNT);
}

// Match the center of the nearest cubemap texel selected by texture().
vec3 PointShadowTexelDirection(vec3 direction, float mapSize)
{
    vec3 a = abs(direction);
    vec2 coord;
    int face;
    if (a.x >= a.y && a.x >= a.z)
    {
        face = direction.x >= 0.0 ? 0 : 1;
        coord = vec2(face == 0 ? -direction.z : direction.z, -direction.y) / a.x;
    }
    else if (a.y >= a.z)
    {
        face = direction.y >= 0.0 ? 2 : 3;
        coord = vec2(direction.x, face == 2 ? direction.z : -direction.z) / a.y;
    }
    else
    {
        face = direction.z >= 0.0 ? 4 : 5;
        coord = vec2(face == 4 ? direction.x : -direction.x, -direction.y) / a.z;
    }

    vec2 texel = clamp(floor((coord * 0.5 + 0.5) * mapSize),
                       vec2(0.0), vec2(mapSize - 1.0));
    coord = 2.0 * (texel + 0.5) / mapSize - 1.0;

    if (face == 0) return normalize(vec3(1.0, -coord.y, -coord.x));
    if (face == 1) return normalize(vec3(-1.0, -coord.y, coord.x));
    if (face == 2) return normalize(vec3(coord.x, 1.0, coord.y));
    if (face == 3) return normalize(vec3(coord.x, -1.0, -coord.y));
    if (face == 4) return normalize(vec3(coord.x, -coord.y, 1.0));
    return normalize(vec3(-coord.x, -coord.y, -1.0));
}

float CalculatePointShadow(int lightIndex, int shadowIndex, vec3 lightPos, vec3 normal, vec3 planeNormal)
{
    if(!pointLights[lightIndex].castShadow || !pointLights[lightIndex].isActive) return 0.0f;

    vec3 fragToLight = FragPos - lightPos;
    float currentDepth = length(fragToLight);

    if (currentDepth >= farPlane)
        return 0.0;

    vec3 sampleDir = normalize(fragToLight);

    vec3 lightVec = lightPos - FragPos;
    vec3 lightDirection = normalize(lightVec);

    float cosTheta = clamp(dot(normal, lightDirection), 0.0, 1.0);
    float bias = max(Bias * (1.0 - cosTheta), Bias / 100.0);

    float mapSize = float(textureSize(pointShadowTexture, 0).x);
    float slope = sqrt(max(1.0 - cosTheta * cosTheta, 0.0)) / max(cosTheta, 0.05);
    float fallbackBias = max(bias, 0.75 * currentDepth * (2.0 / mapSize) * slope);
    float radius = Radius;

    int samples = Radius == 0.0 && Samples > 0 ? 1 : Samples;
    float shadow = 0.0;

    vec3 up = abs(sampleDir.y) < 0.999
        ? vec3(0.0, 1.0, 0.0)
        : vec3(1.0, 0.0, 0.0);

    vec3 tangent = normalize(cross(up, sampleDir));
    vec3 bitangent = cross(sampleDir, tangent);

    float randomAngle = rand(sampleDir.xy) * 6.2831853;

    for (int i = 0; i < samples; i++)
    {
        float r = sqrt(rand(sampleDir.xy + float(i))) * radius;
        float a = (float(i) / float(samples)) * 6.2831853
                + randomAngle;

        vec2 offset = r * vec2(cos(a), sin(a));

        vec3 direction = normalize(
            sampleDir +
            tangent * offset.x +
            bitangent * offset.y
        );

        float closestDepth = texture(
            pointShadowTexture,
            vec4(direction, float(shadowIndex))
        ).r * farPlane;

        // Compare against the local receiver plane at the texel's ray. This
        // avoids treating a sloped surface as an occluder at its neighbor texel.
        vec3 texelDirection = PointShadowTexelDirection(direction, mapSize);
        float denominator = dot(planeNormal, texelDirection);
        float receiverDepth = currentDepth;
        float sampleBias = fallbackBias;
        if (abs(denominator) > 0.05)
        {
            float planeDepth = dot(planeNormal, fragToLight) / denominator;
            if (planeDepth > 0.0 && planeDepth < farPlane)
            {
                receiverDepth = planeDepth;
                sampleBias = bias;
            }
        }

        shadow += receiverDepth - sampleBias > closestDepth ? 1.0 : 0.0;
    }

    return shadow / float(samples);
}

float CalculateSpotShadow(int lightIndex, int shadowIndex, vec3 normal, vec3 lightDir)
{
    if(!spotLights[lightIndex].castShadow || !spotLights[lightIndex].isActive) return 0.0f;

    vec4 fragPosLightSpace =
        spotLightSpaceMatrices[shadowIndex] * vec4(FragPos, 1.0);

    vec3 projCoords = fragPosLightSpace.xyz / fragPosLightSpace.w;
    projCoords = projCoords * 0.5 + 0.5;

    if (projCoords.z > 1.0 ||
        projCoords.x < 0.0 || projCoords.x > 1.0 ||
        projCoords.y < 0.0 || projCoords.y > 1.0)
        return 0.0;

    float currentDepth = projCoords.z;

    float cosTheta = max(dot(normal, lightDir), 0.0);
    float bias = max(0.005 * (1.0 - cosTheta), 0.0005);

    vec2 texelSize = 1.0 / vec2(textureSize(spotShadowTexture, 0).xy);

    float shadow = 0.0;
    int samples = 8;
    float radius = 0.2;

    float randomAngle = rand(projCoords.xy) * 6.2831853;

    for (int i = 0; i < samples; i++)
    {
        float r = sqrt(rand(projCoords.xy + float(i))) * radius;
        float a = (float(i) / float(samples)) * 6.2831853
                + randomAngle;

        vec2 offset = r * vec2(cos(a), sin(a)) * texelSize;

        float closestDepth = texture(
            spotShadowTexture,
            vec3(projCoords.xy + offset, float(shadowIndex))
        ).r;

        shadow += currentDepth - bias > closestDepth ? 1.0 : 0.0;
    }

    return shadow / float(samples);
}

vec3 CalculateDirectionalLight(vec3 normal, vec3 viewDir)
{
    if(!directionalLight.isActive) return vec3(0.0f);

    vec3 lightDir = normalize(-directionalLight.direction);
    float diff = max(dot(normal, lightDir), 0.0);
    vec3 reflectDir = reflect(-lightDir, normal);
    float spec = pow(max(dot(viewDir, reflectDir), 0.0), material.shininess);

    vec3 diffuseColor = material.useTexture ? texture(material.diffuse, TexCoord).rgb : vec3(1.0);
    vec3 specularColor = material.useTexture ? texture(material.specular, TexCoord).rgb : vec3(1.0);

    vec3 ambient  = directionalLight.ambient  * diffuseColor;
    vec3 diffuse  = directionalLight.diffuse  * diff * diffuseColor;
    vec3 specular  = directionalLight.specular * spec * specularColor;

    float shadow = directionalLight.castShadow ? CalculateDirShadow(normal, lightDir) : 0.0;

    return ambient + (1.0 - shadow) * (diffuse + specular);
}

vec3 CalculatePointLight(PointLight light, vec3 normal, vec3 viewDir, float shadow)
{
    if(!light.isActive) return vec3(0.0f);

    vec3 toLight = light.position - FragPos;
    float distance = length(toLight);
    vec3 lightDir = normalize(toLight);
    vec3 reflectDir = reflect(-lightDir, normal);

    float attenuation = 1.0 / (light.constant + light.linear * distance + light.quadratic * (distance * distance));

    float diff = max(dot(normal, lightDir), 0.0);
    float spec = pow(max(dot(viewDir, reflectDir), 0.0), material.shininess);

    vec3 diffuseColor = material.useTexture ? texture(material.diffuse, TexCoord).rgb : vec3(1.0);
    vec3 specularColor = material.useTexture ? texture(material.specular, TexCoord).rgb : vec3(1.0);

    vec3 ambient  = light.ambient  * diffuseColor;
    vec3 diffuse  = light.diffuse  * diff * diffuseColor;
    vec3 specular  = light.specular * spec * specularColor;

    return (ambient + (1.0 - shadow) * (diffuse + specular)) * attenuation;
}

vec3 CalculateSpotLight(SpotLight light, vec3 normal, vec3 viewDir, float shadow)
{
    if(!light.isActive) return vec3(0.0f);

    vec3 toLight = light.position - FragPos;
    float distance = length(toLight);
    vec3 lightDir = normalize(toLight);

    float theta = dot(-lightDir, normalize(light.direction));
    float intensity = clamp((theta - light.outerCutOff) / (light.innerCutOff - light.outerCutOff), 0.0, 1.0);

    float diff = max(dot(normal, lightDir), 0.0);
    vec3 reflectDir = reflect(-lightDir, normal);
    float spec = pow(max(dot(viewDir, reflectDir), 0.0), material.shininess);

    float attenuation = 1.0 / (light.constant + light.linear * distance + light.quadratic * distance * distance);

    vec3 diffuseColor = material.useTexture ? texture(material.diffuse, TexCoord).rgb : vec3(1.0);
    vec3 specularColor = material.useTexture ? texture(material.specular, TexCoord).rgb : vec3(1.0);

    vec3 ambient = light.ambient * diffuseColor * intensity;
    vec3 diffuse = light.diffuse * diff * diffuseColor * intensity;
    vec3 specular = light.specular * spec * specularColor * intensity;

    return (ambient + (1.0 - shadow) * (diffuse + specular)) * attenuation;
}

void main()
{
    vec3 norm = normalize(Normal);
    // Derivatives must be computed before the per-light branches. Unlike the
    // smooth lighting normal, this normal lies on the rasterized triangle.
    vec3 planeCross = cross(dFdx(FragPos), dFdy(FragPos));
    float planeLengthSquared = dot(planeCross, planeCross);
    vec3 planeNormal = planeLengthSquared > 1e-20
        ? planeCross * inversesqrt(planeLengthSquared)
        : norm;
    vec3 viewDir = normalize(viewPos - FragPos);

    vec3 result = CalculateDirectionalLight(norm, viewDir);

    int shadowCount = 0;
    for (int i = 0; i < pointLightsCount; i++)
    {
        float shadow = 0.0;

        if (pointLights[i].isActive && pointLights[i].castShadow && shadowCount < NR_SHADOWS)
        {
            shadow = CalculatePointShadow(i, shadowCount, pointLights[i].position, norm, planeNormal);
            shadowCount++;
        }

        result += CalculatePointLight(pointLights[i], norm, viewDir, shadow);
    }

    shadowCount = 0;
    for(int i = 0; i < spotLightsCount; i++) {
        float shadow = 0.0;

        if (spotLights[i].isActive && spotLights[i].castShadow && shadowCount < NR_SHADOWS)
        {
            vec3 lightDir = normalize(spotLights[i].position - FragPos);
            shadow = CalculateSpotShadow(i, shadowCount, norm, lightDir);
            shadowCount++;
        }
        result += CalculateSpotLight(spotLights[i], norm, viewDir, shadow);
    }

    FragColor = vec4(result, 1.0);
}
