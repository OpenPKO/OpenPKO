using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Textures;

namespace OpenPKO.Client.Core;

public class ServerContent
{
    public ServerContent(string folder, string? modelCacheRoot = null)
    {
        ContentRoot = new ContentRoot(folder);
        ModelFactory = new ModelFactory(ContentRoot.Folder, modelCacheRoot);
        TableReader = new TableReader(ContentRoot.Source);
        TextureCache = new TextureCache(new TextureReader(ContentRoot.Source));
        EffectLibrary = new EffectLibrary(ContentRoot.Source);
    }

    public ContentRoot ContentRoot { get; }

    public ModelFactory ModelFactory { get; }

    public TableReader TableReader { get; }

    public TextureCache TextureCache { get; }

    public EffectLibrary EffectLibrary { get; }
}
