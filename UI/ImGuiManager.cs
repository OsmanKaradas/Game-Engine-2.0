using System.Numerics;
using ImGuiNET;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Desktop;

namespace ImGUI;

public readonly record struct ImGuiFont(string Path, float SizePixels);

/// <summary>Owns the ImGui context and this project's OpenTK/OpenGL backends.</summary>
public sealed class ImGuiManager : IDisposable
{
    private GameWindow? window;
    private bool platformInitialized;
    private bool rendererInitialized;
    private bool frameOpen;
    private bool disposed;

    private readonly List<ImFontPtr> fonts = new();
    public IReadOnlyList<ImFontPtr> Fonts => fonts;

    public void Initialize(GameWindow gameWindow, params ImGuiFont[] fontsToLoad)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (window is not null)
            throw new InvalidOperationException("ImGuiManager is already initialized.");

        window = gameWindow ?? throw new ArgumentNullException(nameof(gameWindow));
        ImGui.CreateContext();

        try
        {
            ApplyTheme();

            var io = ImGui.GetIO();
            foreach (var font in fontsToLoad)
            {
                if (font.SizePixels <= 0f)
                    throw new ArgumentOutOfRangeException(nameof(fontsToLoad), "Font sizes must be positive.");
                if (!File.Exists(font.Path))
                    throw new FileNotFoundException("ImGui font file was not found.", font.Path);

                // Load fonts at their intended pixel sizes for crisp text; don't scale a smaller atlas font.
                fonts.Add(io.Fonts.AddFontFromFileTTF(font.Path, font.SizePixels));
            }

            platformInitialized = ImguiImplOpenTK4.Init(gameWindow);
            rendererInitialized = ImguiImplOpenGL3.Init();
            if (!platformInitialized || !rendererInitialized)
                throw new InvalidOperationException("An ImGui backend failed to initialize.");
        }
        catch
        {
            ShutdownBackends();
            ImGui.DestroyContext();
            window = null;
            fonts.Clear();
            throw;
        }
    }

    public void BeginFrame()
    {
        EnsureInitialized();
        if (frameOpen)
            throw new InvalidOperationException("The previous ImGui frame has not been rendered.");

        ImguiImplOpenGL3.NewFrame();
        ImguiImplOpenTK4.NewFrame();
        ImGui.NewFrame();
        frameOpen = true;
    }

    public void Render()
    {
        EnsureInitialized();
        if (!frameOpen)
            throw new InvalidOperationException("Call BeginFrame before Render.");

        ImGui.Render();
        GL.Viewport(0, 0, window!.FramebufferSize.X, window.FramebufferSize.Y);
        ImguiImplOpenGL3.RenderDrawData(ImGui.GetDrawData());
        frameOpen = false;
    }

    public void Dispose()
    {
        if (disposed)
            return;

        if (window is not null)
        {
            ShutdownBackends();
            ImGui.DestroyContext();
            window = null;
        }

        fonts.Clear();
        disposed = true;
    }

    private void ShutdownBackends()
    {
        if (rendererInitialized)
        {
            ImguiImplOpenGL3.Shutdown();
            rendererInitialized = false;
        }

        if (platformInitialized)
        {
            ImguiImplOpenTK4.Shutdown();
            platformInitialized = false;
        }
    }

    private void EnsureInitialized()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (window is null || !platformInitialized || !rendererInitialized)
            throw new InvalidOperationException("Initialize ImGuiManager before using it.");
    }

    private static void ApplyTheme()
    {
        ImGui.StyleColorsDark();

        var style = ImGui.GetStyle();
        style.WindowRounding = 7f;
        style.FrameRounding = 4f;
        style.GrabRounding = 4f;
        style.WindowPadding = new Vector2(12f, 12f);
        style.FramePadding = new Vector2(8f, 5f);
        style.ItemSpacing = new Vector2(8f, 7f);

        var colors = style.Colors;
        colors[(int)ImGuiCol.WindowBg] = new Vector4(0.10f, 0.11f, 0.14f, 1f);
        colors[(int)ImGuiCol.FrameBg] = new Vector4(0.16f, 0.18f, 0.22f, 1f);
        colors[(int)ImGuiCol.Button] = new Vector4(0.20f, 0.35f, 0.55f, 1f);
        colors[(int)ImGuiCol.ButtonHovered] = new Vector4(0.25f, 0.45f, 0.70f, 1f);
        colors[(int)ImGuiCol.ButtonActive] = new Vector4(0.15f, 0.30f, 0.50f, 1f);
    }

    public static void TextCentered(string text)
    {
        var padding = ImGui.GetStyle().WindowPadding.X;
        float contentWidth = ImGui.GetWindowWidth() - 2f * padding;
        float textWidth = ImGui.CalcTextSize(text).X;

        ImGui.SetCursorPosX(
            padding + Math.Max(0f, (contentWidth - textWidth) * 0.5f));

        ImGui.TextUnformatted(text);
    }

    public static bool ButtonCentered(string label, float width = 120f)
    {
        float windowWidth = ImGui.GetWindowWidth();
        ImGui.SetCursorPosX((windowWidth - width) * 0.5f);
        return ImGui.Button(label, new System.Numerics.Vector2(width, 0f));
    }
}
