using Godot;

namespace OpenPKO.Client.Rendering.Textures;

public static class GreyscaleTexture
{
    public static Texture2D Create(Texture2D texture)
    {
        var image = texture.GetImage();

        if (image.IsCompressed())
        {
            image.Decompress();
        }

        image.Convert(Image.Format.La8);
        image.Convert(Image.Format.Rgba8);

        return ImageTexture.CreateFromImage(image);
    }
}
