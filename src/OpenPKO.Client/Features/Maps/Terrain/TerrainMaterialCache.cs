using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Content;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.Maps.Terrain;

public class TerrainMaterialCache(IContentSource contentSource, TableReader tableReader)
{
    private ShaderMaterial? _material;

    private HashSet<int> _terrainIds = [];

    public async Task<ShaderMaterial> Find(IEnumerable<int> terrainIds, CancellationToken cancellationToken = default)
    {
        var missingIds = terrainIds.Where(id => !_terrainIds.Contains(id)).ToList();

        if (_material != null && missingIds.Count == 0)
        {
            return _material;
        }

        tableReader.RemoveCached(TerrainTable.Path);

        var terrains = await tableReader.ReadTerrains(cancellationToken);
        var texturedIds = terrains.Where(TerrainMaterialReader.HasTexture).Select(terrain => terrain.Id).ToHashSet();

        if (_material != null && !missingIds.Any(texturedIds.Contains))
        {
            return _material;
        }

        _material = await Task.Run(() => TerrainMaterialReader.Read(contentSource, terrains, cancellationToken),
            cancellationToken);
        _terrainIds = texturedIds;

        return _material;
    }
}
