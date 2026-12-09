using OpenTK.Mathematics;
using OpenTK.Graphics.OpenGL4;

public class PointShadowMap
{
    private int framebuffer;
    private int depthCubemapArray;

    private int MaxShadows, ShadowWidth, ShadowHeight;
    public void Initialize(int MaxShadows, int ShadowWidth, int ShadowHeight)
    {
        this.MaxShadows = MaxShadows;
        this.ShadowWidth = ShadowWidth;
        this.ShadowHeight = ShadowHeight;

        depthCubemapArray = GL.GenTexture();

        GL.BindTexture(TextureTarget.TextureCubeMapArray, depthCubemapArray);

        GL.TexImage3D(TextureTarget.TextureCubeMapArray, 0, PixelInternalFormat.DepthComponent32, ShadowWidth, ShadowHeight, MaxShadows * 6, 0, PixelFormat.DepthComponent, PixelType.Float, IntPtr.Zero);
        GL.TexParameter(TextureTarget.TextureCubeMapArray, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.TextureCubeMapArray, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.TexParameter(TextureTarget.TextureCubeMapArray, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);

        GL.TexParameter(TextureTarget.TextureCubeMapArray, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);

        GL.TexParameter(TextureTarget.TextureCubeMapArray, TextureParameterName.TextureWrapR, (int)TextureWrapMode.ClampToEdge);

        framebuffer = GL.GenFramebuffer();
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, framebuffer);

        GL.DrawBuffer(DrawBufferMode.None);
        GL.ReadBuffer(ReadBufferMode.None);

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        GL.BindTexture(TextureTarget.TextureCubeMapArray, 0);
    }

    public void Render(Scene scene, List<PointLight> lights, Shader depthCubemapShader)
    {
        Vector3[] directions =
        {
            Vector3.UnitX,
            -Vector3.UnitX,
            Vector3.UnitY,
            -Vector3.UnitY,
            Vector3.UnitZ,
            -Vector3.UnitZ
        };

        Vector3[] upDirections =
        {
            -Vector3.UnitY,
            -Vector3.UnitY,
            Vector3.UnitZ,
            -Vector3.UnitZ,
            -Vector3.UnitY,
            -Vector3.UnitY
        };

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

        depthCubemapShader.Use();

        int shadowIndex = 0;

        foreach (var light in lights)
        {
            if (!light.CastShadow || !light.IsActive)
                continue;

            if (shadowIndex >= MaxShadows)
                break;

            depthCubemapShader.SetVector3("lightPos", light.Position);
            depthCubemapShader.SetFloat("farPlane", farPlane);

            for (int face = 0; face < 6; face++)
            {
                int layer = shadowIndex * 6 + face;

                GL.FramebufferTextureLayer(
                    FramebufferTarget.Framebuffer,
                    FramebufferAttachment.DepthAttachment,
                    depthCubemapArray,
                    0,
                    layer
                );

                if (GL.CheckFramebufferStatus(FramebufferTarget.Framebuffer)
                    != FramebufferErrorCode.FramebufferComplete)
                {
                    throw new Exception("Point shadow framebuffer is incomplete.");
                }

                GL.Clear(ClearBufferMask.DepthBufferBit);

                Matrix4 view = Matrix4.LookAt(
                    light.Position,
                    light.Position + directions[face],
                    upDirections[face]
                );

                Matrix4 shadowMatrix = view * projection;

                depthCubemapShader.SetMatrix4("shadowMatrix", shadowMatrix);

                foreach (var obj in scene.GameObjects)
                {
                    if(!obj.IsActive || obj.Mesh == null) continue;

                    if(obj.Armature != null) obj.Armature.UploadTransforms(depthCubemapShader);

                    depthCubemapShader.SetMatrix4("model", obj.GetModelMatrix());
                    obj.Mesh.Draw();
                }
            }

            shadowIndex++;
        }

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }

    public void Bind(TextureUnit textureUnit)
    {
        GL.ActiveTexture(textureUnit);
        GL.BindTexture(TextureTarget.TextureCubeMapArray, depthCubemapArray);
    }

    public void Dispose()
    {
        // Delete framebuffer and texture
    }
}