using OpenTK.Graphics.OpenGL4;

public class EBO
{
    public int Handle;
    public EBO(uint[] indices)
    {
        Handle = GL.GenBuffer();
        Bind();

        GL.BufferData(BufferTarget.ElementArrayBuffer, indices.Length * sizeof(uint), indices, BufferUsageHint.StaticDraw);

        Unbind();
    }

    public void Bind()
    {
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, Handle);
    }

    public static void Unbind()
    {
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, 0);
    }

    public void Delete()
    {
        GL.DeleteBuffer(Handle);
    }
}