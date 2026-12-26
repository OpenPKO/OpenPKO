using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Boats
{
    public class BoatInfoStats
    {
        public BoatInfoStats(int money, int minAttack, int maxAttack, int currentEndure, int maxEndure, int speed,
            int distance, int defence, int currentSupply, int maxSupply, int consume, int attackTime, short capacity)
        {
            Money = money;
            MinAttack = minAttack;
            MaxAttack = maxAttack;
            CurrentEndure = currentEndure;
            MaxEndure = maxEndure;
            Speed = speed;
            Distance = distance;
            Defence = defence;
            CurrentSupply = currentSupply;
            MaxSupply = maxSupply;
            Consume = consume;
            AttackTime = attackTime;
            Capacity = capacity;
        }

        public int Money { get; }

        public int MinAttack { get; }

        public int MaxAttack { get; }

        public int CurrentEndure { get; }

        public int MaxEndure { get; }

        public int Speed { get; }

        public int Distance { get; }

        public int Defence { get; }

        public int CurrentSupply { get; }

        public int MaxSupply { get; }

        public int Consume { get; }

        public int AttackTime { get; }

        public short Capacity { get; }

        public static BoatInfoStats Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new BoatInfoStats(packet.ReadInt(), packet.ReadInt(), packet.ReadInt(), packet.ReadInt(),
                packet.ReadInt(), packet.ReadInt(), packet.ReadInt(), packet.ReadInt(), packet.ReadInt(),
                packet.ReadInt(), packet.ReadInt(), packet.ReadInt(), packet.ReadShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteInt(Money);
            packet.WriteInt(MinAttack);
            packet.WriteInt(MaxAttack);
            packet.WriteInt(CurrentEndure);
            packet.WriteInt(MaxEndure);
            packet.WriteInt(Speed);
            packet.WriteInt(Distance);
            packet.WriteInt(Defence);
            packet.WriteInt(CurrentSupply);
            packet.WriteInt(MaxSupply);
            packet.WriteInt(Consume);
            packet.WriteInt(AttackTime);
            packet.WriteShort(Capacity);
        }
    }
}
