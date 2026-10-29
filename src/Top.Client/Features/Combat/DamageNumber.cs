using System;
using System.Collections.Generic;
using System.Linq;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;

namespace Top.Client.Features.Combat;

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

            AddHealthChange(numbers, target, hit.Target, hurtsPlayer, mainCharacterId);
        }

        if (source != null && hit.Source is { } sourceResult)
        {
            AddHealthChange(numbers, source, sourceResult, HurtsPlayer(source, hit.WorldId == mainCharacterId),
                mainCharacterId);
        }

        return numbers;
    }

    public static IReadOnlyList<DamageNumber> ListForChange(CharacterState character, int health)
    {
        return [CreateHealthChange(character, health, HurtsPlayer(character, isFromMainCharacter: false), 0)];
    }

    private static void AddHealthChange(List<DamageNumber> numbers, CharacterState character, HitResult result,
        bool hurtsPlayer, uint mainCharacterId)
    {
        if (result.Attributes.Health is { } health && !(result.IsDead && character.WorldId == mainCharacterId))
        {
            numbers.Add(CreateHealthChange(character, health, hurtsPlayer,
                numbers.Count(number => number.WorldId == character.WorldId)));
        }
    }

    private static DamageNumber CreateHealthChange(CharacterState character, int health, bool hurtsPlayer,
        int order)
    {
        var change = health - character.Health;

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
