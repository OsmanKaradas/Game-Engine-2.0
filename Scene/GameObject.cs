using OpenTK.Mathematics;
using Rendering;

public class GameObject
{
    public Mesh Mesh {get; set;}
    public Material Material {get; set;}
    public Vector3 Position {get; set;}
    public Vector3 Rotation {get; set;}
    public Vector3 Scale {get; set;}

    public GameObject()
    {
        Position = Vector3.Zero;
        Rotation = new(0f);
        Scale = new(1f);
    }

    public Matrix4 GetModelMatrix()
    {
        return Matrix4.CreateScale(Scale)
            * Matrix4.CreateRotationX(Rotation.X)
            * Matrix4.CreateRotationY(Rotation.Y)
            * Matrix4.CreateRotationZ(Rotation.Z)
            * Matrix4.CreateTranslation(Position);
    }

    public void SetMesh(Mesh mesh)
    {
        Mesh = mesh;
    }

    public void SetMaterial(Material material)
    {
        Material = material;
    }

    public void SetPosition(Vector3 position)
    {
        Position = position;
    }

    public void SetRotation(Vector3 rotation)
    {
        Rotation = rotation;
    }

    public void SetScale(Vector3 scale)
    {
        Scale = scale;
    }
}