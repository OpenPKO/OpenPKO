using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Tests.Features.Characters
{
    public class HeadMarkTests
    {
        [TestCase(0, GmMark.None)]
        [TestCase(1, GmMark.Gm)]
        [TestCase(20, GmMark.Gm)]
        [TestCase(21, GmMark.EventGm)]
        [TestCase(25, GmMark.EventGm)]
        [TestCase(30, GmMark.EventGm)]
        [TestCase(31, GmMark.Gm)]
        [TestCase(99, GmMark.Gm)]
        [TestCase(255, GmMark.Gm)]
        public void A_gm_level_maps_to_its_gm_mark(int gmLevel, GmMark mark)
        {
            Assert.That(HeadMark.ToGmMark(gmLevel), Is.EqualTo(mark));
        }

        [TestCase(NpcQuestMark.Ready, "models/item/sighyellow.glb")]
        [TestCase(NpcQuestMark.New, "models/item/sighgreen.glb")]
        [TestCase(NpcQuestMark.InProgress, "models/item/sighgray.glb")]
        public void A_quest_mark_shows_its_legacy_model(NpcQuestMark mark, string modelPath)
        {
            Assert.That(HeadMark.ModelPathOf(CreateNpc() with { QuestMark = mark }), Is.EqualTo(modelPath));
        }

        [TestCase(false, 2.6f)]
        [TestCase(true, 3.2f)]
        public void The_head_mark_of_a_flying_character_is_at_1_3_times_its_height_plus_0_6(bool isFlying,
            float markHeight)
        {
            Assert.That(HeadMark.MeasureHeight(2f, isFlying), Is.EqualTo(markHeight).Within(1e-5f));
        }

        [Test]
        public void A_character_with_no_quest_mark_and_no_gm_level_shows_no_head_mark()
        {
            Assert.That(HeadMark.ModelPathOf(CreateNpc()), Is.Null);
        }

        [TestCase(99, "models/item/gm.glb")]
        [TestCase(21, "models/item/hd.glb")]
        public void A_gm_mark_wins_over_the_quest_mark(int gmLevel, string modelPath)
        {
            var character = CreateNpc() with { GmLevel = gmLevel, QuestMark = NpcQuestMark.Ready };

            Assert.That(HeadMark.ModelPathOf(character), Is.EqualTo(modelPath));
        }

        private static CharacterState CreateNpc()
        {
            return new CharacterState(2952800476, CharacterControlType.Npc, 1, "Senna", Vector2.Zero, 0, 0, 0, 0,
                string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 0, 0f, null, null, 0, string.Empty);
        }
    }
}
