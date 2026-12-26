using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildBankGoldRequest
    {
        private const byte GoldForm = 1;

        private const byte WithdrawAction = 0;

        private const byte DepositAction = 1;

        public GuildBankGoldRequest(bool isDeposit, int gold)
        {
            IsDeposit = isDeposit;
            Gold = gold;
        }

        public bool IsDeposit { get; }

        public int Gold { get; }

        public static GuildBankGoldRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var form = packet.ReadByte();

            if (form != GoldForm)
            {
                throw new InvalidDataException($"A guild bank gold action has the form {GoldForm}, not {form}.");
            }

            var action = packet.ReadByte();

            if (action != WithdrawAction && action != DepositAction)
            {
                throw new InvalidDataException($"The guild bank gold action {action} is unknown.");
            }

            return new GuildBankGoldRequest(action == DepositAction, packet.ReadInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(GoldForm);
            packet.WriteByte(IsDeposit ? DepositAction : WithdrawAction);
            packet.WriteInt(Gold);
        }
    }
}
