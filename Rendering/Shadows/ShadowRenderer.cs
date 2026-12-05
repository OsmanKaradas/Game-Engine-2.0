using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

public class ShadowRenderer
{
    private const int MaxPointShadows = 5;
    private const int MaxSpotShadows = 5;

    private const int ShadowWidth = 2048;
    private const int ShadowHeight = 2048;

    private DirectionalShadowMap directionalShadowMap;
    private PointShadowMap pointShadowMap;
    private SpotShadowMap spotShadowMap;

    public Matrix4 LightSpaceMatrix { get; private set; } = Matrix4.Identity;

    public Matrix4[] SpotLightSpaceMatrices { get; private set; } = new Matrix4[MaxSpotShadows];

    public ShadowRenderer()
    {
        directionalShadowMap = new DirectionalShadowMap();
        pointShadowMap = new PointShadowMap();
        spotShadowMap = new SpotShadowMap();
    }

    public void Initialize()
    {
        directionalShadowMap.Initialize(ShadowWidth, ShadowHeight);
        pointShadowMap.Initialize(MaxPointShadows, ShadowWidth, ShadowHeight);
        spotShadowMap.Initialize(MaxSpotShadows, ShadowWidth, ShadowHeight);
    }

    public void Render(Scene scene, LightingManager lightingManager, Shader depthShader, Shader depthCubemapShader)
    {
        // Directional shadow map
        Vector3 lightDirection = Vector3.Normalize(lightingManager.DirectionalLight.Direction);
        Vector3 lightPosition = -lightDirection * 20f;
        Matrix4 lightView = Matrix4.LookAt(lightPosition, Vector3.Zero, Vector3.UnitY);
        Matrix4 lightProjection = Matrix4.CreateOrthographic(20f, 20f, 1f, 50f);

        LightSpaceMatrix = lightView * lightProjection;

        directionalShadowMap.Render(scene, depthShader, LightSpaceMatrix);
        pointShadowMap.Render(scene, lightingManager.PointLights, depthCubemapShader);
        spotShadowMap.Render(scene, lightingManager.SpotLights, depthShader, out Matrix4[] matrices);

        SpotLightSpaceMatrices = matrices;
    }

    public void BindShadowMaps()
    {
        directionalShadowMap.Bind(TextureUnit.Texture2);
        pointShadowMap.Bind(TextureUnit.Texture3);
        spotShadowMap.Bind(TextureUnit.Texture4);
    }

    public void Upload(Shader shader, Scene scene)
    {
        // Directional light matrix
        shader.SetMatrix4("lightSpaceMatrix", LightSpaceMatrix);

        // Spot light matrices
        int shadowIndex = 0;
        foreach (var light in scene.SpotLights)
        {
            if (!light.CastShadow || shadowIndex >= MaxSpotShadows)
                continue;
            shader.SetMatrix4($"spotLightSpaceMatrices[{shadowIndex}]", SpotLightSpaceMatrices[shadowIndex]);
            shadowIndex++;
        }
    }

    public void Dispose()
    {
        directionalShadowMap.Dispose();
        pointShadowMap.Dispose();
        spotShadowMap.Dispose();
    }
}