namespace OpenPKO.Client.Messages.Play.Data
{
    public record HotbarSlot(HotbarSlotType Type, int GridId)
    {
        public static readonly HotbarSlot Empty = new HotbarSlot(HotbarSlotType.Empty, 0);
    }
}
