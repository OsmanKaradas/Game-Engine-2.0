using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
public class SpotShadowMap
{
    private int framebuffer;
    private int depthTextureArray;

    private int MaxShadows, ShadowWidth, ShadowHeight;
    public void Initialize(int MaxShadows, int ShadowWidth, int ShadowHeight)
    {
        this.MaxShadows = MaxShadows;
        this.ShadowWidth = ShadowWidth;
        this.ShadowHeight = ShadowHeight;

        depthTextureArray = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2DArray, depthTextureArray);

        GL.TexImage3D(TextureTarget.Texture2DArray, 0, PixelInternalFormat.DepthComponent32, ShadowWidth, ShadowHeight, MaxShadows, 0, PixelFormat.DepthComponent, PixelType.Float, IntPtr.Zero);
        GL.TexParameter(TextureTarget.Texture2DArray, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2DArray, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        GL.TexParameter(TextureTarget.Texture2DArray, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.Texture2DArray, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);

        framebuffer = GL.GenFramebuffer();
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, framebuffer);

        GL.DrawBuffer(DrawBufferMode.None);
        GL.ReadBuffer(ReadBufferMode.None);

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        GL.BindTexture(TextureTarget.Texture2DArray, 0);
    }

    public void Render(Scene scene, List<SpotLight> lights, Shader depthShader, out Matrix4[] lightSpaceMatrices)
    {
        lightSpaceMatrices = new Matrix4[MaxShadows];

        const float nearPlane = 0.1f;
        const float farPlane = 25f;

        GL.Viewport(0, 0, ShadowWidth, ShadowHeight);
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, framebuffer);

        depthShader.Use();

        int shadowIndex = 0;

        foreach (var light in lights)
        {
            if (!light.CastShadow || !light.IsActive)
                continue;

            if (shadowIndex >= MaxShadows)
                break;

            Vector3 direction = Vector3.Normalize(light.Direction);

            Vector3 up = Math.Abs(Vector3.Dot(direction, Vector3.UnitY)) > 0.99f
                ? Vector3.UnitZ
                : Vector3.UnitY;

            Matrix4 view = Matrix4.LookAt(
                light.Position,
                light.Position + direction,
                up
            );

            // Assumes OuterCutoff stores the angle in degrees.
            float fov = MathHelper.DegreesToRadians(light.OuterCutoff * 2f);
            Matrix4 projection = Matrix4.CreatePerspectiveFieldOfView(fov, 1f, nearPlane, farPlane);
            Matrix4 lightSpaceMatrix = view * projection;

            lightSpaceMatrices[shadowIndex] = lightSpaceMatrix;

            GL.FramebufferTextureLayer(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, depthTextureArray, 0, shadowIndex);

            if (GL.CheckFramebufferStatus(FramebufferTarget.Framebuffer) != FramebufferErrorCode.FramebufferComplete)
            {
                throw new Exception("Spot shadow framebuffer is incomplete.");
            }

            GL.Clear(ClearBufferMask.DepthBufferBit);

            depthShader.SetMatrix4("lightSpaceMatrix", lightSpaceMatrix);

            foreach (var obj in scene.GameObjects)
            {
                if(!obj.IsActive || obj.Mesh == null) continue;

                if(obj.Armature != null) obj.Armature.UploadTransforms(depthShader);

                depthShader.SetMatrix4("model", obj.GetModelMatrix());
                obj.Mesh.Draw();
            }

            shadowIndex++;
        }

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }

    public void Bind(TextureUnit textureUnit)
    {
        GL.ActiveTexture(textureUnit);
        GL.BindTexture(TextureTarget.Texture2DArray, depthTextureArray);
    }

    public void Dispose()
    {
        // Delete framebuffer and texture
    }
}