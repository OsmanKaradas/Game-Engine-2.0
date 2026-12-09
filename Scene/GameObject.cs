using OpenTK.Mathematics;
using Rendering;

public class GameObject
{
    public Mesh Mesh {get; set;}
    public Armature Armature {get; set;}
    public Rigidbody Rigidbody {get; set;}
    public Material Material {get; set;}
    public Vector3 Position {get; set;} = Vector3.Zero;
    public Vector3 Rotation {get; set;} = Vector3.Zero;
    public Vector3 Scale {get; set;} = Vector3.One;

    public String Name {get; set;} = "Game Object";
    public bool IsActive {get; set;} = true;

    public GameObject(){}

    public Matrix4 GetModelMatrix()
    {
        return Matrix4.CreateScale(Scale)
            * Matrix4.CreateRotationX(Rotation.X)
            * Matrix4.CreateRotationY(Rotation.Y)
            * Matrix4.CreateRotationZ(Rotation.Z)
            * Matrix4.CreateTranslation(Position);
    }
}