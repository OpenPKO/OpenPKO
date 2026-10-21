using Top.Client.Rendering.Effects;
using Top.Client.Rendering.Models;
using Top.Client.Rendering.Textures;

namespace Top.Client.Core;

public class ServerContent
{
    public ServerContent(string folder, string? modelCacheFolder = null)
    {
        ContentRoot = new ContentRoot(folder);
        ModelFactory = new ModelFactory(ContentRoot.Folder, modelCacheFolder);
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
