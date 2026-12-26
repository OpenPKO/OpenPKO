using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Effects;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Characters;

public class ItemEffectPlayer(EffectRenderer effectRenderer, IFollowedObject wearer, CharacterBody body,
    int characterId, ItemTable itemTable, RefineEffectTable refineEffectTable, GemTable gemTable,
    TextureCache textureCache, IReadOnlyList<EquipmentSlot>? effectSlots = null)
{
    private static readonly EquipmentSlot[] AllEffectSlots =
    [
        EquipmentSlot.Wings, EquipmentSlot.Cloak, EquipmentSlot.Fairy, EquipmentSlot.RearFairy,
        EquipmentSlot.GlowApparel,
    ];

    private static readonly int[] RefineSlots = [(int)EquipmentSlot.RightHand, (int)EquipmentSlot.LeftHand];

    private readonly IReadOnlyList<EquipmentSlot> _effectSlots = effectSlots ?? AllEffectSlots;

    private IReadOnlyList<ItemEffectPlay> _plays = [];

    private PlayGroup? _playing;

    private CharacterLook? _look;

    public void Play(CharacterLook? look)
    {
        _look = look;

        ApplyLights(look);

        var plays = look != null ? ListItemEffects(look).Concat(ListRefineEffects(look)).ToList() : [];

        if (_playing != null && plays.SequenceEqual(_plays))
        {
            return;
        }

        _playing?.Close();
        _playing = new PlayGroup(effectRenderer.Manager);
        _plays = plays;

        StartEffects(plays, _playing);
    }

    public void Stop()
    {
        _playing?.Close();
        _playing = null;
        _look = null;
    }

    private async void StartEffects(IReadOnlyList<ItemEffectPlay> plays, PlayGroup group)
    {
        foreach (var play in plays)
        {
            var entry = await effectRenderer.FindEntry(play.EffectId);

            if (group.IsClosed)
            {
                return;
            }

            if (entry != null
                && await effectRenderer.Start(entry, play.Followed, play.Follow, play.Dummy, loops: true, play.Scale,
                    play.Alpha) is { } started)
            {
                group.Add(started);
            }
        }
    }

    private async void ApplyLights(CharacterLook? look)
    {
        foreach (var slot in RefineSlots)
        {
            var texturePath = look != null ? FindLightTexturePath(look, slot) : null;
            var texture = texturePath != null ? await textureCache.Read(texturePath) : null;

            if (_look == look)
            {
                body.ShowItemLight(slot, texture);
            }
        }
    }

    private IEnumerable<ItemEffectPlay> ListItemEffects(CharacterLook look)
    {
        foreach (var slot in _effectSlots.Select(effectSlot => (int)effectSlot))
        {
            var itemId = look.GetItemId(slot);
            var apparelId = slot == (int)EquipmentSlot.Fairy && itemId != 0
                ? look.GetItemId((int)EquipmentSlot.FairyApparel)
                : 0;

            itemId = apparelId != 0 ? apparelId : itemId;

            if (itemId == 0 || !look.HasDurability(slot) || !itemTable.TryGetById(itemId, out var item))
            {
                continue;
            }

            foreach (var effect in item.Effects)
            {
                if (effect.Trigger != ItemEffectTrigger.Equipped
                    || (effect.CharacterIds is { Length: > 0 } characterIds && !characterIds.Contains(characterId)))
                {
                    continue;
                }

                yield return new ItemEffectPlay(wearer, effect.EffectId,
                    effect.Dummy != null ? FollowMode.Bind : FollowMode.Follow, (uint)(effect.Dummy ?? 0),
                    effect.Scale is { } scale ? new Vector3(scale.X, scale.Y, scale.Z) : null, null);
            }
        }
    }

    private IEnumerable<ItemEffectPlay> ListRefineEffects(CharacterLook look)
    {
        foreach (var slot in RefineSlots)
        {
            if (FindRefine(look, slot) is not { Entry: var refineEffects, Refine: var refine })
            {
                continue;
            }

            foreach (var effect in refineEffects.Effects)
            {
                if (effect.RefineType == refine.RefineType && effect.CharacterId == characterId
                                                           && effect.Level == refine.EffectLevel)
                {
                    yield return new ItemEffectPlay(body.GetHandItem(slot), effect.EffectId, FollowMode.Bind,
                        (uint)effect.Dummy, Vector3.One * effect.Scale, refine.Alpha);
                }
            }
        }
    }

    private string? FindLightTexturePath(CharacterLook look, int slot)
    {
        return FindRefine(look, slot) is { Entry: var entry, Refine: var refine }
            ? entry.Lights.FirstOrDefault(light => light.RefineType == refine.RefineType
                                                   && light.Level == refine.EffectLevel)?.TexturePath
            : null;
    }

    private HandRefine? FindRefine(CharacterLook look, int slot)
    {
        var forgeParameter = look.GetForgeParameter(slot);

        return forgeParameter != 0
               && refineEffectTable.TryGetById(body.GetHeldItemId(look, slot), out var entry)
               && ItemRefine.Read(forgeParameter, gemTable) is { } refine
            ? new HandRefine(entry, refine)
            : null;
    }

    private record HandRefine(RefineEffectEntry Entry, ItemRefine Refine);

    private record ItemEffectPlay(
        IFollowedObject Followed,
        int EffectId,
        FollowMode Follow,
        uint Dummy,
        Vector3? Scale,
        float? Alpha);
}
