using OpenTK.Mathematics;

public abstract class Light
{
    public Vector3 Ambient { get; set; }
    public Vector3 Diffuse { get; set; }
    public Vector3 Specular { get; set; }

    public bool CastShadow;

    protected Light(Vector3 ambient, Vector3 diffuse, Vector3 specular, bool castShadow)
    {
        Ambient = ambient;
        Diffuse = diffuse;
        Specular = specular;
    }

    public void SetAmbient(Vector3 ambient)
    {
        Ambient = ambient;
    }

    public void SetDiffuse(Vector3 diffuse)
    {
        Diffuse = diffuse;
    }

    public void SetSpecular(Vector3 specular)
    {
        Specular = specular;
    }
}

public sealed class DirectionalLight : Light
{
    public Vector3 Direction { get; set; } = new(-0.2f, -1f, -0.3f);

    public DirectionalLight(bool castShadow) : base(new Vector3(0.1f), new Vector3(0.2f), new Vector3(0.5f), castShadow)
    {
        CastShadow = castShadow;
    }

    public void SetDirection(Vector3 direction)
    {
        Direction = direction;
    }
}

public sealed class PointLight : Light
{
    public Vector3 Position { get; set; }

    public float Constant { get; set; } = 1f;
    public float Linear { get; set; } = 0.09f;
    public float Quadratic { get; set; } = 0.032f;

    public PointLight(Vector3 position, bool castShadow) : base(new Vector3(0.1f), Vector3.One, new Vector3(0.5f), castShadow)
    {
        Position = position;
        CastShadow = castShadow;
    }

    public void SetPosition(Vector3 position)
    {
        Position = position;
    }
}

public sealed class SpotLight : Light
{
    public Vector3 Position { get; set; }
    public Vector3 Direction { get; set; }

    public float Constant { get; set; } = 1f;
    public float Linear { get; set; } = 0.09f;
    public float Quadratic { get; set; } = 0.032f;

    public float InnerCutoff { get; set; } = 12.5f;
    public float OuterCutoff { get; set; } = 17.5f;

    public SpotLight(Vector3 position, Vector3 direction, bool castshadow) : base(new Vector3(0.05f), Vector3.One, new Vector3(0.5f), castshadow)
    {
        Position = position;
        Direction = direction;
        CastShadow = castshadow;
    }

    public void SetPosition(Vector3 position)
    {
        Position = position;
    }

    public void SetDirection(Vector3 direction)
    {
        Direction = direction;
    }
}

