using System;

namespace OpenPKO.Client.Rendering.Effects;

public class SharedRandomSource : IRandomSource
{
    private const int Range = 32768;

    public int Next()
    {
        return Random.Shared.Next(Range);
    }
}
