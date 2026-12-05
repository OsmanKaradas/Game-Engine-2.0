using OpenTK.Mathematics;

public class Vertex
{
    public Vector3 Position;
    public Vector2 UV;
    public Vector3 Normal;

    public Vertex(Vector3 Position, Vector2 UV, Vector3 Normal)
    {
        this.Position = Position;
        this.UV = UV;
        this.Normal = Normal;
    }
}