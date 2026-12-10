using OpenTK.Graphics.OpenGL4;

public class Renderer
{
    private int width;
    private int height;

    private ShadowRenderer shadowRenderer;

    public void Initialize(int width, int height, Shader shader, Scene scene)
    {
        this.width = width;
        this.height = height;

        shadowRenderer = new ShadowRenderer();
        shadowRenderer.Initialize();

        // Set texture units.
        shader.Use();

        shader.SetInt("material.diffuse", 0);
        shader.SetInt("material.specular", 1);
        shader.SetInt("dirShadowTexture", 2);
        shader.SetInt("pointShadowTexture", 3);
        shader.SetInt("spotShadowTexture", 4);
    }

    public void Render(Scene scene, Shader shader, Shader depthShader, Shader depthCubemapShader, Camera camera)
    {
        GL.CullFace(TriangleFace.Front);
        // 1. Render all shadow maps.
        shadowRenderer.Render(scene, depthShader, depthCubemapShader);
        GL.CullFace(TriangleFace.Back);

        // 2. Restore the window viewport.
        GL.Viewport(0, 0, width, height);
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        // 3. Render the visible scene.
        RenderScene(scene, shader, camera);
    }

    private void RenderScene(Scene scene, Shader shader, Camera camera)
    {
        shader.Use();

        // Camera uniforms.
        shader.SetMatrix4("projection", camera.GetProjectionMatrix((float)width / (float)height));
        shader.SetMatrix4("view", camera.GetViewMatrix());
        shader.SetVector3("viewPos", camera.Position);
        shader.SetFloat("farPlane", 25f);

        // Shadow maps.
        shadowRenderer.BindShadowMaps();
        shadowRenderer.Upload(shader, scene);

        // Lighting uniforms.
        scene.UploadLights(shader);

        // Draw objects.
        foreach (var obj in scene.GameObjects)
        {
            if(!obj.IsActive || obj.Mesh == null) continue;

            if(obj.Armature != null) obj.Armature.UploadTransforms(shader);

            shader.SetBool("material.useTexture", false);
            shader.SetFloat("material.shininess", 32f);

            if (obj.Material != null)
            {
                obj.Material.DiffuseTexture.Use(TextureUnit.Texture0);
                obj.Material.SpecularTexture.Use(TextureUnit.Texture1);
                shader.SetFloat("material.shininess", obj.Material.Shininess);
                shader.SetBool("material.useTexture", true);
            }

            shader.SetMatrix4("model", obj.GetModelMatrix());

            //if(obj.Armature != null) obj.Mesh.UpdateSkinnedBounds(obj.Armature.ComputeFinalMatrices());

            obj.Mesh.Draw();
        }
    }
    public void Resize(int width, int height)
    {
        this.width = width;
        this.height = height;
    }

    public void Dispose()
    {
        shadowRenderer.Dispose();
    }
}