
using OpenTK.Mathematics;

public class Scene
{
    public List<GameObject> GameObjects { get; } = new();
    public DirectionalLight DirectionalLight { get; set; }

    public List<PointLight> PointLights { get; } = new();

    public List<SpotLight> SpotLights { get; } = new();

    public Scene() {

    }

    public void AddGameObject(GameObject gameObject)
    {
        GameObjects.Add(gameObject);
    }

    public void SetDirectionalLight(DirectionalLight directionalLight)
    {
       DirectionalLight = directionalLight;
    }

    public void AddPointLight(PointLight pointLight)
    {
        PointLights.Add(pointLight);
    }

    public void AddSpotLight(SpotLight spotLight)
    {
        SpotLights.Add(spotLight);
    }

    public void UploadLights(Shader shader)
    {
        UploadDirectionalLight(shader);
        UploadPointLights(shader);
        UploadSpotLights(shader);
    }

    private void UploadDirectionalLight(Shader shader)
    {
        shader.SetVector3("directionalLight.direction", DirectionalLight.Direction);
        shader.SetVector3("directionalLight.ambient", DirectionalLight.Ambient);
        shader.SetVector3("directionalLight.diffuse", DirectionalLight.Diffuse);
        shader.SetVector3("directionalLight.specular", DirectionalLight.Specular);
        shader.SetBool("directionalLight.castShadow", DirectionalLight.CastShadow);
        shader.SetBool("directionalLight.isActive", DirectionalLight.IsActive);

    }

    private void UploadPointLights(Shader shader)
    {
        shader.SetInt("pointLightsCount", PointLights.Count);
        for (int i = 0; i < PointLights.Count; i++)
        {
            PointLight light = PointLights[i];
            string prefix = $"pointLights[{i}]";

            shader.SetVector3($"{prefix}.position", light.Position);
            shader.SetVector3($"{prefix}.ambient", light.Ambient);
            shader.SetVector3($"{prefix}.diffuse", light.Diffuse);
            shader.SetVector3($"{prefix}.specular", light.Specular);
            shader.SetFloat($"{prefix}.constant", light.Constant);
            shader.SetFloat($"{prefix}.linear", light.Linear);
            shader.SetFloat($"{prefix}.quadratic", light.Quadratic);
            shader.SetBool($"{prefix}.castShadow", light.CastShadow);
            shader.SetBool($"{prefix}.isActive", light.IsActive);
        }
    }

    private void UploadSpotLights(Shader shader)
    {
        shader.SetInt("spotLightsCount", SpotLights.Count);
        for (int i = 0; i < SpotLights.Count; i++)
        {
            SpotLight light = SpotLights[i];
            string prefix = $"spotLights[{i}]";

            shader.SetVector3($"{prefix}.position", light.Position);
            shader.SetVector3($"{prefix}.direction", light.Direction);
            shader.SetVector3($"{prefix}.ambient", light.Ambient);
            shader.SetVector3($"{prefix}.diffuse", light.Diffuse);
            shader.SetVector3($"{prefix}.specular", light.Specular);
            shader.SetFloat($"{prefix}.constant", light.Constant);
            shader.SetFloat($"{prefix}.linear", light.Linear);
            shader.SetFloat($"{prefix}.quadratic", light.Quadratic);
            shader.SetFloat($"{prefix}.innerCutOff", MathF.Cos(MathHelper.DegreesToRadians(light.InnerCutoff)));
            shader.SetFloat($"{prefix}.outerCutOff", MathF.Cos(MathHelper.DegreesToRadians(light.OuterCutoff)));
            shader.SetBool($"{prefix}.castShadow", light.CastShadow);
            shader.SetBool($"{prefix}.isActive", light.IsActive);
        }
    }

}