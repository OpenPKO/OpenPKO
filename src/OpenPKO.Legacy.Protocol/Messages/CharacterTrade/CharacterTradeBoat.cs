using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeBoat
    {
        public CharacterTradeBoat(string name, short boatId, short level, uint experience, uint hp, uint maxHp,
            uint sp, uint maxSp, uint minAttack, uint maxAttack, uint defense, uint speed, uint shootSpeed,
            byte usedCargoSlots, byte cargoCapacity, uint price)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            BoatId = boatId;
            Level = level;
            Experience = experience;
            Hp = hp;
            MaxHp = maxHp;
            Sp = sp;
            MaxSp = maxSp;
            MinAttack = minAttack;
            MaxAttack = maxAttack;
            Defense = defense;
            Speed = speed;
            ShootSpeed = shootSpeed;
            UsedCargoSlots = usedCargoSlots;
            CargoCapacity = cargoCapacity;
            Price = price;
        }

        public string Name { get; }

        public short BoatId { get; }

        public short Level { get; }

        public uint Experience { get; }

        public uint Hp { get; }

        public uint MaxHp { get; }

        public uint Sp { get; }

        public uint MaxSp { get; }

        public uint MinAttack { get; }

        public uint MaxAttack { get; }

        public uint Defense { get; }

        public uint Speed { get; }

        public uint ShootSpeed { get; }

        public byte UsedCargoSlots { get; }

        public byte CargoCapacity { get; }

        public uint Price { get; }

        public static CharacterTradeBoat Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var name = packet.ReadString();
            var boatId = packet.ReadShort();
            var level = packet.ReadShort();
            var experience = packet.ReadUInt();
            var hp = packet.ReadUInt();
            var maxHp = packet.ReadUInt();
            var sp = packet.ReadUInt();
            var maxSp = packet.ReadUInt();
            var minAttack = packet.ReadUInt();
            var maxAttack = packet.ReadUInt();
            var defense = packet.ReadUInt();
            var speed = packet.ReadUInt();
            var shootSpeed = packet.ReadUInt();
            var usedCargoSlots = packet.ReadByte();
            var cargoCapacity = packet.ReadByte();

            return new CharacterTradeBoat(name, boatId, level, experience, hp, maxHp, sp, maxSp, minAttack, maxAttack,
                defense, speed, shootSpeed, usedCargoSlots, cargoCapacity, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(Name);
            packet.WriteShort(BoatId);
            packet.WriteShort(Level);
            packet.WriteUInt(Experience);
            packet.WriteUInt(Hp);
            packet.WriteUInt(MaxHp);
            packet.WriteUInt(Sp);
            packet.WriteUInt(MaxSp);
            packet.WriteUInt(MinAttack);
            packet.WriteUInt(MaxAttack);
            packet.WriteUInt(Defense);
            packet.WriteUInt(Speed);
            packet.WriteUInt(ShootSpeed);
            packet.WriteByte(UsedCargoSlots);
            packet.WriteByte(CargoCapacity);
            packet.WriteUInt(Price);
        }
    }
}
