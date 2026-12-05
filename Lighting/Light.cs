using OpenTK.Mathematics;

public abstract class Light
{
    public Vector3 Ambient { get; set; } = new(0.1f);
    public Vector3 Diffuse { get; set; } = new(1f);
    public Vector3 Specular { get; set; } = new(0.5f);

    public bool IsActive { get; set; } = true;
    public bool CastShadow { get; set; } = true;

    protected Light(){}
}

public sealed class DirectionalLight : Light
{
    public Vector3 Direction { get; set; } = new(-0.2f, -1f, -0.3f);

    public DirectionalLight() : base()
    {
        Diffuse = new(0.2f);
    }
}

public sealed class PointLight : Light
{
    public Vector3 Position { get; set; } = Vector3.Zero;

    public float Constant { get; set; } = 1f;
    public float Linear { get; set; } = 0.09f;
    public float Quadratic { get; set; } = 0.032f;

    public PointLight() : base(){}
}

public sealed class SpotLight : Light
{
    public Vector3 Position { get; set; } = Vector3.Zero;
    public Vector3 Direction { get; set; } = -Vector3.UnitY;

    public float Constant { get; set; } = 1f;
    public float Linear { get; set; } = 0.09f;
    public float Quadratic { get; set; } = 0.032f;

    public float InnerCutoff { get; set; } = 12.5f;
    public float OuterCutoff { get; set; } = 17.5f;

    public SpotLight() : base(){}
}

