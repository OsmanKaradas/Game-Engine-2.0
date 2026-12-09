
using OpenTK.Mathematics;
using OpenTK.Graphics.OpenGL4;

public class DirectionalShadowMap
{
    private int framebuffer;
    private int depthTexture;
    private int ShadowWidth, ShadowHeight;

    public void Initialize(int ShadowWidth, int ShadowHeight)
    {
        this.ShadowWidth = ShadowWidth;
        this.ShadowHeight = ShadowHeight;

        framebuffer = GL.GenFramebuffer();
        depthTexture = GL.GenTexture();

        GL.BindTexture(TextureTarget.Texture2D, depthTexture);

        GL.TexImage2D(
            TextureTarget.Texture2D,
            0,
            PixelInternalFormat.DepthComponent32,
            ShadowWidth,
            ShadowHeight,
            0,
            PixelFormat.DepthComponent,
            PixelType.Float,
            IntPtr.Zero
        );

        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToBorder);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToBorder);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureBorderColor, new float[] { 1f, 1f, 1f, 1f });

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, framebuffer);
        GL.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, TextureTarget.Texture2D, depthTexture, 0);

        GL.DrawBuffer(DrawBufferMode.None);
        GL.ReadBuffer(ReadBufferMode.None);

        if (GL.CheckFramebufferStatus(FramebufferTarget.Framebuffer) != FramebufferErrorCode.FramebufferComplete)
        {
            throw new Exception("Shadow framebuffer is incomplete.");
        }

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        GL.BindTexture(TextureTarget.Texture2D, 0);
    }

    public void Render(Scene scene, Shader depthShader, Matrix4 lightSpaceMatrix)
    {
        if(!scene.DirectionalLight.IsActive) return;

        GL.Viewport(0, 0, ShadowWidth, ShadowHeight);
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, framebuffer);
        GL.Clear(ClearBufferMask.DepthBufferBit);

        depthShader.Use();
        depthShader.SetMatrix4("lightSpaceMatrix", lightSpaceMatrix);

        foreach (var obj in scene.GameObjects)
        {
            if(!obj.IsActive || obj.Mesh == null) continue;

            if(obj.Armature != null) obj.Armature.UploadTransforms(depthShader);

            depthShader.SetMatrix4("model", obj.GetModelMatrix());
            obj.Mesh.Draw();
        }

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }

    public void Bind(TextureUnit textureUnit)
    {
        GL.ActiveTexture(textureUnit);
        GL.BindTexture(TextureTarget.Texture2D, depthTexture);
    }

    public void Dispose()
    {
        GL.DeleteFramebuffer(framebuffer);
        GL.DeleteTexture(depthTexture);
    }
}
