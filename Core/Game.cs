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

    Shader[] shaders;
    Mesh[] meshes;
    Texture[] textures;

    Camera camera;
    Scene scene = new Scene();
    Renderer renderer = new Renderer();
    ImGuiManager uiManager = new();
    ImGuiWindowFlags flags =
        ImGuiWindowFlags.NoResize
        | ImGuiWindowFlags.NoCollapse
        | ImGuiWindowFlags.NoMove
        | ImGuiWindowFlags.NoTitleBar;
    ImGuiWindowFlags windowFlags;

    float bias = 0.015f, radius = 0.001f;
    int samples = 25;

    int mode = 0;

    Animator animator;

    int verticesCount = 0;

    private int vao, vbo;

    private float timer = 0f;

    PhysicsWorld physicsWorld;

    GameObject selectedObject;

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

        camera = new Camera(new(0f, 2f, 3f), 8f, 0.05f, 45f);

        shaders = [
            new("default/default.vert", "default/default.frag"),
            new("shadow/depth.vert", "shadow/depth.frag"),
            new("shadow/depthCubemap.vert", "shadow/depthCubemap.frag"),
            new("debug/debug.vert", "debug/debug.frag"),
        ];

        physicsWorld = new();

        //  -------------------------------------------------- IMPORT ------------------------------------------------------

        var import_porsche = SharpGLTF.Schema2.ModelRoot.Load("Assets/Models/porsche.glb");
        var import_mannequin = SharpGLTF.Schema2.ModelRoot.Load("Assets/Models/mannequin.glb");

        //  -------------------------------------------------- MESHES ------------------------------------------------------

        Model.CreateCube(out float[] vertices, out uint[] indices);
        Mesh cubeMesh = new(vertices, indices);

        Model.CreatePlane(out vertices, out indices);
        Mesh planeMesh = new(vertices, indices);

        Model.CreateSphere(32, out vertices, out indices);
        Mesh sphereMesh = new(vertices, indices);

        meshes = [
            cubeMesh,
            planeMesh,
            new(import_porsche.LogicalMeshes[0]),
            new(import_mannequin.LogicalMeshes[0]),
            sphereMesh
        ];

        //  ------------------------------------------------ GAMEOBJECTS ---------------------------------------------------

        scene.AddGameObject(new(){
            Mesh = cubeMesh,
            Position = new(0f, 2f, -2.5f),
            Name = "Cube",
            Rigidbody = new()
        });

        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(4f, 0.5f, -2f), Name = "Cube1", Rigidbody = new()});
        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(-2f, 0.5f, 2f), Name = "Cube2", Rigidbody = new()});
        scene.AddGameObject(new() { Mesh = cubeMesh, Position = new(6f, 0.5f, 5f), Name = "Cube3", Rigidbody = new()});

        scene.AddGameObject(new() {
            Mesh = planeMesh,
            Position = new(0f, 0f, 0f),
            Scale = new(20f, 1f, 20f),
            Name = "Ground",
            Rigidbody = new(){ IsStatic = true}
        });

        scene.AddGameObject(new() {
            Mesh = meshes[2],
            Position = new(-5f, 0.5f, 4f),
            Name = "Porsche",
            Rigidbody = new() {Mass = 1000f}
        });

        scene.AddGameObject(new() {
            Mesh = meshes[3],
            Position = new(2f, 0f, 4f),
            Name = "Mannequin",
            Rigidbody = new() { Mass = 10f}
        });

        GameObject upperArm = new() { Mesh = cubeMesh, Position = new(2.5f, 2.5f, 0f), Scale = new(0.25f, 0.3f, 1f), Name = "upperArm", Rigidbody = new()};
        GameObject foreArm = new() { Mesh = cubeMesh, Position = new(2.5f, 2.5f, 1f), Scale = new(0.2f, 0.2f, 1f), Name = "foreArm", Rigidbody = new()};
        scene.AddGameObject(upperArm);
        scene.AddGameObject(foreArm);

        foreach(var obj in scene.GameObjects)
        {
            if(obj.Rigidbody == null) continue;
            physicsWorld.AddBody(obj);
        }

        /*
        Vector3 anchor = new Vector3(0f, 3f, 0f);

        physicsWorld.AddJoint(new BallSocketJoint(scene.GameObjects[1].Rigidbody, scene.GameObjects[2].Rigidbody, anchor));
        Vector3 elbowPosition = new Vector3(0, 3, 0);

        // Example: hinge rotates around local/world X.
        Vector3 elbowAxis = Vector3.UnitX;

        physicsWorld.AddJoint(
            new HingeJoint(
                upperArm.Rigidbody,
                foreArm.Rigidbody,
                elbowPosition,
                elbowAxis
            )
        );
        */
        //  ------------------------------------------------- ANIMATIONS ---------------------------------------------------

        Armature armature = new(import_mannequin.LogicalSkins[0]);
        scene.GameObjects[6].Armature = armature;

        animator = new(armature);
        animator.AddAnimation(import_mannequin.LogicalAnimations[0]);
        animator.AddAnimation(import_mannequin.LogicalAnimations[1]);
        animator.AddAnimation(import_mannequin.LogicalAnimations[2]);

        animator.animations["Idle"].loop = true;
        animator.animations["Walk"].loop = true;
        animator.animations["Run"].loop = true;

        //  -------------------------------------------------- TEXTURES ----------------------------------------------------

        shaders[0].Use();

        textures = [
            new("container2.png"),              // DIFFUSE
            new("container2_specular.png")      // SPECULAR
        ];

        foreach(var obj in scene.GameObjects) {
            verticesCount += obj.Mesh.vertices.Count();

            if(obj.Mesh != cubeMesh || obj.Name == "Cube3") continue;

            obj.Material = new(textures[0], textures[1], 32f);
        }

        //  --------------------------------------------------- LIGHTS -----------------------------------------------------

        scene.SetDirectionalLight(new(){
            Direction = new(-0.2f, -0.5f, -0.3f),
            Ambient = new(0.05f),
            Diffuse = new(0.01f),
            Specular = new(0.15f),
        });


        scene.AddPointLight(new(){
            Position = new(0f, 1.5f, 2f),
            Diffuse = new(0.7f, 0f, 0.2f)
        });
        /*
        scene.AddPointLight(new(){
            Position = new(5f, 1.5f, 2f),
            Diffuse = new(0.1f, 0.7f, 0.2f)
        });
        */
        scene.AddSpotLight(new(){
            Position = new(-5f, 4.5f, 2f),
            Direction = new(0f, -1f, 0f),
            Diffuse = new(0.2f, 0.1f, 1.1f),
            Linear = 0.045f,
            Quadratic = 0.0075f,
        });

        //  --------------------------------------------------- DEBUG ------------------------------------------------------

        vao = GL.GenVertexArray();
        vbo = GL.GenBuffer();

        GL.BindVertexArray(vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);

        GL.VertexAttribPointer(
            0, 3,
            VertexAttribPointerType.Float,
            false,
            sizeof(float) * 3,
            0);

        GL.EnableVertexAttribArray(0);

        GL.BindVertexArray(0);

        //  -------------------------------------------------- RENDERER ----------------------------------------------------

        renderer.Initialize(width, height, shaders[0], scene);

        uiManager.Initialize(this, new ImGuiFont("Assets/Fonts/Roboto-Regular.ttf", 18f));
    }

    protected override void OnRenderFrame(FrameEventArgs e)
    {
        base.OnRenderFrame(e);
        Time.frames++;

        shaders[0].Use();
        shaders[0].SetFloat("Bias", bias);
        shaders[0].SetInt("Samples", samples);
        shaders[0].SetFloat("Radius", radius);

        renderer.Render(scene, shaders[0], shaders[1], shaders[2], camera);

        //  ---------------------------------------------------- DEBUG -----------------------------------------------------

        if(selectedObject != null)
        {
            DrawDebug(selectedObject);
        }

        //  ------------------------------------------------------ UI ------------------------------------------------------

        uiManager.BeginFrame();

        if(mode == 0)  windowFlags = flags | ImGuiWindowFlags.NoInputs;
        if(mode == 1)  windowFlags = flags;

        DrawLightingWindow();
        DrawStatistics();
        SceneControls();
        ArmatureTest();
        CameraStatistics();

        uiManager.Render();

        SwapBuffers();
    }

    protected override void OnUpdateFrame(FrameEventArgs e)
    {
        base.OnUpdateFrame(e);
        Time.Update(e.Time);
        Animator.Update();
        physicsWorld.Update(Time.deltaTime);
        timer += Time.deltaTime;

        if (KeyboardState.IsKeyDown(Keys.Escape))
            Close();

        if(mode == 0) {
            camera.Move (
                KeyboardState.IsKeyDown(Keys.W),
                KeyboardState.IsKeyDown(Keys.S),
                KeyboardState.IsKeyDown(Keys.A),
                KeyboardState.IsKeyDown(Keys.D),
                KeyboardState.IsKeyDown(Keys.Space),
                KeyboardState.IsKeyDown(Keys.LeftShift),
                Time.deltaTime
            );
            camera.Look(MouseState.Delta.X, MouseState.Delta.Y);
        }

        if(KeyboardState.IsKeyPressed(Keys.D1)) { CursorState = CursorState.Normal;  mode = 1; }
        if(KeyboardState.IsKeyPressed(Keys.D2)) { CursorState = CursorState.Grabbed;  mode = 0; }


        if (KeyboardState.IsKeyPressed(Keys.D0)) {
            scene.GameObjects.Add(new(){
                Mesh = meshes[0],
                Position = new(0f, 5f, 0f),
                Name = $"Game Object {scene.GameObjects.Count}",
                Rigidbody = new()
            });
            physicsWorld.AddBody(scene.GameObjects.Last());
        }

        if(selectedObject?.Rigidbody != null)
        {
            float force = 25f * selectedObject.Rigidbody.Mass;
            if(KeyboardState.IsKeyDown(Keys.Up))
                selectedObject.Rigidbody?.AddForce(new Vector3(0f, 0f, -force));

            if(KeyboardState.IsKeyDown(Keys.Down))
                selectedObject.Rigidbody?.AddForce(new Vector3(0f, 0f, force));

            if(KeyboardState.IsKeyDown(Keys.Right))
                selectedObject.Rigidbody?.AddForce(new Vector3(force, 0f, 0f));

            if(KeyboardState.IsKeyDown(Keys.Left))
                selectedObject.Rigidbody?.AddForce(new Vector3(-force, 0f, 0f));
        }

        if(mode == 0){
            Ray ray = ScreenRay(width / 2f, height / 2f, width, height);
            if (physicsWorld.Raycast(ray, 100f, out RayHit hit)) {
                if(MouseState.IsButtonPressed(MouseButton.Left))
                    selectedObject = hit.Object;
            }
        }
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
        foreach(Shader shader in shaders) shader.Delete();
        foreach(Texture texture in textures) texture.Delete();
        foreach(Mesh mesh in meshes) mesh.Delete();

        base.OnUnload();
    }

    public Ray ScreenRay(float screenX, float screenY, int width, int height)
    {
        Matrix4 viewProjection = camera.GetViewMatrix()
            * camera.GetProjectionMatrix((float)width / height);
        Matrix4 inverse = Matrix4.Invert(viewProjection);

        float ndcX = 2f * screenX / width - 1f;
        float ndcY = 1f - 2f * screenY / height;

        Vector4 near = new Vector4(ndcX, ndcY, -1f, 1f) * inverse;
        Vector4 far  = new Vector4(ndcX, ndcY,  1f, 1f) * inverse;

        Vector3 origin = near.Xyz / near.W;
        Vector3 target = far.Xyz / far.W;

        return new Ray(origin, target - origin);
    }

    private static readonly int[] BoxEdges =
    [
        0, 1, 1, 2, 2, 3, 3, 0,
        4, 5, 5, 6, 6, 7, 7, 4,
        0, 4, 1, 5, 2, 6, 3, 7
    ];

    public static Vector3[] OBBLines(OBB box)
    {
        Vector3 ex = box.Axes[0] * box.HalfExtents.X;
        Vector3 ey = box.Axes[1] * box.HalfExtents.Y;
        Vector3 ez = box.Axes[2] * box.HalfExtents.Z;
        Vector3 c = box.Center;

        Vector3[] corners =
        [
            c - ex - ey - ez, c + ex - ey - ez, c + ex + ey - ez, c - ex + ey - ez,
            c - ex - ey + ez, c + ex - ey + ez, c + ex + ey + ez, c - ex + ey + ez
        ];

        Vector3[] lines = new Vector3[BoxEdges.Length];
        for (int i = 0; i < BoxEdges.Length; i++)
            lines[i] = corners[BoxEdges[i]];

        return lines;
    }

    public void DrawDebug(GameObject gameObject)
    {
        Vector3[] points = OBBLines(OBB.FromGameObject(gameObject));
        if (points.Length < 2)
            return;

        float[] vertices = new float[points.Length * 3];
        for (int i = 0; i < points.Length; i++)
        {
            vertices[i * 3]     = points[i].X;
            vertices[i * 3 + 1] = points[i].Y;
            vertices[i * 3 + 2] = points[i].Z;
        }

        GL.BindVertexArray(vao);
        GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, vertices.Length * sizeof(float), vertices, BufferUsageHint.DynamicDraw);
        GL.Disable(EnableCap.DepthTest);

        shaders[3].Use();
        shaders[3].SetMatrix4("model", Matrix4.Identity);
        shaders[3].SetMatrix4("view", camera.GetViewMatrix());
        shaders[3].SetMatrix4("projection", camera.GetProjectionMatrix((float)width / height));

        GL.DrawArrays(PrimitiveType.Lines, 0, points.Length);

        if(gameObject.Rigidbody != null)
        {
            Vector3 worldCOM = gameObject.Position +
            Vector3.Transform(
                gameObject.Rigidbody.CenterOfMass * gameObject.Scale,
                gameObject.Rotation
            );

            Matrix4 model =
                Matrix4.CreateScale(0.02f) *
                Matrix4.CreateTranslation(worldCOM);

            shaders[3].SetMatrix4("model", model);
            meshes[4].Draw();
        }

        GL.Enable(EnableCap.DepthTest);
        GL.BindVertexArray(0);
    }

    public void CameraStatistics()
    {
        ImGui.Begin("CameraStatistics", windowFlags);

        ImGuiManager.TextCentered($"Camera Statistics");

        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 15f);

        ImGui.Text($"Position: {camera.Position:F0}");
        ImGui.Text($"Speed: {camera.movement.currentSpeed:F1}");

        ImGui.End();
    }

    private void ArmatureTest()
    {
        ImGui.Begin("ArmatureTest", windowFlags);

        GameObject gameObject = scene.GameObjects[6];

        ImGuiManager.TextCentered(gameObject.Name);

        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 15f);

        if(ImGuiManager.ButtonCentered("Idle"))
            animator.Play(animator.animations["Idle"]);
        if(ImGuiManager.ButtonCentered("Walk"))
            animator.Play(animator.animations["Walk"]);
        if(ImGuiManager.ButtonCentered("Run"))
            animator.Play(animator.animations["Run"]);

        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 15f);

        if(ImGuiManager.ButtonCentered("Reset Pose")) {
            animator.Stop();
            gameObject.Armature.SetBindPose();
        }

        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 15f);

        int i = 0;
        foreach(var joint in gameObject.Armature.joints.Values) {
            ImGui.PushID(i);

            if (ImGui.CollapsingHeader(joint.Name)) {
                var position = new System.Numerics.Vector3(
                    joint.Position.X, joint.Position.Y, joint.Position.Z);

                if(ImGui.DragFloat3("Position", ref position, 0.005f))
                    joint.Position = new(position.X, position.Y, position.Z);

                var rotation = joint.Rotation.ToEulerAngles();

                var angles = new System.Numerics.Vector3(
                    MathHelper.RadiansToDegrees(rotation.X),
                    MathHelper.RadiansToDegrees(rotation.Y),
                    MathHelper.RadiansToDegrees(rotation.Z)
                );

                if (ImGui.DragFloat3("Rotation", ref angles, 0.5f)) {
                    joint.Rotation = Quaternion.FromEulerAngles(
                        MathHelper.DegreesToRadians(angles.X),
                        MathHelper.DegreesToRadians(angles.Y),
                        MathHelper.DegreesToRadians(angles.Z)
                    );
                }

                var scale = new System.Numerics.Vector3(
                    joint.Scale.X, joint.Scale.Y, joint.Scale.Z);

                if(ImGui.DragFloat3("Scale", ref scale, 0.005f))
                    joint.Scale = new(scale.X, scale.Y, scale.Z);
            }
            ImGui.PopID();
            i++;
        }

        ImGui.End();
    }

    public void DrawStatistics()
    {
        ImGui.Begin("Statistics", windowFlags);

        ImGuiManager.TextCentered("Statistics");

        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 15f);

        ImGui.Text($"Vertices: {verticesCount}");
        ImGui.Text($"FPS: {Time.fps:F0}");
        ImGui.Text($"Frame time: {1000f / Math.Max(Time.fps, 1f):F2} ms");
        ImGui.End();
    }

    public void SceneControls()
    {
        ImGui.Begin("Scene Controls", windowFlags);

        ImGui.PushID("GameObjects");
        ImGuiManager.TextCentered("Game Objects");

        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 15f);
        for(int i = 0; i < scene.GameObjects.Count; i++)
        {
            var gameObject = scene.GameObjects[i];

            if (ImGui.CollapsingHeader(gameObject.Name)) {
                ImGui.PushID(i);

                var isActive = gameObject.IsActive;
                if (ImGui.Checkbox("Is Active", ref isActive))
                    gameObject.IsActive = isActive;

                var position = new System.Numerics.Vector3(
                    gameObject.Position.X, gameObject.Position.Y, gameObject.Position.Z
                );

                if(ImGui.DragFloat3("Position", ref position, 0.5f))
                    gameObject.Position = new(position.X, position.Y, position.Z);

                var rotation = gameObject.Rotation.ToEulerAngles();

                var angles = new System.Numerics.Vector3(
                    MathHelper.RadiansToDegrees(rotation.X),
                    MathHelper.RadiansToDegrees(rotation.Y),
                    MathHelper.RadiansToDegrees(rotation.Z)
                );

                if (ImGui.DragFloat3("Rotation", ref angles, 0.5f)) {
                    gameObject.Rotation = Quaternion.FromEulerAngles(
                        MathHelper.DegreesToRadians(angles.X),
                        MathHelper.DegreesToRadians(angles.Y),
                        MathHelper.DegreesToRadians(angles.Z)
                    );
                }

                var scale = new System.Numerics.Vector3(
                    gameObject.Scale.X, gameObject.Scale.Y, gameObject.Scale.Z
                );

                if(ImGui.DragFloat3("Scale", ref scale, 0.5f))
                    gameObject.Scale = new(scale.X, scale.Y, scale.Z);

                ImGui.PopID();
            }
        }
        ImGui.PopID();

        ImGui.End();
    }

    private void DrawLightingWindow()
    {
        ImGui.Begin("Lighting", windowFlags);

        ImGuiManager.TextCentered("Lighting");
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 15f);

        float Bias = bias;
        if (ImGui.DragFloat("Bias", ref Bias, 0.0005f, 0f, 0.3f))
            bias = Bias;

        float Radius = radius;
        if (ImGui.DragFloat("Radius", ref Radius, 0.0005f, 0f, 0.05f))
            radius = Radius;

        var Samples = samples;
        if (ImGui.DragInt("Samples", ref Samples, 1f, 0, 25))
            samples = Samples;

        if (ImGui.CollapsingHeader("Directional Light")) {
            DirectionalLight light = scene.DirectionalLight;

            var isActive = light.IsActive;
            if (ImGui.Checkbox("Is Active", ref isActive))
                light.IsActive = isActive;

            var castShadow = light.CastShadow;
            if (ImGui.Checkbox("Cast shadow", ref castShadow))
                light.CastShadow = castShadow;

            var direction = new System.Numerics.Vector3(
                light.Direction.X, light.Direction.Y, light.Direction.Z);

            if (ImGui.DragFloat3("Direction", ref direction, 0.05f)) {
                var newDirection = new Vector3(direction.X, direction.Y, direction.Z);

                if (newDirection.LengthSquared > 1e-6f)
                    light.Direction = Vector3.Normalize(newDirection);
            }

            var color = new System.Numerics.Vector3(
                light.Diffuse.X, light.Diffuse.Y, light.Diffuse.Z);

            if (ImGui.ColorEdit3("Color", ref color))
                light.Diffuse = new Vector3(color.X, color.Y, color.Z);

            float ambient = light.Ambient.X;
            if (ImGui.DragFloat("Ambient", ref ambient, 0.005f, 0f, 0.5f))
                light.Ambient = new Vector3(ambient);
        }

        ImGui.Separator();

        ImGui.PushID("PointLights");
        ImGuiManager.TextCentered("Point Lights");
        for (int i = 0; i < scene.PointLights.Count; i++) {
            var light = scene.PointLights[i];

            if (ImGui.CollapsingHeader($"Point Light {i + 1}")) {
                ImGui.PushID(i);

                var isActive = light.IsActive;
                if (ImGui.Checkbox("Is Active", ref isActive))
                    light.IsActive = isActive;

                var castShadow = light.CastShadow;
                if (ImGui.Checkbox("Cast shadow", ref castShadow))
                    light.CastShadow = castShadow;

                var position = new System.Numerics.Vector3(
                    light.Position.X, light.Position.Y, light.Position.Z);

                if (ImGui.DragFloat3("Position", ref position, 0.05f))
                    light.Position = new Vector3(position.X, position.Y, position.Z);

                var color = new System.Numerics.Vector3(
                    light.Diffuse.X, light.Diffuse.Y, light.Diffuse.Z);

                if (ImGui.ColorEdit3("Color", ref color))
                    light.Diffuse = new Vector3(color.X, color.Y, color.Z);

                ImGui.PopID();
            }
        }
        ImGui.PopID();
        ImGui.Separator();

        ImGui.PushID("SpotLights");
        ImGuiManager.TextCentered("Spot Lights");
        for (int i = 0; i < scene.SpotLights.Count; i++) {
            var light = scene.SpotLights[i];

            if (ImGui.CollapsingHeader($"Spot Light {i + 1}")) {
                ImGui.PushID(i);

                var isActive = light.IsActive;
                if (ImGui.Checkbox("Is Active", ref isActive))
                    light.IsActive = isActive;

                var castShadow = light.CastShadow;
                if (ImGui.Checkbox("Cast shadow", ref castShadow))
                    light.CastShadow = castShadow;

                var position = new System.Numerics.Vector3(
                    light.Position.X, light.Position.Y, light.Position.Z);

                if (ImGui.DragFloat3("Position", ref position, 0.05f))
                    light.Position = new Vector3(position.X,position.Y, position.Z);

                var direction = new System.Numerics.Vector3(
                    light.Direction.X, light.Direction.Y, light.Direction.Z);

                if (ImGui.DragFloat3("Direction", ref direction, 0.05f))
                    light.Direction = new Vector3(direction.X, direction.Y, direction.Z);

                var color = new System.Numerics.Vector3(
                    light.Diffuse.X, light.Diffuse.Y, light.Diffuse.Z);

                if (ImGui.ColorEdit3("Color", ref color))
                    light.Diffuse = new Vector3(color.X, color.Y, color.Z);

                ImGui.PopID();
            }
        }
        ImGui.PopID();
        ImGui.End();
    }
}