using OpenTK.Mathematics;
using OpenTK.Graphics.OpenGL4;

public class PointShadowMap2
{
    private int framebuffer;
    public int depthCubemap;

    private int MaxShadows, ShadowWidth, ShadowHeight;
    public void Initialize(int MaxShadows, int ShadowWidth, int ShadowHeight)
    {
        this.MaxShadows = MaxShadows;
        this.ShadowWidth = ShadowWidth;
        this.ShadowHeight = ShadowHeight;

        depthCubemap = GL.GenTexture();

        GL.BindTexture(TextureTarget.TextureCubeMap, depthCubemap);

        GL.TexImage3D(TextureTarget.TextureCubeMap, 0, PixelInternalFormat.DepthComponent32, ShadowWidth, ShadowHeight, MaxShadows * 6, 0, PixelFormat.DepthComponent, PixelType.Float, IntPtr.Zero);
        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);

        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);

        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapR, (int)TextureWrapMode.ClampToEdge);

        framebuffer = GL.GenFramebuffer();
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, framebuffer);

        GL.DrawBuffer(DrawBufferMode.None);
        GL.ReadBuffer(ReadBufferMode.None);

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        GL.BindTexture(TextureTarget.TextureCubeMap, 0);
    }

    public void Render(Scene scene, PointLight light, Shader depthShader)
    {
        const float nearPlane = 0.1f;
        const float farPlane = 25f;

        Matrix4 projection = Matrix4.CreatePerspectiveFieldOfView(
            MathHelper.DegreesToRadians(90f),
            1f,
            nearPlane,
            farPlane
        );

        GL.Viewport(0, 0, ShadowWidth, ShadowHeight);
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, framebuffer);
        GL.Clear(ClearBufferMask.DepthBufferBit);

        Matrix4[] shadowTransforms = new Matrix4[6];
        shadowTransforms.Append(projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(1.0f, 0.0f, 0.0f), new Vector3(0.0f, -1.0f, 0.0f)));
        shadowTransforms.Append(projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(-1.0f, 0.0f, 0.0f), new Vector3(0.0f, -1.0f, 0.0f)));
        shadowTransforms.Append(projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(0.0f, 1.0f, 0.0f), new Vector3(0.0f, 0.0f, 1.0f)));
        shadowTransforms.Append(projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(0.0f, -1.0f, 0.0f), new Vector3(0.0f, 0.0f, -1.0f)));
        shadowTransforms.Append(projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(0.0f, 0.0f, 1.0f), new Vector3(0.0f, -1.0f, 0.0f)));
        shadowTransforms.Append(projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(0.0f, 0.0f, -1.0f), new Vector3(0.0f, -1.0f, 0.0f)));

        depthShader.Use();

        for (int i = 0; i < 6; ++i)
            depthShader.SetMatrix4($"shadowMatrices[{i}]", shadowTransforms[i]);

        depthShader.SetVector3("lightPos", light.Position);
        depthShader.SetFloat("farPlane", farPlane);

        foreach (var obj in scene.GameObjects)
        {
            if(!obj.IsActive) continue;

            depthShader.SetMatrix4("model", obj.GetModelMatrix());
            obj.Mesh.Draw();
        }

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }

    public void Bind(TextureUnit textureUnit)
    {
        GL.ActiveTexture(textureUnit);
        GL.BindTexture(TextureTarget.TextureCubeMap, depthCubemap);
    }
}