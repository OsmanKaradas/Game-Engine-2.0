using StbImageSharp;
using OpenTK.Graphics.OpenGL4;

public class Texture
{
    public int Handle;
    public Texture(string path)
    {
        Handle = GL.GenTexture();
        Use();
        StbImage.stbi_set_flip_vertically_on_load(1);

        // Load the image.
        ImageResult image = ImageResult.FromStream(File.OpenRead("Assets/Textures/" + path), ColorComponents.RedGreenBlueAlpha);
        GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Srgb8Alpha8, image.Width, image.Height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, image.Data);

        // Generate mipmaps
        GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);

        // Minification filter
        GL.TexParameter(
            TextureTarget.Texture2D,
            TextureParameterName.TextureMinFilter,
            (int)TextureMinFilter.LinearMipmapLinear
        );

        // Magnification filter
        GL.TexParameter(
            TextureTarget.Texture2D,
            TextureParameterName.TextureMagFilter,
            (int)TextureMagFilter.Linear
        );

        // Horizontal wrapping
        GL.TexParameter(
            TextureTarget.Texture2D,
            TextureParameterName.TextureWrapS,
            (int)TextureWrapMode.Repeat
        );

        // Vertical wrapping
        GL.TexParameter(
            TextureTarget.Texture2D,
            TextureParameterName.TextureWrapT,
            (int)TextureWrapMode.Repeat
        );

    }

    public void Use(TextureUnit unit = TextureUnit.Texture0)
    {
        GL.ActiveTexture(unit);
        GL.BindTexture(TextureTarget.Texture2D, Handle);
    }

    public void Delete()
    {
        GL.DeleteTexture(Handle);
    }
}