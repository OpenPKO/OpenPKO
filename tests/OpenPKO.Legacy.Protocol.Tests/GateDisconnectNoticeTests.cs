using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class GateDisconnectNoticeTests
    {
        private const string CapturedOfflineModeBytes = "FFFFFFDF";

        [Test]
        public void A_gate_disconnect_notice_is_the_reason_as_a_signed_number()
        {
            var notice = GateDisconnectNotice.Read(new PacketReader(Hex.Bytes(CapturedOfflineModeBytes)));

            Assert.That(notice.Reason, Is.EqualTo(GateDisconnectNotice.OfflineModeReason));
        }

        [Test]
        public void A_gate_disconnect_notice_writes_what_it_reads()
        {
            var packet = new PacketWriter();

            new GateDisconnectNotice(GateDisconnectNotice.OfflineModeReason).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(CapturedOfflineModeBytes)));
        }
    }
}
