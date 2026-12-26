using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Characters;

public class CharacterRegistry(
    Node3D characterRoot,
    NameplateLayer nameplates,
    CharacterTable characterTable,
    ModelFactory modelFactory,
    TextureCache textureCache,
    RigTable rigTable,
    ItemTable itemTable,
    RefineEffectTable refineEffectTable,
    GemTable gemTable,
    ShipTable shipTable,
    ShipPartTable shipPartTable,
    MapGrid mapGrid,
    EffectRenderer effectRenderer,
    HitQueue hitQueue,
    SkillStateTable skillStateTable,
    PositionalSound positionalSound)
{
    private readonly Dictionary<uint, Character> _characters = new Dictionary<uint, Character>();

    private readonly Dictionary<uint, ServerMotion> _serverMotions = new Dictionary<uint, ServerMotion>();

    private bool _areMountsShown = true;

    private bool _areStallsShown = true;

    private bool _areShadowsCast = true;

    public event Action<Character>? CharacterAdded;

    public event Action<Character>? CharacterRemoved;

    public IEnumerable<Character> Characters => _characters.Values;

    public CharacterTable CharacterTable => characterTable;

    public ItemTable ItemTable => itemTable;

    public RefineEffectTable RefineEffectTable => refineEffectTable;

    public GemTable GemTable => gemTable;

    public Character Add(CharacterState state, CharacterState player)
    {
        var character = Character.Create(state, FindEntry(state), modelFactory, textureCache, rigTable, itemTable,
            refineEffectTable, gemTable, shipTable, shipPartTable, mapGrid, nameplates, effectRenderer, hitQueue, player,
            skillStateTable, characterTable, positionalSound);

        character.ChangeMountShown(_areMountsShown);
        character.ChangeStallShown(_areStallsShown);
        character.ChangeShadowCast(_areShadowsCast);
        characterRoot.AddChild(character);

        _characters[state.WorldId] = character;

        if (state.WorldId != player.WorldId)
        {
            _serverMotions[state.WorldId] = new ServerMotion(character);
        }

        CharacterAdded?.Invoke(character);

        return character;
    }

    public Character? Find(uint worldId)
    {
        return _characters.GetValueOrDefault(worldId);
    }

    public ServerMotion? FindServerMotion(uint worldId)
    {
        return _serverMotions.GetValueOrDefault(worldId);
    }

    public void MoveAlong(uint worldId, IReadOnlyList<System.Numerics.Vector2> points, MoveStates moveState)
    {
        if (_serverMotions.TryGetValue(worldId, out var serverMotion))
        {
            serverMotion.MoveAlong(points, moveState);
        }
    }

    public void ChangePlayer(CharacterState player)
    {
        nameplates.ChangePlayer(player);

        foreach (var character in _characters.Values)
        {
            character.ChangePlayer(player);
        }
    }

    public void ChangeMountsShown(bool areMountsShown)
    {
        _areMountsShown = areMountsShown;

        foreach (var character in _characters.Values)
        {
            character.ChangeMountShown(areMountsShown);
        }
    }

    public void ChangeShadowCast(bool areShadowsCast)
    {
        _areShadowsCast = areShadowsCast;

        foreach (var character in _characters.Values)
        {
            character.ChangeShadowCast(areShadowsCast);
        }
    }

    public bool AreStallsShown => _areStallsShown;

    public void ChangeStallsShown(bool areStallsShown)
    {
        _areStallsShown = areStallsShown;

        foreach (var character in _characters.Values)
        {
            character.ChangeStallShown(areStallsShown);
        }
    }

    public void Detach(uint worldId)
    {
        if (!_characters.TryGetValue(worldId, out var character) || !character.IsInsideTree())
        {
            return;
        }

        character.Motion.Stop();
        character.SkillStates.Clear();

        nameplates.Remove(character.Nameplate);
        characterRoot.RemoveChild(character);
    }

    public Character? Reattach(CharacterState state)
    {
        if (!_characters.TryGetValue(state.WorldId, out var character) || character.IsInsideTree())
        {
            return null;
        }

        characterRoot.AddChild(character);
        nameplates.Add(character.Nameplate);

        character.Motion.SnapTo(new Vector2(state.Position.X, state.Position.Y));
        character.ChangeTeamLeader(state.TeamLeaderId);
        character.ChangeSide(state.Side);
        character.ChangeGuild(state.GuildId, state.GuildName, state.GuildMotto, state.GuildPermission);
        character.ChangePlayerKilling(state.PlayerKilling);

        return character;
    }

    public void Remove(uint worldId)
    {
        _serverMotions.Remove(worldId);

        if (_characters.Remove(worldId, out var character))
        {
            Free(character);
        }
    }

    public void RemoveAll()
    {
        foreach (var character in _characters.Values)
        {
            Free(character);
        }

        _characters.Clear();
        _serverMotions.Clear();
    }

    private void Free(Character character)
    {
        character.SkillStates.Clear();
        CharacterRemoved?.Invoke(character);

        nameplates.Remove(character.Nameplate);
        character.Nameplate.QueueFree();
        character.GetParent()?.RemoveChild(character);
        character.QueueFree();
    }

    private CharacterEntry FindEntry(CharacterState state)
    {
        return characterTable.TryGetById(state.TypeId, out var entry)
            ? entry
            : throw new KeyNotFoundException(
                $"the character table has no row {state.TypeId} for {state.Name}");
    }
}
