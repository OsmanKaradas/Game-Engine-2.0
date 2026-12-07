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

float CalculatePointShadow(int index, vec3 lightPos, vec3 normal)
{
    if(!pointLights[index].castShadow || !pointLights[index].isActive) return 0.0f;

    // Sampling-only fix: move the receiver position off the surface along the
    // normal by about one shadow-map texel (scaled by distance), so the single
    // cubemap texel we read cannot belong to a neighbouring triangle.
    float cubeFaceTexels = float(textureSize(pointShadowTexture, 0).x);
    float rawDepth = length(FragPos - lightPos);
    float texelWorldSize = rawDepth * (2.0 / cubeFaceTexels);
    vec3 receiverPos = FragPos + normal * (texelWorldSize * 1.5);

    vec3 fragToLight = receiverPos - lightPos;
    float currentDepth = length(fragToLight);

    if (rawDepth >= farPlane)
        return 0.0;

    vec3 sampleDir = normalize(fragToLight);

    vec3 lightVec = lightPos - FragPos;
    vec3 lightDirection = normalize(lightVec);

    float bias = max(Bias * (1.0 - dot(normal, lightDirection)), Bias / 100);
    float radius = Radius;
    int samples = Samples;
    float shadow = 0.0;

    // Construct tangent basis
    vec3 up = abs(sampleDir.y) < 0.999
        ? vec3(0.0, 1.0, 0.0)
        : vec3(1.0, 0.0, 0.0);

    vec3 tangent = normalize(cross(up, sampleDir));
    vec3 bitangent = cross(sampleDir, tangent);

    // Random rotation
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
            vec4(direction, float(index))
        ).r * farPlane;

        shadow += currentDepth - bias > closestDepth ? 1.0 : 0.0;
    }

    return shadow / float(samples);
}

float CalculateSpotShadow(int index, vec3 normal, vec3 lightDir)
{
    if(!spotLights[index].castShadow || !spotLights[index].isActive) return 0.0f;

    vec4 fragPosLightSpace =
        spotLightSpaceMatrices[index] * vec4(FragPos, 1.0);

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
            vec3(projCoords.xy + offset, float(index))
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

    return ((1.0 - shadow) * (ambient + diffuse + specular)) * attenuation;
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
    vec3 viewDir = normalize(viewPos - FragPos);

    vec3 result = CalculateDirectionalLight(norm, viewDir);

    int shadowCount = 0;
    for (int i = 0; i < pointLightsCount; i++)
    {
        float shadow = 0.0;

        if (shadowCount < NR_SHADOWS)
        {
            shadow = CalculatePointShadow(shadowCount, pointLights[i].position, norm);
            shadowCount++;
        }

        result += CalculatePointLight(pointLights[i], norm, viewDir, shadow);
    }

    shadowCount = 0;
    for(int i = 0; i < spotLightsCount; i++) {
        float shadow = 0.0;

        if (shadowCount < NR_SHADOWS)
        {
            vec3 lightDir = normalize(spotLights[i].position - FragPos);
            shadow = CalculateSpotShadow(shadowCount, norm, lightDir);
            shadowCount++;
        }
        result += CalculateSpotLight(spotLights[i], norm, viewDir, shadow);
    }

    FragColor = vec4(result, 1.0);
}