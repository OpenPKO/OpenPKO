using System.IO;
using NUnit.Framework;
using OpenPKO.Legacy.Protocol.Messages.Talk;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Tests
{
    public class FunctionItemRequestTests
    {
        private const string RequestBytes = "0000002A" + "012F" + "03" + "01";

        [Test]
        public void A_function_item_request_writes_the_npc_id_then_the_function_item_sub_command_303_then_the_page_and_the_index()
        {
            var packet = new PacketWriter();
            new FunctionItemRequest(42, 3, 1).Write(packet);

            Assert.That(packet.ToArray(), Is.EqualTo(Hex.Bytes(RequestBytes)));
        }

        [Test]
        public void A_function_item_request_reads_the_npc_id_the_page_and_the_index()
        {
            var packet = new PacketReader(Hex.Bytes(RequestBytes));

            var request = FunctionItemRequest.Read(packet);

            Assert.That(packet.Remaining, Is.Zero);
            Assert.That(request.NpcId, Is.EqualTo(42u));
            Assert.That(request.Page, Is.EqualTo(3));
            Assert.That(request.Index, Is.EqualTo(1));
        }

        [Test]
        public void A_request_with_another_sub_command_throws()
        {
            Assert.That(() => FunctionItemRequest.Read(new PacketReader(Hex.Bytes("0000002A" + "012E" + "00"))),
                Throws.InstanceOf<InvalidDataException>());
        }
    }
}
