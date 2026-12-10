using OpenTK.Mathematics;
using Rendering;

public class GameObject
{
    public Mesh Mesh {get; set;}
    public Armature Armature {get; set;}
    public Rigidbody Rigidbody {get; set;}
    public Material Material {get; set;}
    public Vector3 Position {get; set;} = Vector3.Zero;
    public Quaternion Rotation {get; set;} = Quaternion.Identity;
    public Vector3 Scale {get; set;} = Vector3.One;

    public String Name {get; set;} = "Game Object";
    public bool IsActive {get; set;} = true;

    public GameObject(){}

    public Matrix4 GetModelMatrix()
    {
        return Matrix4.CreateScale(Scale)
            * Matrix4.CreateFromQuaternion(Rotation)
            * Matrix4.CreateTranslation(Position);
    }
}