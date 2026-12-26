using NUnit.Framework;
using OpenPKO.Client.Features.Lobby.Create;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Tests.Features.Lobby.Create
{
    public class StartingCharacterTests
    {
        private static readonly StartingCharacter Lance = new(new StartingCharacterLook(1, 2000, 8, 2554, 8), new CharacterScenePart(1, 125), "lance",
            [], new StartingCharacterPortrait(BodyItemId: 1930, GlovesItemId: 1937, ShoesItemId: 1941, WeaponItemId: 3800, Height: 2.6f));

        [Test]
        public void The_portrait_wears_its_armor_in_its_slots_and_the_weapon_in_the_right_hand()
        {
            var equipment = Lance.ToPortraitLook().EquipmentIds;

            Assert.That(equipment[(int)EquipmentSlot.Body], Is.EqualTo(1930));
            Assert.That(equipment[(int)EquipmentSlot.Gloves], Is.EqualTo(1937));
            Assert.That(equipment[(int)EquipmentSlot.Shoes], Is.EqualTo(1941));
            Assert.That(equipment[(int)EquipmentSlot.RightHand], Is.EqualTo(3800));
        }

        [Test]
        public void A_portrait_with_an_off_hand_item_holds_it_in_the_left_hand()
        {
            var character = Lance with { Portrait = Lance.Portrait with { OffHandItemId = 3800 } };

            Assert.That(character.ToPortraitLook().EquipmentIds[(int)EquipmentSlot.LeftHand], Is.EqualTo(3800));
        }

        [Test]
        public void A_portrait_without_an_off_hand_item_has_an_empty_left_hand()
        {
            Assert.That(Lance.ToPortraitLook().EquipmentIds[(int)EquipmentSlot.LeftHand], Is.EqualTo(0));
        }

        [Test]
        public void The_portrait_has_the_first_hairstyle_and_the_first_face_of_the_character()
        {
            var look = Lance.ToPortraitLook();

            Assert.That(look.HairId, Is.EqualTo(2000));
            Assert.That(look.EquipmentIds[(int)EquipmentSlot.Face], Is.EqualTo(2554));
        }
    }
}
