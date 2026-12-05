using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Rendering;

public class Game1 : GameWindow
{
    int width, height;
    float deltaTime;
    Camera camera;
    Shader shader, depthShader, depthCubemapShader;
    Mesh cubeMesh, planeMesh, sphereMesh;
    Scene scene = new();
    Renderer renderer = new();

    public Game1(int width, int height) : base(GameWindowSettings.Default,  new NativeWindowSettings
        {
            ClientSize = new Vector2i(width, height),
            APIVersion = new Version(4, 0),
            Profile = ContextProfile.Core
        })
    {
        this.CenterWindow(new Vector2i(width, height));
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
        scene.AddGameObject(new() { Mesh = planeMesh, Position = new(0f, -1f, 0f), Scale = new(20f, 1f, 20f) });
        scene.AddGameObject(new() { Mesh = sphereMesh, Scale = new(0.1f) });

        //  ----------------------------------------------- TEXTURES -------------------------------------------------

        shader.Use();
        Texture diffuseTexture = new Texture("container2.png");
        Texture specularTexture = new Texture("container2_specular.png");

        foreach(var obj in scene.GameObjects)
        {
            if(obj.Mesh != cubeMesh) continue;
            obj.Material = new(diffuseTexture, specularTexture, 32f);
        }
        //  ----------------------------------------------- LIGHTS -------------------------------------------------

        scene.SetDirectionalLight(new(true)
        {
            Direction = new(-0.2f, -0.5f, -0.3f),
            Ambient = new(0.25f),
            Diffuse = new(0.25f),
            Specular = new(0.5f)
        });

        scene.AddPointLight(new(new(0f, 0f, 2f), true){ Diffuse = new(0.7f, 0f, 0.2f)});
        scene.AddSpotLight(new(new(-5f, 4f, 2f), new(0f, -1f, 0f), true){
            Diffuse = new(0.2f, 0.1f, 1.1f),
            Linear = 0.045f,
            Quadratic = 0.0075f,
            InnerCutoff = 12.5f
        });
        renderer.Initialize(width, height, shader, scene);
    }

    protected override void OnRenderFrame(FrameEventArgs e)
    {
        base.OnRenderFrame(e);

        renderer.Render(scene, shader, depthShader, depthCubemapShader, camera);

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

        cubeMesh?.Delete();
        planeMesh?.Delete();
        sphereMesh?.Delete();

        shader?.Delete();
        depthShader?.Delete();
        depthCubemapShader?.Delete();

        base.OnUnload();
    }
}