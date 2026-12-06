using OpenTK.Mathematics;

public class Joint
{
    public int ID { get; set; } = 0;
    public String Name { get; set; } = "";

    public Joint Parent  { get; set; }  = null!;
    public List<Joint> Children { get; } = new();

    public Matrix4 FinalMatrix { get; set; } = Matrix4.Identity;
    public Matrix4 Offset { get; set; } = Matrix4.Identity;

    public Vector3 Position { get; set; } = Vector3.Zero;
    public Quaternion Rotation { get; set; } = Quaternion.Identity;
    public Vector3 Scale { get; set; } = Vector3.Zero;

    public Joint(int id, string name, Matrix4 offset, Matrix4 localTransform, List<Joint> children, Joint? parent = null)
    {
        ID = id;
        Name = name;
        Offset = offset;

        Position = localTransform.ExtractTranslation();
        Rotation = localTransform.ExtractRotation();
        Scale = new(localTransform.ExtractScale());

        Children = children;

        if(parent != null) Parent = parent;
    }

    public Matrix4 GetLocalMatrix()
    {
        return
            Matrix4.CreateScale(Scale) *
            Matrix4.CreateFromQuaternion(Rotation) *
            Matrix4.CreateTranslation(Position);
    }
}