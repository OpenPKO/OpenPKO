using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildBankMoveRequest
    {
        private const byte ItemForm = 0;

        public GuildBankMoveRequest(BankMove move)
        {
            Move = move ?? throw new ArgumentNullException(nameof(move));
        }

        public BankMove Move { get; }

        public static GuildBankMoveRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var form = packet.ReadByte();

            if (form != ItemForm)
            {
                throw new InvalidDataException($"A guild bank move has the form {ItemForm}, not {form}.");
            }

            return new GuildBankMoveRequest(BankMove.Read(packet));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(ItemForm);
            Move.Write(packet);
        }
    }
}
