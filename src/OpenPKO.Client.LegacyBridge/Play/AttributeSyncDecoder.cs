using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class AttributeSyncDecoder
    {
        private static readonly ChangedAttributes Unchanged = new ChangedAttributes();

        public static IServerEvent? Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var sync = AttributeSync.Read(packet);

            var changed = ChangedAttributesMapper.ToChangedAttributes(sync.Attributes);

            return changed == Unchanged
                ? null
                : new CharacterAttributesChangedEvent(sync.WorldId, (AttributeChangeReason)sync.AttributeType,
                    changed);
        }
    }
}
