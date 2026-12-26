using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Talk
{
    public class FunctionPage
    {
        public FunctionPage(uint npcId, byte page, string text, IReadOnlyList<string> options,
            IReadOnlyList<FunctionPageQuest> quests)
        {
            NpcId = npcId;
            Page = page;
            Text = text ?? throw new ArgumentNullException(nameof(text));
            Options = options ?? throw new ArgumentNullException(nameof(options));
            Quests = quests ?? throw new ArgumentNullException(nameof(quests));

            if (options.Count > byte.MaxValue || quests.Count > byte.MaxValue)
            {
                throw new ArgumentException(
                    $"A function page counts its options and quests in one byte each, and {options.Count} options " +
                    $"and {quests.Count} quests were given.");
            }
        }

        public uint NpcId { get; }

        public byte Page { get; }

        public string Text { get; }

        public IReadOnlyList<string> Options { get; }

        public IReadOnlyList<FunctionPageQuest> Quests { get; }

        public static FunctionPage Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var page = packet.ReadByte();
            var text = packet.ReadString();
            var options = new string[packet.ReadByte()];

            for (var option = 0; option < options.Length; option++)
            {
                options[option] = packet.ReadString();
            }

            var quests = new FunctionPageQuest[packet.Remaining > 0 ? packet.ReadByte() : 0];

            for (var quest = 0; quest < quests.Length; quest++)
            {
                quests[quest] = FunctionPageQuest.Read(packet);
            }

            return new FunctionPage(npcId, page, text, options, quests);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteByte(Page);
            packet.WriteString(Text);
            packet.WriteByte((byte)Options.Count);

            foreach (var option in Options)
            {
                packet.WriteString(option);
            }

            packet.WriteByte((byte)Quests.Count);

            foreach (var quest in Quests)
            {
                quest.Write(packet);
            }
        }
    }
}
