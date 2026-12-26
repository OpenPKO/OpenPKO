using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Contracts.Assets.Ui;

namespace OpenPKO.Client.Features.Chat;

public class EmoticonSet(IReadOnlyList<Emoticon> emoticons)
{
    public IReadOnlyList<Emoticon> Emoticons { get; } = emoticons;

    public static async Task<EmoticonSet> Load(TextureCache textures)
    {
        var pictures = await Task.WhenAll(Enumerable.Range(0, EmoticonFile.Count)
            .Select(index => textures.Read(EmoticonFile.ContentPath(index))));

        return new EmoticonSet(pictures.Select((picture, index) => new Emoticon(index, picture)).ToArray());
    }
}
