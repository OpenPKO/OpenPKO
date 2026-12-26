namespace OpenPKO.Client.UI.Fonts;

public record PictureFontLayout(int FontSize, int PictureSize, int Ascent, int Descent)
{
    public int PictureTop => (Ascent - Descent + PictureSize) / 2;
}
