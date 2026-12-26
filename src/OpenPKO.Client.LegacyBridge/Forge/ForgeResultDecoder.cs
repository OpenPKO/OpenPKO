using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Forge.Data;
using OpenPKO.Client.Messages.Forge.Events;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Forge
{
    public static class ForgeResultDecoder
    {
        private const byte SuccessResult = 1;

        private const byte FailureResult = 2;

        public static IServerEvent? Decode(PacketReader packet)
        {
            var notice = ItemForgeAnswerNotice.Read(packet);

            if (ForgeKindMapper.ToKind(notice.Type) is not { } kind)
            {
                return null;
            }

            if (notice.CharacterId is not { } characterId)
            {
                return new ForgeRejectedEvent(kind);
            }

            var outcome = notice.Result switch
            {
                SuccessResult => ForgeOutcome.Success,
                FailureResult => ForgeOutcome.Failure,
                _ => ForgeOutcome.Unknown,
            };

            return new ForgeFinishedEvent(characterId, kind, outcome);
        }
    }
}
