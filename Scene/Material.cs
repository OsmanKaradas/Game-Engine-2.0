public class Material
{
    public Texture DiffuseTexture { get; set; }
    public Texture SpecularTexture { get; set; }
    public float Shininess { get; set; }

    public Material(Texture diffuseTexture, Texture specularTexture, float shininess)
    {
        DiffuseTexture = diffuseTexture;
        SpecularTexture = specularTexture;
        Shininess = shininess;
    }
}