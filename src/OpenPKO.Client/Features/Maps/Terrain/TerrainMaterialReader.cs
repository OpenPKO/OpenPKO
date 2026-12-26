using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Content;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.Maps.Terrain;

public static class TerrainMaterialReader
{
    private const string ShaderPath = "res://Features/Maps/Terrain/Assets/Terrain.gdshader";

    public static async Task<ShaderMaterial> Read(IContentSource contentSource, TerrainTable terrainTable,
        CancellationToken cancellationToken = default)
    {
        var textureReader = new TextureReader(contentSource);
        var terrainTextures = await new TextureArrayReader(textureReader)
            .Read(SelectTexturePaths(terrainTable), cancellationToken);
        var maskAtlas = await ReadMaskAtlas(textureReader);
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(ShaderPath) };

        material.SetShaderParameter("terrain_textures", terrainTextures);
        material.SetShaderParameter("mask_atlas", maskAtlas);

        return material;
    }

    public static bool HasTexture(TerrainEntry terrain)
    {
        return terrain.Id > 0 && !string.IsNullOrEmpty(terrain.TexturePath);
    }

    private static string[] SelectTexturePaths(TerrainTable terrains)
    {
        var paths = new string[terrains.Select(terrain => terrain.Id).Prepend(0).Max() + 1];

        foreach (var terrain in terrains)
        {
            if (HasTexture(terrain))
            {
                paths[terrain.Id] = terrain.TexturePath;
            }
        }

        return paths;
    }

    private static async Task<Texture2D> ReadMaskAtlas(TextureReader textureReader)
    {
        var image = await textureReader.Read(MapTexturePaths.MaskAtlas)
            ?? TextureReader.CreateWhiteImage(1);

        image.Convert(Image.Format.Rgba8);

        return ImageTexture.CreateFromImage(image);
    }
}
