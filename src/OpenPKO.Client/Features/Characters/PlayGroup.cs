using System.Collections.Generic;
using Top.Client.Rendering.Effects;

namespace Top.Client.Features.Characters;

public class PlayGroup(EffectManager manager)
{
    private readonly List<int> _ids = [];

    public bool IsClosed { get; private set; }

    public void Add(int id)
    {
        if (IsClosed)
        {
            manager.Stop(id);

            return;
        }

        _ids.Add(id);
    }

    public void Close()
    {
        IsClosed = true;

        foreach (var id in _ids)
        {
            manager.Stop(id);
        }

        _ids.Clear();
    }
}
