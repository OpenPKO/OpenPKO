using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Features.Combat;

public record DamageNumber(uint WorldId, string Texture, int? Amount, int Order)
{
    private const float RiseStep = 0.5f;

    private const string HurtsPlayerSuffix = "2";

    private static readonly TimeSpan StartGap = TimeSpan.FromMilliseconds(100);

    public string TexturePath => $"textures/effect/{Texture}.png";

    public TimeSpan Delay => StartGap * Order;

    public float Rise => RiseStep * Order;

    public static IReadOnlyList<DamageNumber> ListForHit(CharacterHitEvent hit, CharacterState? target,
        CharacterState? source, uint mainCharacterId)
    {
        var numbers = new List<DamageNumber>();

        if (target != null)
        {
            var hurtsPlayer = HurtsPlayer(target, hit.SourceId == mainCharacterId);

            if (hit.IsMissed)
            {
                numbers.Add(new DamageNumber(target.WorldId, SelectTexture("submiss", hurtsPlayer), null, 0));
            }

            AddHpChange(numbers, target, hit.Target, hurtsPlayer, mainCharacterId);
        }

        if (source != null && hit.Source is { } sourceResult)
        {
            AddHpChange(numbers, source, sourceResult, HurtsPlayer(source, hit.WorldId == mainCharacterId),
                mainCharacterId);
        }

        return numbers;
    }

    public static IReadOnlyList<DamageNumber> ListForChange(CharacterState character, int hp)
    {
        return [CreateHpChange(character, hp, HurtsPlayer(character, isFromMainCharacter: false), 0)];
    }

    private static void AddHpChange(List<DamageNumber> numbers, CharacterState character, HitResult result,
        bool hurtsPlayer, uint mainCharacterId)
    {
        if (result.Attributes.Hp is { } hp && !(result.IsDead && character.WorldId == mainCharacterId))
        {
            numbers.Add(CreateHpChange(character, hp, hurtsPlayer,
                numbers.Count(number => number.WorldId == character.WorldId)));
        }
    }

    private static DamageNumber CreateHpChange(CharacterState character, int hp, bool hurtsPlayer,
        int order)
    {
        var change = hp - character.Hp;

        return new DamageNumber(character.WorldId, SelectTexture(change < 0 ? "subblood" : "addblood", hurtsPlayer),
            Math.Abs(change), order);
    }

    private static bool HurtsPlayer(CharacterState target, bool isFromMainCharacter)
    {
        return target.ControlType != CharacterControlType.Monster && !isFromMainCharacter;
    }

    private static string SelectTexture(string name, bool hurtsPlayer)
    {
        return hurtsPlayer ? name + HurtsPlayerSuffix : name;
    }
}
