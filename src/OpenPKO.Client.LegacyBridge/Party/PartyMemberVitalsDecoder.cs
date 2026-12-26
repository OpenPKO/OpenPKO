using System;
using OpenPKO.Client.LegacyBridge.Play;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Party.Events;
using OpenPKO.Legacy.Protocol.Messages.Party;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Party
{
    public static class PartyMemberVitalsDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var vitals = PartyMemberVitals.Read(packet);

            return new PartyMemberVitalsChangedEvent(vitals.MemberId, new Messages.Party.Data.PartyMemberVitals(
                vitals.Level,
                vitals.Hp,
                vitals.MaxHp,
                vitals.Sp,
                vitals.MaxSp,
                vitals.Look.TypeId,
                CharacterStateMapper.ToCharacterLook(vitals.Look)));
        }
    }
}
