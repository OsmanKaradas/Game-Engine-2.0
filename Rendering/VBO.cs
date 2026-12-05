using OpenTK.Graphics.OpenGL4;

public class VBO
{
    public int Handle;
    public VBO(float[] vertices)
    {
        Handle = GL.GenBuffer();
        Bind();

        GL.BufferData(BufferTarget.ArrayBuffer, vertices.Length * sizeof(float), vertices, BufferUsageHint.StaticDraw);

        Unbind();
    }

    public void Bind()
    {
        GL.BindBuffer(BufferTarget.ArrayBuffer, Handle);
    }

    public static void Unbind()
    {
        GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
    }

    public void Delete()
    {
        GL.DeleteBuffer(Handle);
    }
}