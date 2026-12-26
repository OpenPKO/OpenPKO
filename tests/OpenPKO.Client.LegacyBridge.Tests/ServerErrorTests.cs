using NUnit.Framework;
using OpenPKO.Client.Messages;

namespace OpenPKO.Client.LegacyBridge.Tests
{
    public class ServerErrorTests
    {
        [TestCase(1, ServerErrorCode.GateLineError)]
        [TestCase(5, ServerErrorCode.ServerFull)]
        [TestCase(7, ServerErrorCode.VersionMismatch)]
        [TestCase(520, ServerErrorCode.InvalidData)]
        [TestCase(524, ServerErrorCode.InvalidCharacter)]
        [TestCase(525, ServerErrorCode.TooManyCharacters)]
        [TestCase(526, ServerErrorCode.CharacterNameTaken)]
        [TestCase(527, ServerErrorCode.InvalidBirthplace)]
        [TestCase(528, ServerErrorCode.CharacterNameTooLong)]
        [TestCase(531, ServerErrorCode.InvalidCharacterName)]
        [TestCase(530, ServerErrorCode.GuildLeader)]
        [TestCase(532, ServerErrorCode.ServerBusy)]
        [TestCase(534, ServerErrorCode.WrongSecurityCode)]
        [TestCase(538, ServerErrorCode.CharacterOnline)]
        [TestCase(1001, ServerErrorCode.InvalidAccount)]
        [TestCase(1002, ServerErrorCode.WrongPassword)]
        [TestCase(1006, ServerErrorCode.BannedAccount)]
        [TestCase(1104, ServerErrorCode.AccountOnline)]
        [TestCase(1110, ServerErrorCode.ExpiredAccount)]
        public void A_number_the_original_names_maps_to_its_code(int number, ServerErrorCode code)
        {
            Assert.That(ServerError.ToCode(number), Is.EqualTo(code));
        }

        [TestCase(0)]
        [TestCase(1007)]
        [TestCase(1400)]
        public void A_number_the_original_leaves_out_maps_to_the_unknown_code(int number)
        {
            Assert.That(ServerError.ToCode(number), Is.EqualTo(ServerErrorCode.Unknown));
        }
    }
}
