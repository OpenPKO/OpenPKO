using System;
using System.Linq;
using OpenPKO.Client.Messages.Account.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Legacy.Protocol.Messages.Account;

namespace OpenPKO.Client.LegacyBridge.Account
{
    public static class CharacterSlotMapper
    {
        private const int NoHair = 0;

        public static CharacterSlot ToCharacterSlot(CharacterSummary character)
        {
            if (character == null)
            {
                throw new ArgumentNullException(nameof(character));
            }

            var look = new CharacterLook(NoHair, character.EquipmentIds.Select(id => (int)id).ToArray());

            return new CharacterSlot(character.Name, character.Job, character.Level, character.TypeId, look);
        }
    }
}
