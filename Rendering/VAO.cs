using OpenTK.Graphics.OpenGL4;

public class VAO
{
    public int Handle;
    public VAO()
    {
        Handle = GL.GenVertexArray();
    }

    public void Bind()
    {
        GL.BindVertexArray(Handle);
    }

    public static void Unbind()
    {
        GL.BindVertexArray(0);
    }

    public void Delete()
    {
        GL.DeleteVertexArray(Handle);
    }
}