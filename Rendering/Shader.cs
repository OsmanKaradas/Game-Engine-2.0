using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
public class Shader
{
    public int Handle;
    private bool disposed = false;

    public Shader(string vertexPath, string fragmentPath, string? geometryPath = null)
    {
        string VertexShaderSource = File.ReadAllText("Assets/Shaders/" + vertexPath);
        string FragmentShaderSource = File.ReadAllText("Assets/Shaders/" + fragmentPath);

        int VertexShader = GL.CreateShader(ShaderType.VertexShader);
        GL.ShaderSource(VertexShader, VertexShaderSource);

        int FragmentShader = GL.CreateShader(ShaderType.FragmentShader);
        GL.ShaderSource(FragmentShader, FragmentShaderSource);



        GL.CompileShader(VertexShader);

        GL.GetShader(VertexShader, ShaderParameter.CompileStatus, out int successVert);
        if (successVert == 0)
        {
            string infoLog = GL.GetShaderInfoLog(VertexShader);
            Console.WriteLine(infoLog);
        }

        GL.CompileShader(FragmentShader);

        GL.GetShader(FragmentShader, ShaderParameter.CompileStatus, out int successFrag);
        if (successFrag == 0)
        {
            string infoLog = GL.GetShaderInfoLog(FragmentShader);
            Console.WriteLine(infoLog);
        }

        int GeometryShader = -1;

        if(geometryPath != null)
        {
            string GeometryShaderSource = File.ReadAllText("Assets/Shaders/" + geometryPath);
            GeometryShader = GL.CreateShader(ShaderType.GeometryShader);
            GL.ShaderSource(GeometryShader, GeometryShaderSource);
            GL.CompileShader(GeometryShader);
            GL.GetShader(GeometryShader, ShaderParameter.CompileStatus, out int succesGeom);
            if (succesGeom == 0)
            {
                string infoLog = GL.GetShaderInfoLog(GeometryShader);
                Console.WriteLine(infoLog);
            }
        }

        Handle = GL.CreateProgram();

        GL.AttachShader(Handle, VertexShader);
        GL.AttachShader(Handle, FragmentShader);
        if(GeometryShader != -1)
            GL.AttachShader(Handle, GeometryShader);

        GL.LinkProgram(Handle);

        GL.GetProgram(Handle, GetProgramParameterName.LinkStatus, out int success);
        if (success == 0)
        {
            string infoLog = GL.GetProgramInfoLog(Handle);
            Console.WriteLine(infoLog);
        }

        GL.DetachShader(Handle, VertexShader);
        GL.DetachShader(Handle, FragmentShader);
        GL.DeleteShader(VertexShader);
        GL.DeleteShader(FragmentShader);

        if(GeometryShader != -1)
        {
            GL.DetachShader(Handle, GeometryShader);
            GL.DeleteShader(GeometryShader);
        }
    }
    ~Shader()
    {
        if (disposed == false)
        {
            Console.WriteLine("GPU Resource leak! Did you forget to call Delete()?");
        }
    }

    public void Use()
    {
        GL.UseProgram(Handle);
    }

    protected virtual void Delete(bool disposing)
    {
        if (!disposed)
        {
            GL.DeleteProgram(Handle);

            disposed = true;
        }
    }

    public void Delete()
    {
        Delete(true);
        GC.SuppressFinalize(this);
    }

    public void SetInt(string name, int value)
    {
        int location = GL.GetUniformLocation(Handle, name);
        GL.Uniform1(location, value);
    }

    public void SetMatrix4(string name, Matrix4 value)
    {
        int location = GL.GetUniformLocation(Handle, name);
        GL.UniformMatrix4(location, false, ref value);
    }

    public void SetVector3(string name, Vector3 value)
    {
        int location = GL.GetUniformLocation(Handle, name);
        GL.Uniform3(location, value);
    }

    public void SetFloat(string name, float value)
    {
        int location = GL.GetUniformLocation(Handle, name);
        GL.Uniform1(location, value);
    }

    public void SetBool(string name, bool value)
    {
        int location = GL.GetUniformLocation(Handle, name);
        GL.Uniform1(location, value ? 1 : 0);
    }
}

