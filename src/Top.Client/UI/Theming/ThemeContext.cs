using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Top.Content;

namespace Top.Client.UI.Theming;

public class ThemeContext
{
    private static readonly string[] FallbackFontPaths = ["res://UI/Theming/Themes/base/fonts/simsun.ttc"];

    private readonly ResolvedTheme _theme;

    private readonly Func<string, FontFile> _openFile;

    private readonly Func<string, Image?> _openImage;

    private readonly Dictionary<string, FontFile> _files = new();

    private readonly Dictionary<string, Image?> _images = new();

    private readonly Dictionary<(FontKey Key, FontWeight Weight, int GlyphSpacing), FontVariation> _fonts = new();

    private Godot.Collections.Array<Font>? _fallbacks;

    private ThemeContext(ResolvedTheme theme, Func<string, FontFile> openFile, Func<string, Image?> openImage)
    {
        _theme = theme;
        _openFile = openFile;
        _openImage = openImage;
    }

    public static async Task<IReadOnlyDictionary<string, byte[]>> ReadFiles(ResolvedTheme theme, IContentSource source)
    {
        var files = new Dictionary<string, byte[]>();

        var fontPaths = theme.Values.Values.OfType<ThemeFontSource>().SelectMany(font => font.Paths);
        var cursorPaths = theme.Values.Values.OfType<ThemeCursor>().Select(cursor => cursor.ImagePath);

        foreach (var path in fontPaths.Concat(cursorPaths).Distinct())
        {
            files[path] = await source.Read(path);
        }

        return files;
    }

    public static ThemeContext FromBytes(ResolvedTheme theme, IReadOnlyDictionary<string, byte[]> files)
    {
        return new ThemeContext(theme, path => CreateFontFile(files[path]), path => CreateImage(files[path]));
    }

    public static ThemeContext FromImported(ResolvedTheme theme, string resourceFolder)
    {
        return new ThemeContext(theme, path => GD.Load<FontFile>($"{resourceFolder}/{path}"),
            path => GD.Load<Texture2D>($"{resourceFolder}/{path}")?.GetImage());
    }

    public Color Get(ColorKey key)
    {
        return _theme.Get(key);
    }

    public float Get(ShapeKey key)
    {
        return _theme.Get(key);
    }

    public ThemeShadow Get(ShadowKey key)
    {
        return _theme.Get(key);
    }

    public ThemeCursor Get(CursorStateKey key)
    {
        return _theme.Get(key);
    }

    public Image? OpenImage(string path)
    {
        if (!_images.TryGetValue(path, out var image))
        {
            image = _openImage(path);
            _images[path] = image;
        }

        return image;
    }

    public Font Get(FontKey key, FontWeight weight, int glyphSpacing = 0)
    {
        if (!key.Weights.Contains(weight))
        {
            throw new ArgumentException($"the font key {key.Name} does not declare the weight {weight}", nameof(weight));
        }

        if (_fonts.TryGetValue((key, weight, glyphSpacing), out var font))
        {
            return font;
        }

        var source = _theme.Get(key);

        font = new FontVariation
        {
            BaseFont = OpenFile(source.VariableFile ?? source.Files[weight]),
            Fallbacks = _fallbacks ??= new Godot.Collections.Array<Font>(FallbackFontPaths.Select(GD.Load<FontFile>)),
            SpacingGlyph = glyphSpacing
        };

        if (source.VariableFile != null)
        {
            font.VariationOpentype = new Godot.Collections.Dictionary
            {
                { TextServerManager.GetPrimaryInterface().NameToTag("wght"), (int)weight }
            };
        }

        _fonts[(key, weight, glyphSpacing)] = font;

        return font;
    }

    private FontFile OpenFile(string path)
    {
        if (!_files.TryGetValue(path, out var file))
        {
            file = _openFile(path);
            _files[path] = file;
        }

        return file;
    }

    private static Image? CreateImage(byte[] data)
    {
        var image = new Image();

        return image.LoadPngFromBuffer(data) == Error.Ok ? image : null;
    }

    private static FontFile CreateFontFile(byte[] data)
    {
        return new FontFile
        {
            Data = data,
            Antialiasing = TextServer.FontAntialiasing.Gray,
            GenerateMipmaps = false,
            DisableEmbeddedBitmaps = true,
            MultichannelSignedDistanceField = false,
            AllowSystemFallback = true,
            ForceAutohinter = false,
            ModulateColorGlyphs = false,
            Hinting = TextServer.Hinting.Light,
            SubpixelPositioning = TextServer.SubpixelPositioning.Auto,
            KeepRoundingRemainders = true,
            Oversampling = 0
        };
    }
}
