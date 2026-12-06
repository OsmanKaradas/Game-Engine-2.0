using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Rendering;
using ImGuiNET;
using ImGUI;

public class PointShadowTest : GameWindow
{
    int width, height;

    Shader shader, depthShader;
    Camera camera;
    float deltaTime = 0f;
    Mesh cubeMesh, planeMesh;
    Scene scene = new Scene();
    ImGuiManager uiManager = new();

    float bias = 0.15f;
    int samples = 20;
    float radius = 1.0f;
    int framebuffer;
    int depthCubemap;

    const int MaxShadows = 5, ShadowWidth = 2048, ShadowHeight = 2048;

    public PointShadowTest(int width, int height) : base(GameWindowSettings.Default, new NativeWindowSettings
        {
            ClientSize = new Vector2i(width, height),
            Profile = ContextProfile.Core,
        })
    {
        this.CenterWindow(new Vector2i(width, height));
        this.WindowState = WindowState.Fullscreen;
        this.width = FramebufferSize.X;
        this.height = FramebufferSize.Y;
    }

    protected override void OnLoad()
    {
        base.OnLoad();
        GL.Enable(EnableCap.DepthTest);

        CursorState = CursorState.Grabbed;

        camera = new Camera(new(0f, 0f, 3f), 5f, 0.05f, 45f);
        shader = new Shader("default2.0/default2.0.vert", "default2.0/default2.0.frag");
        depthShader = new Shader("shadow/depth2.0/depth2.0.vert", "shadow/depth2.0/depth2.0.frag");

        //  ----------------------------------------------- GAMEOBJECTS -------------------------------------------------

        Model.CreateCube(out float[] vertices, out uint[] indices);
        cubeMesh = new(vertices, indices);

        Model.CreatePlane(out vertices, out indices);
        planeMesh = new(vertices, indices);

        scene.AddGameObject(new(){ Mesh = cubeMesh, Position = new(0f, 0.5f, -2.5f), Name = "Cube"});
        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(4f, 0f, -2f), Name = "Cube1"});
        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(-2f, 0f, 2f), Name = "Cube2"});
        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(6f, 0f, 5f), Name = "Cube3" });
        scene.AddGameObject(new() { Mesh = planeMesh, Position = new(0f, -0.5f, 0f), Scale = new(20f, 1f, 20f), Name = "Ground" });

        //  ----------------------------------------------- TEXTURES -------------------------------------------------

        shader.Use();
        shader.SetInt("depthMap", 0);

        foreach(var obj in scene.GameObjects)
        {
            if(obj.Mesh != cubeMesh || obj.Name == "Cube3") continue;
        }

        //  ----------------------------------------------- LIGHTS -------------------------------------------------
        scene.AddPointLight(new(){
            Position = new(0f, 1f, 2f),
            Diffuse = new(0.7f, 0f, 0.2f)
        });

        //  ----------------------------------------------- RENDERER -------------------------------------------------

        depthCubemap = GL.GenTexture();
        GL.BindTexture(TextureTarget.TextureCubeMap, depthCubemap);

        for (int face = 0; face < 6; face++)
        {
            GL.TexImage2D(
                TextureTarget.TextureCubeMapPositiveX + face,
                0,
                PixelInternalFormat.DepthComponent24,
                ShadowWidth, ShadowHeight,
                0,
                PixelFormat.DepthComponent,
                PixelType.Float,
                IntPtr.Zero);
        }

        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureMinFilter,
            (int)TextureMinFilter.Nearest);
        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureMagFilter,
            (int)TextureMagFilter.Nearest);
        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapS,
            (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapT,
            (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapR,
            (int)TextureWrapMode.ClampToEdge);

        framebuffer = GL.GenFramebuffer();
        GL.BindFramebuffer(FramebufferTarget.Framebuffer, framebuffer);
        GL.FramebufferTexture(
            FramebufferTarget.Framebuffer,
            FramebufferAttachment.DepthAttachment,
            depthCubemap,
            0);

        GL.DrawBuffer(DrawBufferMode.None);
        GL.ReadBuffer(ReadBufferMode.None);

        if (GL.CheckFramebufferStatus(FramebufferTarget.Framebuffer)
            != FramebufferErrorCode.FramebufferComplete)
            throw new InvalidOperationException("Point-shadow framebuffer is incomplete.");

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        GL.BindTexture(TextureTarget.TextureCubeMap, 0);

        uiManager.Initialize(this, new ImGuiFont("Assets/Fonts/Roboto-Regular.ttf", 18f));
    }

    protected override void OnRenderFrame(FrameEventArgs e)
    {
        base.OnRenderFrame(e);

        const float nearPlane = 0.1f;
        const float farPlane = 25f;
        PointLight light = scene.PointLights[0];
        RenderToDepthTexture(scene, light, depthShader);

        /*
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
        shadowTransforms[0] = projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(1.0f, 0.0f, 0.0f), new Vector3(0.0f, -1.0f, 0.0f));
        shadowTransforms[1] = projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(-1.0f, 0.0f, 0.0f), new Vector3(0.0f, -1.0f, 0.0f));
        shadowTransforms[2] = projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(0.0f, 1.0f, 0.0f), new Vector3(0.0f, 0.0f, 1.0f));
        shadowTransforms[3] = projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(0.0f, -1.0f, 0.0f), new Vector3(0.0f, 0.0f, -1.0f));
        shadowTransforms[4] = projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(0.0f, 0.0f, 1.0f), new Vector3(0.0f, -1.0f, 0.0f));
        shadowTransforms[5] = projection * Matrix4.LookAt(light.Position, light.Position + new Vector3(0.0f, 0.0f, -1.0f), new Vector3(0.0f, -1.0f, 0.0f));

        depthShader.Use();

        for (int i = 0; i < 6; ++i)
            depthShader.SetMatrix4($"shadowMatrices[{i}]", shadowTransforms[i]);

        depthShader.SetVector3("lightPos", light.Position);
        depthShader.SetFloat("farPlane", farPlane);

        foreach (var obj in scene.GameObjects)
        {
            depthShader.SetMatrix4("model", obj.GetModelMatrix());
            obj.Mesh.Draw();
        }

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        */

        GL.Viewport(0, 0, width, height);
        GL.Clear(ClearBufferMask.DepthBufferBit | ClearBufferMask.ColorBufferBit);

        shader.Use();

        // Camera uniforms.
        shader.SetMatrix4("projection", camera.GetProjectionMatrix((float)width / (float)height));
        shader.SetMatrix4("view", camera.GetViewMatrix());
        shader.SetVector3("viewPos", camera.Position);
        shader.SetVector3("lightPos", light.Position);
        shader.SetFloat("farPlane", farPlane);
        shader.SetFloat("Bias", bias);
        shader.SetFloat("Radius", radius);
        shader.SetInt("Sample", samples);
        shader.SetBool("shadows", true);

        GL.ActiveTexture(TextureUnit.Texture0);
        GL.BindTexture(TextureTarget.TextureCubeMap, depthCubemap);

        // Draw objects.
        foreach (var obj in scene.GameObjects)
        {
            shader.SetMatrix4("model", obj.GetModelMatrix());
            obj.Mesh.Draw();
        }

        uiManager.BeginFrame();
        DrawLightingWindow();
        uiManager.Render();
        SwapBuffers();
    }

    protected override void OnUpdateFrame(FrameEventArgs e)
    {
        base.OnUpdateFrame(e);
        deltaTime = (float)e.Time;

        if (KeyboardState.IsKeyDown(Keys.Escape))
        {
            Close();
        }

        if(CursorState == CursorState.Grabbed)
        {
            camera.Move (
                KeyboardState.IsKeyDown(Keys.W),
                KeyboardState.IsKeyDown(Keys.S),
                KeyboardState.IsKeyDown(Keys.A),
                KeyboardState.IsKeyDown(Keys.D),
                KeyboardState.IsKeyDown(Keys.Space),
                KeyboardState.IsKeyDown(Keys.LeftShift),
                deltaTime
            );
            camera.Look(MouseState.Delta.X, MouseState.Delta.Y);
        }

        if(KeyboardState.IsKeyPressed(Keys.D1)) { CursorState = CursorState.Normal; }
        if(KeyboardState.IsKeyPressed(Keys.D2)) { CursorState = CursorState.Grabbed; }
    }

    protected override void OnFramebufferResize(FramebufferResizeEventArgs e)
    {
        base.OnFramebufferResize(e);
        width = e.Width;
        height = e.Height;
        GL.Viewport(0, 0, width, height);
    }

    protected override void OnUnload()
    {
        shader?.Delete();
        depthShader?.Delete();

        base.OnUnload();
    }

    private void DrawLightingWindow()
    {
        ImGui.Begin("Lighting", ImGuiWindowFlags.NoCollapse);

        float Bias = bias;
        if (ImGui.DragFloat("Bias", ref Bias, 0.0005f, 0f, 0.3f))
            bias = Bias;

        float Radius = radius;
        if (ImGui.DragFloat("Radius", ref Radius, 0.005f, 0f, 1f))
            radius = Radius;

        var Samples = samples;
        if (ImGui.DragInt("Samples", ref Samples, 1f, 0, 25))
            samples = Samples;

        ImGui.Separator();

        ImGui.PushID("PointLights");
        ImGui.Text("Point Lights");
        for (int i = 0; i < scene.PointLights.Count; i++)
        {
            var light = scene.PointLights[i];


            if (ImGui.CollapsingHeader($"Point Light {i + 1}"))
            {
                ImGui.PushID(i);

                var isActive = light.IsActive;
                if (ImGui.Checkbox("Is Active", ref isActive))
                {
                    light.IsActive = isActive;
                }

                var castShadow = light.CastShadow;
                if (ImGui.Checkbox("Cast shadow", ref castShadow))
                {
                    light.CastShadow = castShadow;
                }

                var position = new System.Numerics.Vector3(
                    light.Position.X, light.Position.Y, light.Position.Z);

                if (ImGui.DragFloat3("Position", ref position, 0.05f))
                {
                    light.Position = new Vector3(position.X, position.Y, position.Z);
                }

                var color = new System.Numerics.Vector3(
                    light.Diffuse.X, light.Diffuse.Y, light.Diffuse.Z);

                if (ImGui.ColorEdit3("Color", ref color))
                {
                    light.Diffuse = new Vector3(color.X, color.Y, color.Z);
                }

                ImGui.PopID();
            }
        }
        ImGui.PopID();
        ImGui.Separator();
        ImGui.End();
    }

    public void RenderToDepthTexture(Scene scene, PointLight light, Shader depthCubemapShader)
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


        depthCubemapShader.SetVector3("lightPos", light.Position);
        depthCubemapShader.SetFloat("farPlane", farPlane);

        for (int face = 0; face < 6; face++)
        {
            int layer = 0 * 6 + face;

            GL.FramebufferTexture2D(
                FramebufferTarget.Framebuffer,
                FramebufferAttachment.DepthAttachment,
                (TextureTarget)((int)TextureTarget.TextureCubeMapPositiveX + face),
                depthCubemap,
                0);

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
                if(!obj.IsActive) continue;

                depthCubemapShader.SetMatrix4("model", obj.GetModelMatrix());
                obj.Mesh.Draw();
            }
        }

        GL.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
    }
}