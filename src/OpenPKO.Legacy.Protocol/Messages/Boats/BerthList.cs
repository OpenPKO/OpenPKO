using System;
using System.Collections.Generic;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Boats
{
    public class BerthList
    {
        public const byte TradeList = 0;
        public const byte LaunchList = 1;
        public const byte BagList = 2;
        public const byte RepairList = 3;
        public const byte SalvageList = 4;
        public const byte SupplyList = 5;
        public const byte UpgradeList = 6;

        public BerthList(uint npcId, byte listType, IReadOnlyList<string> boatNames)
        {
            NpcId = npcId;
            ListType = listType;
            BoatNames = boatNames ?? throw new ArgumentNullException(nameof(boatNames));
        }

        public uint NpcId { get; }

        public byte ListType { get; }

        public IReadOnlyList<string> BoatNames { get; }

        public static BerthList Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var listType = packet.ReadByte();
            var boatNames = new string[packet.ReadByte()];

            for (var i = 0; i < boatNames.Length; i++)
            {
                boatNames[i] = packet.ReadString();
            }

            return new BerthList(npcId, listType, boatNames);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (BoatNames.Count > byte.MaxValue)
            {
                throw new InvalidDataException($"A list of {BoatNames.Count} boats does not fit a one-byte count.");
            }

            packet.WriteUInt(NpcId);
            packet.WriteByte(ListType);
            packet.WriteByte((byte)BoatNames.Count);

            foreach (var boatName in BoatNames)
            {
                packet.WriteString(boatName);
            }
        }
    }
}
