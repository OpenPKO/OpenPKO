using OpenPKO.Client.Rendering.Effects;

namespace OpenPKO.Client.Tests.Rendering.Effects.Fidelity;

/// <summary>
/// The <c>rand()</c> function of the Microsoft C runtime, which the original uses. The same seed gives the same
/// numbers.
/// </summary>
internal class LinearCongruentialRandom(uint seed) : IRandomSource
{
    private uint _state = seed;

    public int Next()
    {
        _state = (_state * 214013) + 2531011;

        return (int)((_state >> 16) & 0x7FFF);
    }
}
