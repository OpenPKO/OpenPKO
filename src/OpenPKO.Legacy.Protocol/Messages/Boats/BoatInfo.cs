using System;
using System.Collections.Generic;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Boats
{
    public class BoatInfo
    {
        public const int MotorCount = 4;

        public BoatInfo(uint boatId, string name, string shipName, string description, string berth,
            short positionId, BoatInfoPart body, BoatInfoPart header, BoatInfoPart engine,
            IReadOnlyList<uint> motors, BoatInfoPart cannon, BoatInfoPart equipment, BoatInfoStats stats)
        {
            if (header == null != (engine == null) || header == null != (motors == null))
            {
                throw new ArgumentException("The header, the engine and the motors come together or not at all.");
            }

            if (motors != null && motors.Count != MotorCount)
            {
                throw new ArgumentException($"A boat has {MotorCount} motors and the list has {motors.Count}.",
                    nameof(motors));
            }

            BoatId = boatId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            ShipName = shipName ?? throw new ArgumentNullException(nameof(shipName));
            Description = description ?? throw new ArgumentNullException(nameof(description));
            Berth = berth ?? throw new ArgumentNullException(nameof(berth));
            PositionId = positionId;
            Body = body ?? throw new ArgumentNullException(nameof(body));
            Header = header;
            Engine = engine;
            Motors = motors;
            Cannon = cannon ?? throw new ArgumentNullException(nameof(cannon));
            Equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            Stats = stats ?? throw new ArgumentNullException(nameof(stats));
        }

        public uint BoatId { get; }

        public string Name { get; }

        public string ShipName { get; }

        public string Description { get; }

        public string Berth { get; }

        public short PositionId { get; }

        public BoatInfoPart Body { get; }

        public BoatInfoPart Header { get; }

        public BoatInfoPart Engine { get; }

        public IReadOnlyList<uint> Motors { get; }

        public BoatInfoPart Cannon { get; }

        public BoatInfoPart Equipment { get; }

        public BoatInfoStats Stats { get; }

        public bool IsUpgradable => Header != null;

        public static BoatInfo Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var boatId = packet.ReadUInt();
            var name = packet.ReadString();
            var shipName = packet.ReadString();
            var description = packet.ReadString();
            var berth = packet.ReadString();
            var isUpgradable = packet.ReadByte() != 0;
            var positionId = packet.ReadShort();
            var body = new BoatInfoPart(0, packet.ReadUInt(), packet.ReadString());
            BoatInfoPart header = null;
            BoatInfoPart engine = null;
            uint[] motors = null;

            if (isUpgradable)
            {
                header = new BoatInfoPart(packet.ReadByte(), packet.ReadUInt(), packet.ReadString());
                engine = new BoatInfoPart(packet.ReadByte(), packet.ReadUInt(), packet.ReadString());
                motors = new uint[MotorCount];

                for (var i = 0; i < motors.Length; i++)
                {
                    motors[i] = packet.ReadUInt();
                }
            }

            var cannon = new BoatInfoPart(packet.ReadByte(), 0, packet.ReadString());
            var equipment = new BoatInfoPart(packet.ReadByte(), 0, packet.ReadString());

            return new BoatInfo(boatId, name, shipName, description, berth, positionId, body, header, engine, motors,
                cannon, equipment, BoatInfoStats.Read(packet));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(BoatId);
            packet.WriteString(Name);
            packet.WriteString(ShipName);
            packet.WriteString(Description);
            packet.WriteString(Berth);
            packet.WriteByte(IsUpgradable ? (byte)1 : (byte)0);
            packet.WriteShort(PositionId);
            packet.WriteUInt(Body.Model);
            packet.WriteString(Body.Name);

            if (IsUpgradable)
            {
                WritePart(packet, Header);
                WritePart(packet, Engine);

                foreach (var motor in Motors)
                {
                    packet.WriteUInt(motor);
                }
            }

            packet.WriteByte(Cannon.Flag);
            packet.WriteString(Cannon.Name);
            packet.WriteByte(Equipment.Flag);
            packet.WriteString(Equipment.Name);
            Stats.Write(packet);
        }

        private static void WritePart(PacketWriter packet, BoatInfoPart part)
        {
            packet.WriteByte(part.Flag);
            packet.WriteUInt(part.Model);
            packet.WriteString(part.Name);
        }
    }
}
