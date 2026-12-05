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

    float bias = 0.1f, radius = 0.01f;
    int samples = 8;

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

        scene.AddGameObject(new(){ Mesh = cubeMesh, Position = new(0f, 0.5f, -2.5f), Name = "Cube"});
        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(4f, 0f, -2f), Name = "Cube1"});
        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(-2f, 0f, 2f), Name = "Cube2"});
        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(6f, 0f, 5f), Name = "Cube3" });
        scene.AddGameObject(new() { Mesh = planeMesh, Position = new(0f, -0.5f, 0f), Scale = new(20f, 1f, 20f), Name = "Ground" });
        scene.AddGameObject(new() { Mesh = sphereMesh, Scale = new(0.1f), Name = "Spotlight" });

        var gunImport = SharpGLTF.Schema2.ModelRoot.Load("Assets/Models/cube.glb");
        Mesh gunMesh = new(gunImport.LogicalMeshes[0]);
        scene.AddGameObject(new() { Mesh = gunMesh, Position = new(2f, 0f, 5f), Name = "Blender Import"});

        Console.WriteLine("Blender Cube\n");
        for(int i = 0; i < gunMesh.vertices.Length; i++)
        {
            Vertex vert = gunMesh.vertices[i];
            Console.WriteLine($"Vertex {i}:");
            Console.WriteLine($"        Position: {vert.Position.X}, {vert.Position.Y}, {vert.Position.Z}");
            Console.WriteLine($"        UV: {vert.UV.X}, {vert.UV.Y}");
            Console.WriteLine($"        Normal: {vert.Normal.X}, {vert.Normal.Y}, {vert.Normal.Z}");
        }

        Console.WriteLine("\nMy Cube\n");
        for(int i = 0; i < cubeMesh.vertices.Length; i++)
        {
            Vertex vert = cubeMesh.vertices[i];
            Console.WriteLine($"Vertex {i}:");
            Console.WriteLine($"        Position: {vert.Position.X}, {vert.Position.Y}, {vert.Position.Z}");
            Console.WriteLine($"        UV: {vert.UV.X}, {vert.UV.Y}");
            Console.WriteLine($"        Normal: {vert.Normal.X}, {vert.Normal.Y}, {vert.Normal.Z}");
        }
        //  ----------------------------------------------- TEXTURES -------------------------------------------------

        shader.Use();

        diffuseTexture = new Texture("container2.png");
        specularTexture = new Texture("container2_specular.png");

        foreach(var obj in scene.GameObjects)
        {
            if(obj.Mesh != cubeMesh || obj.Name == "Cube3") continue;
            obj.Material = new(diffuseTexture, specularTexture, 32f);
        }

        //  ----------------------------------------------- LIGHTS -------------------------------------------------

        scene.SetDirectionalLight(new(){
            Direction = new(-0.2f, -0.5f, -0.3f),
            Ambient = new(0.05f),
            Diffuse = new(0.01f),
            Specular = new(0.15f),
        });


        scene.AddPointLight(new(){
            Position = new(0f, 1f, 2f),
            Diffuse = new(0.7f, 0f, 0.2f)
        });

        scene.AddPointLight(new(){
            Position = new(5f, 1f, 2f),
            Diffuse = new(0.1f, 0.7f, 0.2f)
        });

        scene.AddSpotLight(new(){
            Position = new(-5f, 4f, 2f),
            Direction = new(0f, -1f, 0f),
            Diffuse = new(0.2f, 0.1f, 1.1f)
            /*
            Linear = 0.045f,
            Quadratic = 0.0075f,
            */
        });

        //  ----------------------------------------------- RENDERER -------------------------------------------------

        renderer.Initialize(width, height, shader, scene);

        uiManager.Initialize(this, new ImGuiFont("Assets/Fonts/Roboto-Regular.ttf", 18f));
    }

    protected override void OnRenderFrame(FrameEventArgs e)
    {
        base.OnRenderFrame(e);
        frameCount++;

        shader.Use();
        shader.SetFloat("Bias", bias);
        shader.SetInt("Samples", samples);
        shader.SetFloat("Radius", radius);

        renderer.Render(scene, shader, depthShader, depthCubemapShader, camera);

        uiManager.BeginFrame();
        DrawLightingWindow();
        DisplayFps();
        SceneControls();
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

        scene.GameObjects[0].Rotation = scene.GameObjects[0].Rotation + new Vector3(0.5f * deltaTime, 0f, 0f);
        scene.GameObjects[5].Position = scene.SpotLights[0].Position;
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

    public void SceneControls()
    {
        ImGui.Begin("Scene Controls", ImGuiWindowFlags.NoCollapse);

        ImGui.PushID("GameObjects");
        ImGui.Text("GameObjects");
        for(int i = 0; i < scene.GameObjects.Count; i++)
        {
            var gameObject = scene.GameObjects[i];

            if (ImGui.CollapsingHeader(gameObject.Name))
            {
                ImGui.PushID(i);

                var isActive = gameObject.IsActive;
                if (ImGui.Checkbox("Is Active", ref isActive))
                {
                    gameObject.IsActive = isActive;
                }

                var position = new System.Numerics.Vector3(
                    gameObject.Position.X, gameObject.Position.Y, gameObject.Position.Z
                );

                if(ImGui.DragFloat3("Position", ref position, 0.05f)){
                    gameObject.Position = new(position.X, position.Y, position.Z);
                }

                var rotation = new System.Numerics.Vector3(
                    gameObject.Rotation.X, gameObject.Rotation.Y, gameObject.Rotation.Z
                );

                if(ImGui.DragFloat3("Rotation", ref rotation, 0.05f)){
                    gameObject.Rotation = new(rotation.X, rotation.Y, rotation.Z);
                }
                ImGui.PopID();
            }
        }
        ImGui.PopID();

        ImGui.End();
    }

    private void DrawLightingWindow()
    {
        ImGui.Begin("Lighting", ImGuiWindowFlags.NoCollapse);

        float Bias = bias;
        if (ImGui.DragFloat("Bias", ref Bias, 0.0005f, 0f, 0.3f))
            bias = Bias;

        float Radius = radius;
        if (ImGui.DragFloat("Radius", ref Radius, 0.0005f, 0f, 0.05f))
            radius = Radius;

        var Samples = samples;
        if (ImGui.DragInt("Samples", ref Samples, 1f, 0, 25))
            samples = Samples;

        if (ImGui.CollapsingHeader("Directional Light"))
        {
            DirectionalLight light = scene.DirectionalLight;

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

            var direction = new System.Numerics.Vector3(
                light.Direction.X, light.Direction.Y, light.Direction.Z);

            if (ImGui.DragFloat3("Direction", ref direction, 0.05f))
            {
                var newDirection = new Vector3(direction.X, direction.Y, direction.Z);

                // Avoid a zero direction, which can produce NaNs in the shader.
                if (newDirection.LengthSquared > 1e-6f)
                    light.Direction = Vector3.Normalize(newDirection);
            }

            // Keep your existing Diffuse color editor here.
            var color = new System.Numerics.Vector3(
                    light.Diffuse.X, light.Diffuse.Y, light.Diffuse.Z);

            if (ImGui.ColorEdit3("Color", ref color))
            {
                light.Diffuse = new Vector3(color.X, color.Y, color.Z);
            }

            float ambient = light.Ambient.X;
            if (ImGui.DragFloat("Ambient", ref ambient, 0.005f, 0f, 0.5f))
                light.Ambient = new Vector3(ambient);
        }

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

        ImGui.PushID("SpotLights");
        ImGui.Text("Spot Lights");
        for (int i = 0; i < scene.SpotLights.Count; i++)
        {
            var light = scene.SpotLights[i];

            if (ImGui.CollapsingHeader($"Spot Light {i + 1}"))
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
                    light.Position = new Vector3(position.X,position.Y, position.Z);
                }

                var direction = new System.Numerics.Vector3(
                    light.Direction.X, light.Direction.Y, light.Direction.Z);

                if (ImGui.DragFloat3("Direction", ref direction, 0.05f))
                {
                    light.Direction = new Vector3(direction.X, direction.Y, direction.Z);
                }

                var color = new System.Numerics.Vector3(
                    light.Diffuse.X,
                    light.Diffuse.Y,
                    light.Diffuse.Z);

                if (ImGui.ColorEdit3("Color", ref color))
                {
                    light.Diffuse = new Vector3(color.X, color.Y, color.Z);
                }

                ImGui.PopID();
            }
        }
        ImGui.PopID();
        ImGui.End();
    }
}