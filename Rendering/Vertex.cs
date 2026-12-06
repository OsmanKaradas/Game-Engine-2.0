using OpenTK.Mathematics;

public class Vertex
{
    public Vector3 Position { get; set; }
    public Vector2 UV { get; set; }
    public Vector3 Normal { get; set; }
    public Vector4i JointIDs { get; set; }
    public Vector4 Weights { get; set; }


    public Vertex(Vector3 Position, Vector2 UV, Vector3 Normal, Vector4i JointIDs = default, Vector4 Weights = default)
    {
        this.Position = Position;
        this.UV = UV;
        this.Normal = Normal;
        this.JointIDs = JointIDs;
        this.Weights = Weights;
    }
}