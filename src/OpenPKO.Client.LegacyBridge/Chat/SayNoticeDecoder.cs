using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Chat.Events;
using OpenPKO.Legacy.Protocol.Messages.Chat;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Chat
{
    public static class SayNoticeDecoder
    {
        private const int MoodCount = 51;

        private static readonly Dictionary<string, int> MoodTexts =
            Enumerable.Range(0, MoodCount).ToDictionary(mood => $"***{mood}");

        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = SayNotice.Read(packet);

            if (MoodTexts.TryGetValue(notice.Text, out var mood))
            {
                return new MoodShownEvent(notice.SpeakerId, mood);
            }

            return new LocalMessageReceivedEvent(notice.SpeakerId, notice.Text.Replace(
                SendLocalMessageEncoder.GateCarriedEmoticon, SendLocalMessageEncoder.GateDroppedEmoticon));
        }
    }
}
