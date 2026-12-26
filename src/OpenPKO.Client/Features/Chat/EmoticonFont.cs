using System.Linq;
using Godot;
using OpenPKO.Client.UI.Fonts;

namespace OpenPKO.Client.Features.Chat;

public static class EmoticonFont
{
    private const string AnyScript = "*";

    public static FontFile Create(EmoticonSet emoticons, PictureFontLayout layout)
    {
        var pictures = emoticons.Emoticons.Select(emoticon => EncodePicture(emoticon.Picture, layout.PictureSize))
            .ToArray();
        var font = new FontFile
        {
            Data = PictureFontWriter.Write(layout, EmoticonCharacter.First, pictures),
            GenerateMipmaps = false,
            AllowSystemFallback = false,
            Hinting = TextServer.Hinting.None,
            SubpixelPositioning = TextServer.SubpixelPositioning.Disabled
        };

        font.SetScriptSupportOverride(AnyScript, true);

        return font;
    }

    private static byte[] EncodePicture(Texture2D? picture, int size)
    {
        var image = picture?.GetImage() ?? Image.CreateEmpty(size, size, useMipmaps: false, Image.Format.Rgba8);

        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        image.Resize(size, size, Image.Interpolation.Bilinear);

        return image.SavePngToBuffer();
    }
}
