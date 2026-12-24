using System;
using Top.Client.Messages.Storage.Data;
using Top.Legacy.Protocol.Messages.Play;

namespace Top.Client.LegacyBridge.Storage
{
    public static class BankMoveMapper
    {
        public static BankMove ToBankMove(StorageMove move)
        {
            if (move == null)
            {
                throw new ArgumentNullException(nameof(move));
            }

            var targetGridId = move.TargetSlot is { } targetSlot
                ? checked((short)targetSlot)
                : BankMove.FirstFreeGridId;

            return new BankMove(ToType(move.Source), checked((short)move.SourceSlot), checked((short)move.Count),
                ToType(move.Target), targetGridId);
        }

        private static byte ToType(StorageSide side)
        {
            return side == StorageSide.Bag ? BankMove.BagType : BankMove.BankType;
        }
    }
}
