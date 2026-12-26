using System;
using System.Collections.Generic;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Characters;

public record ItemRefine(int RefineType, int TotalLevel)
{
    public const int GemSlotCount = 3;

    private const int GemSlotBase = 1000;

    private const int GemDataPerLevel = 10;

    private const int SocketPlace = 1_000_000_000;

    private const int NoGlowClass = -1;

    private const int LevelsPerEffectLevel = 4;

    private const int MaxEffectLevel = 3;

    private const int FullAlphaLevel = 13;

    private static readonly float[] LevelAlphas = [80f, 140f, 200f, 255f];

    public int EffectLevel => TotalLevel >= 1 ? Math.Min((TotalLevel - 1) / LevelsPerEffectLevel, MaxEffectLevel) : 0;

    public float Alpha
    {
        get
        {
            if (TotalLevel <= 1)
            {
                return LevelAlphas[0] / 255f;
            }

            if (TotalLevel >= FullAlphaLevel)
            {
                return 1f;
            }

            var level = (TotalLevel - 1) / LevelsPerEffectLevel;
            var step = (TotalLevel - 1) % LevelsPerEffectLevel / (float)LevelsPerEffectLevel;

            return (LevelAlphas[level] + (step * (LevelAlphas[level + 1] - LevelAlphas[level]))) / 255f;
        }
    }

    public static int Forge(int sockets, IReadOnlyList<InsertedGem> gems)
    {
        var forgeParameter = sockets * SocketPlace;

        for (var slot = 0; slot < gems.Count && slot < GemSlotCount; slot++)
        {
            forgeParameter += (gems[slot].GemId * GemDataPerLevel + gems[slot].Level)
                              * (int)Math.Pow(GemSlotBase, GemSlotCount - 1 - slot);
        }

        return forgeParameter;
    }

    public static ItemRefine? Read(int forgeParameter, GemTable gems)
    {
        var value = unchecked((uint)forgeParameter);
        var glowClasses = new[] { NoGlowClass, NoGlowClass, NoGlowClass };
        var gemCount = 0;
        var totalLevel = 0;

        for (var slot = 0; slot < GemSlotCount; slot++)
        {
            var gemData = value / (uint)Math.Pow(GemSlotBase, GemSlotCount - 1 - slot) % GemSlotBase;

            if (!gems.TryGetById((int)(gemData / GemDataPerLevel), out var gem))
            {
                continue;
            }

            glowClasses[gemCount++] = gem.GlowClass;
            totalLevel += (int)(gemData % GemDataPerLevel);
        }

        var refineType = SelectRefineType(glowClasses[0], glowClasses[1], glowClasses[2]);

        return refineType == 0 ? null : new ItemRefine(refineType, totalLevel);
    }

    private static int SelectRefineType(int first, int second, int third)
    {
        if (first == second || first == third)
        {
            first = NoGlowClass;
        }

        if (second == third)
        {
            second = NoGlowClass;
        }

        var sum = first + second + third;
        var product = first * second * third;

        if (product > 0)
        {
            return sum switch
            {
                -1 => 1,
                0 => 2,
                1 => 3,
                2 => 4,
                6 => 11,
                7 => 12,
                8 => 13,
                9 => 14,
                _ => 0,
            };
        }

        if (product < 0)
        {
            return sum switch
            {
                2 => 5,
                3 => 6,
                4 when product == -4 => 7,
                4 when product == -6 => 8,
                5 => 9,
                6 => 10,
                _ => 0,
            };
        }

        return 0;
    }
}
