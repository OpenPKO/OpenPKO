using System.Threading;
using System.Threading.Tasks;
using OpenPKO.Content;
using OpenPKO.Contracts.Assets.Maps;

namespace OpenPKO.Client.Features.Maps;

public class MapReader(IContentSource contentSource)
{
    public Task<MapFileReader> Open(string path, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => MapFileReader.Open(contentSource.Open(path)), cancellationToken);
    }
}
