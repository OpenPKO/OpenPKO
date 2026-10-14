using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Top.Contracts.Tables.Items
{
    public class ItemEntry : TableEntry
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("iconPath")] public string IconPath;
        [JsonProperty("typeId")] public int TypeId;
        [JsonProperty("equipSlots")] public int[] EquipSlots;
        [JsonProperty("modelPaths")] public Dictionary<int, string> ModelPaths;
        [JsonProperty("tradeable")] public bool Tradeable;
        [JsonProperty("pickable")] public bool Pickable;
        [JsonProperty("discardable")] public bool Discardable;
        [JsonProperty("deletable")] public bool Deletable;
        [JsonProperty("maxStackSize")] public int MaxStackSize;
        [JsonProperty("price")] public int Price;
        [JsonProperty("requiredLevel")] public int RequiredLevel;
        [JsonProperty("allowedJobIds")] public int[] AllowedJobIds = new int[0];
        [JsonProperty("allowedCharacterIds")] public int[] AllowedCharacterIds = new int[0];
        [JsonProperty("occupiedSlots")] public int[] OccupiedSlots = new int[0];
        [JsonProperty("stats")] public Dictionary<CharacterStat, ItemStatBonus> Stats =
            new Dictionary<CharacterStat, ItemStatBonus>();
        [JsonProperty("durability")] public ItemRange Durability = new ItemRange();
        [JsonProperty("energy")] public ItemRange Energy = new ItemRange();
        [JsonProperty("maxSockets")] public int MaxSockets;
        [JsonProperty("forge")] public ItemForge Forge = new ItemForge();
        [JsonProperty("useScript")] public string UseScript;
        [JsonProperty("description")] public string Description;
        [JsonProperty("cooldown")] public float Cooldown;

        public string ModelPathFor(int rigId)
        {
            return ModelPaths != null && ModelPaths.TryGetValue(rigId, out var modelPath) ? modelPath : null;
        }

        public bool CanEquipAt(int slot)
        {
            return EquipSlots != null && Array.IndexOf(EquipSlots, slot) >= 0;
        }
    }
}
