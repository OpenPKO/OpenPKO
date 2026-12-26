using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OpenPKO.Contracts.Tables.Items
{
    public class ItemEntry : TableEntry
    {
        private const int QuestItemTypeId = 42;

        [JsonProperty("name")] public string Name;
        [JsonProperty("description")] public string Description;
        [JsonProperty("iconPath")] public string IconPath;
        [JsonProperty("typeId")] public int TypeId;
        [JsonProperty("modelPaths")] public Dictionary<int, string> ModelPaths;
        [JsonProperty("groundModelPath", NullValueHandling = NullValueHandling.Ignore)] public string GroundModelPath;
        [JsonProperty("price")] public int Price;
        [JsonProperty("maxStackSize")] public int MaxStackSize;
        [JsonProperty("canTrade")] public bool CanTrade;
        [JsonProperty("canPickUp")] public bool CanPickUp;
        [JsonProperty("canThrow")] public bool CanThrow;
        [JsonProperty("canDelete")] public bool CanDelete;
        [JsonProperty("isCargo")] public bool IsCargo;
        [JsonProperty("randomized")] public bool Randomized;
        [JsonProperty("isApparel")] public bool IsApparel;
        [JsonProperty("rarity", NullValueHandling = NullValueHandling.Ignore)] public int? Rarity;
        [JsonProperty("requiredLevel")] public int RequiredLevel;
        [JsonProperty("requiredJobIds")] public int[] RequiredJobIds = new int[0];
        [JsonProperty("requiredCharacterIds")] public int[] RequiredCharacterIds = new int[0];
        [JsonProperty("equipSlots")] public int[] EquipSlots = new int[0];
        [JsonProperty("occupiedSlots")] public int[] OccupiedSlots = new int[0];
        [JsonProperty("usesOffHandEfficiency")] public bool UsesOffHandEfficiency;
        [JsonProperty("stats")] public Dictionary<CharacterStat, ItemStatBonus> Stats =
            new Dictionary<CharacterStat, ItemStatBonus>();
        [JsonProperty("durability", NullValueHandling = NullValueHandling.Ignore)] public ItemRange Durability;
        [JsonProperty("energy", NullValueHandling = NullValueHandling.Ignore)] public ItemRange Energy;
        [JsonProperty("maxSockets")] public int MaxSockets;
        [JsonProperty("forge")] public ItemForge Forge = new ItemForge();
        [JsonProperty("use")] public ItemUse Use;
        [JsonProperty("effects")] public ItemEffect[] Effects = new ItemEffect[0];
        [JsonProperty("mount", NullValueHandling = NullValueHandling.Ignore)] public ItemMount Mount;

        [JsonIgnore] public bool IsQuestItem => TypeId == QuestItemTypeId;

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
