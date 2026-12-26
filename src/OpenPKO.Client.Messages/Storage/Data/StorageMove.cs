namespace OpenPKO.Client.Messages.Storage.Data
{
    public record StorageMove(StorageSide Source, int SourceSlot, int Count, StorageSide Target, int? TargetSlot);
}
