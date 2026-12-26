using System.Threading;
using System.Threading.Tasks;
using Top.Content;
using Top.Contracts.Assets.Maps;

namespace Top.Client.Features.Maps;

public class MapReader(IContentSource contentSource)
{
    public Task<MapFileReader> Open(string path, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => MapFileReader.Open(contentSource.Open(path)), cancellationToken);
    }
}
