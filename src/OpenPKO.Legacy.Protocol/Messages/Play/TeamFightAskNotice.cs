using System;
using System.Collections.Generic;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class TeamFightAskNotice
    {
        private const int CountsSize = 2;

        public TeamFightAskNotice(IReadOnlyList<TeamFightMember> sideOne, IReadOnlyList<TeamFightMember> sideTwo)
        {
            SideOne = sideOne ?? throw new ArgumentNullException(nameof(sideOne));
            SideTwo = sideTwo ?? throw new ArgumentNullException(nameof(sideTwo));

            if (sideOne.Count > byte.MaxValue || sideTwo.Count > byte.MaxValue)
            {
                throw new ArgumentException("A team fight ask counts each side in one byte.");
            }
        }

        public IReadOnlyList<TeamFightMember> SideOne { get; }

        public IReadOnlyList<TeamFightMember> SideTwo { get; }

        public static TeamFightAskNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (packet.Remaining < CountsSize)
            {
                throw new InvalidDataException(
                    $"A team fight ask ends with {CountsSize} side counts and has {packet.Remaining} bytes.");
            }

            var bytes = packet.Bytes.Span;
            var sideOne = ReadMembers(packet, bytes[^2]);
            var sideTwo = ReadMembers(packet, bytes[^1]);

            if (packet.Remaining != CountsSize)
            {
                throw new InvalidDataException(
                    $"A team fight ask has {packet.Remaining - CountsSize} bytes between its members and its counts.");
            }

            packet.Skip(CountsSize);

            return new TeamFightAskNotice(sideOne, sideTwo);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            foreach (var member in SideOne)
            {
                member.Write(packet);
            }

            foreach (var member in SideTwo)
            {
                member.Write(packet);
            }

            packet.WriteByte((byte)SideOne.Count);
            packet.WriteByte((byte)SideTwo.Count);
        }

        private static TeamFightMember[] ReadMembers(PacketReader packet, byte count)
        {
            var members = new TeamFightMember[count];

            for (var member = 0; member < members.Length; member++)
            {
                members[member] = TeamFightMember.Read(packet);
            }

            return members;
        }
    }
}
