using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Rendering;
using ImGuiNET;
using ImGUI;

public class Game : GameWindow
{
    int width, height;
    private float fpsTimer = 0f, displayedFPS = 0f;
    private int frameCount = 0;

    Shader shader, depthShader, depthCubemapShader;
    Texture diffuseTexture, specularTexture;
    Camera camera;
    float deltaTime = 0f;
    Mesh cubeMesh, planeMesh, sphereMesh;
    Scene scene = new Scene();
    Renderer renderer = new Renderer();
    ImGuiManager uiManager = new();
    public Game(int width, int height) : base(GameWindowSettings.Default, new NativeWindowSettings
        {
            ClientSize = new Vector2i(width, height),
            APIVersion = new Version(4, 0),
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
        shader = new Shader("default/default.vert", "default/default.frag");
        depthShader = new Shader("shadow/depth.vert", "shadow/depth.frag");
        depthCubemapShader = new Shader("shadow/depthCubemap.vert", "shadow/depthCubemap.frag");

        //  ----------------------------------------------- GAMEOBJECTS -------------------------------------------------

        Model.CreateCube(out float[] vertices, out uint[] indices);
        cubeMesh = new(vertices, indices);

        Model.CreatePlane(out vertices, out indices);
        planeMesh = new(vertices, indices);

        Model.CreateSphere(32, out vertices, out indices);
        sphereMesh = new(vertices, indices);

        scene.AddGameObject(new(){ Mesh = cubeMesh, Position = new(0f, 0f, -2.5f) });
        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(4f, -0.5f, -2f) });
        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(-2f, -0.5f, 2f) });
        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(6f, -0.5f, 5f) });
        scene.AddGameObject(new() { Mesh = planeMesh, Position = new(0f, -1f, 0f), Scale = new(20f, 1f, 20f) });
        scene.AddGameObject(new() { Mesh = sphereMesh, Scale = new(0.1f) });

        //  ----------------------------------------------- TEXTURES -------------------------------------------------

        shader.Use();

        diffuseTexture = new Texture("container2.png");
        specularTexture = new Texture("container2_specular.png");

        foreach(var obj in scene.GameObjects)
        {
            if(obj.Mesh != cubeMesh) continue;
            obj.Material = new(diffuseTexture, specularTexture, 32f);
        }

        //  ----------------------------------------------- LIGHTS -------------------------------------------------

        scene.SetDirectionalLight(new(true)
        {
            Direction = new(-0.2f, -0.5f, -0.3f),
            Ambient = new(0.05f),
            Diffuse = new(0.15f),
            Specular = new(0.15f)
        });


        scene.AddPointLight(new(new(0f, 1f, 2f), true){ Diffuse = new(0.7f, 0f, 0.2f)});
        scene.AddPointLight(new(new(5f, 1f, 2f), true){ Diffuse = new(0.1f, 0.7f, 0.2f) });

        scene.AddSpotLight(new(new(-5f, 4f, 2f), new(0f, -1f, 0f), true){
            Diffuse = new(0.2f, 0.1f, 1.1f),
            Linear = 0.045f,
            Quadratic = 0.0075f,
            InnerCutoff = 12.5f
        });

        //  ----------------------------------------------- RENDERER -------------------------------------------------

        renderer.Initialize(width, height, shader, scene);

        uiManager.Initialize(this, new ImGuiFont("Assets/Fonts/Roboto-Regular.ttf", 18f));
    }

    protected override void OnRenderFrame(FrameEventArgs e)
    {
        base.OnRenderFrame(e);
        frameCount++;

        renderer.Render(scene, shader, depthShader, depthCubemapShader, camera);

        uiManager.BeginFrame();
        DrawLightingWindow();
        DisplayFps();

        uiManager.Render();

        SwapBuffers();
    }

    protected override void OnUpdateFrame(FrameEventArgs e)
    {
        base.OnUpdateFrame(e);
        deltaTime = (float)e.Time;
        frameCount++;
        fpsTimer += deltaTime;

        if (fpsTimer >= 0.5f)
        {
            displayedFPS = frameCount;
            frameCount = 0;
            fpsTimer = 0f;
        }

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

        scene.GameObjects[0].SetRotation(scene.GameObjects[0].Rotation + new Vector3(0.5f * deltaTime, 0f, 0f));
        scene.GameObjects[5].SetPosition(scene.SpotLights[0].Position);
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
        diffuseTexture?.Delete();
        specularTexture?.Delete();

        cubeMesh?.Delete();
        planeMesh?.Delete();
        sphereMesh?.Delete();

        shader?.Delete();
        depthShader?.Delete();
        depthCubemapShader?.Delete();

        base.OnUnload();
    }

    public void DisplayFps()
    {
        ImGui.Begin("FPS", ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoMove);
        ImGui.PushFont(uiManager.Fonts[0]);
        ImGui.Text($"FPS: {displayedFPS:F0}");
        ImGui.Text($"Frame time: {1000f / Math.Max(displayedFPS, 1f):F2} ms");
        ImGui.PopFont();
        ImGui.End();
    }

    private void DrawLightingWindow()
    {
        ImGui.Begin("Lighting", ImGuiWindowFlags.NoCollapse);
        ImGui.Text("Directional Light");
        if (ImGui.CollapsingHeader($"Directional Light")){
            DirectionalLight light = scene.DirectionalLight;
            var direction = new System.Numerics.Vector3(
                    light.Direction.X,
                    light.Direction.Y,
                    light.Direction.Z);

            if (ImGui.DragFloat3("Direction", ref direction, 0.05f))
            {
                light.SetDirection(new Vector3(
                    direction.X,
                    direction.Y,
                    direction.Z));
            }

            var color = new System.Numerics.Vector3(
                light.Diffuse.X,
                light.Diffuse.Y,
                light.Diffuse.Z);

            if (ImGui.ColorEdit3("Diffuse", ref color))
            {
                light.SetDiffuse(new Vector3(
                    color.X,
                    color.Y,
                    color.Z));
            }

            float ambient = (float)light.Ambient.X;
            if (ImGui.DragFloat("Ambient", ref ambient, 0.05f, 0f, 1f))
            {
                light.SetAmbient(new Vector3(ambient));
            }

            if(ImGui.Button("Cast Shadow"))
            {
                light.CastShadow = !light.CastShadow;
            }
        }
        ImGui.Separator();
        ImGui.Text("Point Lights");
        for (int i = 0; i < scene.PointLights.Count; i++)
        {
            var pointLight = scene.PointLights[i];

            if (ImGui.CollapsingHeader($"Point Light {i + 1}"))
            {
                ImGui.PushID(i);

                var position = new System.Numerics.Vector3(
                    pointLight.Position.X,
                    pointLight.Position.Y,
                    pointLight.Position.Z);

                if (ImGui.DragFloat3("Position", ref position, 0.05f))
                {
                    pointLight.SetPosition(new Vector3(
                        position.X,
                        position.Y,
                        position.Z));
                }

                var color = new System.Numerics.Vector3(
                    pointLight.Diffuse.X,
                    pointLight.Diffuse.Y,
                    pointLight.Diffuse.Z);

                if (ImGui.ColorEdit3("Color", ref color))
                {
                    pointLight.SetDiffuse(new Vector3(
                        color.X,
                        color.Y,
                        color.Z));
                }

                if(ImGui.Button("Cast Shadow"))
                {
                    pointLight.CastShadow = !pointLight.CastShadow;
                }

                ImGui.PopID();
            }
        }
        ImGui.Separator();
        ImGui.Text("Spot Lights");
        for (int i = 0; i < scene.SpotLights.Count; i++)
        {
            var spotLight = scene.SpotLights[i];

            if (ImGui.CollapsingHeader($"Spot Light {i + 1}"))
            {
                ImGui.PushID(i);

                var position = new System.Numerics.Vector3(
                    spotLight.Position.X,
                    spotLight.Position.Y,
                    spotLight.Position.Z);

                if (ImGui.DragFloat3("Position", ref position, 0.05f))
                {
                    spotLight.SetPosition(new Vector3(
                        position.X,
                        position.Y,
                        position.Z));
                }

                var direction = new System.Numerics.Vector3(
                    spotLight.Direction.X,
                    spotLight.Direction.Y,
                    spotLight.Direction.Z);

                if (ImGui.DragFloat3("Direction", ref direction, 0.05f))
                {
                    spotLight.SetDirection(new Vector3(
                        direction.X,
                        direction.Y,
                        direction.Z));
                }

                var color = new System.Numerics.Vector3(
                    spotLight.Diffuse.X,
                    spotLight.Diffuse.Y,
                    spotLight.Diffuse.Z);

                if (ImGui.ColorEdit3("Color", ref color))
                {
                    spotLight.SetDiffuse(new Vector3(
                        color.X,
                        color.Y,
                        color.Z));
                }

                if(ImGui.Button("Cast Shadow"))
                {
                    spotLight.CastShadow = !spotLight.CastShadow;
                }

                ImGui.PopID();
            }
        }

        ImGui.End();
    }
}