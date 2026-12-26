using NUnit.Framework;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Features.Lobby.Create;

namespace OpenPKO.Client.Tests.Features.Lobby.Create
{
    public class CharacterCreationFlowTests
    {
        [Test]
        public void Start_your_journey_opens_the_pick_step()
        {
            var flow = new CharacterCreationFlow();

            flow.StartJourney();

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Pick));
        }

        [Test]
        public void A_character_pick_opens_the_paths_of_that_character()
        {
            var flow = new CharacterCreationFlow();
            flow.StartJourney();

            flow.PickCharacter(Lance);

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Paths));
            Assert.That(flow.StartingCharacter, Is.SameAs(Lance));
        }

        [Test]
        public void Back_from_the_paths_shows_the_pick_and_back_from_the_pick_shows_the_intro()
        {
            var flow = new CharacterCreationFlow();
            flow.StartJourney();
            flow.PickCharacter(Lance);

            flow.GoBack();
            Assert.That(flow.Step, Is.EqualTo(CreationStep.Pick));

            flow.GoBack();
            Assert.That(flow.Step, Is.EqualTo(CreationStep.Intro));
        }

        [Test]
        public void Back_from_the_intro_closes_character_creation()
        {
            var flow = new CharacterCreationFlow();

            flow.GoBack();

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Closed));
        }

        [Test]
        public void Continue_opens_the_look_with_the_first_hairstyle_and_face_and_no_name()
        {
            var flow = OpenLook(Lance);

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Look));
            Assert.That(flow.HairId, Is.EqualTo(2000));
            Assert.That(flow.FaceId, Is.EqualTo(2554));
            Assert.That(flow.CharacterName, Is.Empty);
        }

        [Test]
        public void Back_from_the_look_shows_the_paths()
        {
            var flow = OpenLook(Lance);

            flow.GoBack();

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Paths));
        }

        [Test]
        public void Previous_hairstyle_from_the_first_wraps_to_the_last()
        {
            var flow = OpenLook(Lance);

            flow.StepHair(-1);

            Assert.That(flow.HairId, Is.EqualTo(2007));
        }

        [Test]
        public void Next_hairstyle_past_the_last_of_a_character_with_four_wraps_to_the_first()
        {
            var flow = OpenLook(Ami);

            flow.StepHair(1);
            flow.StepHair(1);
            flow.StepHair(1);
            Assert.That(flow.HairId, Is.EqualTo(2294));

            flow.StepHair(1);
            Assert.That(flow.HairId, Is.EqualTo(2291));
        }

        [Test]
        public void Next_face_steps_the_face_and_wraps_past_the_last()
        {
            var flow = OpenLook(Lance);

            flow.StepFace(1);
            Assert.That(flow.FaceId, Is.EqualTo(2555));

            for (var step = 0; step < 7; step++)
            {
                flow.StepFace(1);
            }

            Assert.That(flow.FaceId, Is.EqualTo(2554));
        }

        [Test]
        public void Choose_city_with_a_short_name_stays_on_the_look_and_says_it_is_too_short()
        {
            var flow = OpenLook(Lance);
            flow.ChangeName("Ke");

            var result = flow.ChooseCity();

            Assert.That(result, Is.EqualTo(CharacterNameResult.TooShort));
            Assert.That(flow.Step, Is.EqualTo(CreationStep.Look));
        }

        [Test]
        public void Choose_city_with_a_good_name_opens_the_city_step()
        {
            var flow = OpenLook(Lance);
            flow.ChangeName("Kestrel");

            var result = flow.ChooseCity();

            Assert.That(result, Is.EqualTo(CharacterNameResult.Valid));
            Assert.That(flow.Step, Is.EqualTo(CreationStep.City));
        }

        [TestCase("Kestrel7", CharacterNameResult.Valid)]
        [TestCase("", CharacterNameResult.Empty)]
        [TestCase("Ke", CharacterNameResult.TooShort)]
        [TestCase("Abcdefghijklmnop", CharacterNameResult.Valid)]
        [TestCase("Abcdefghijklmnopq", CharacterNameResult.TooLong)]
        [TestCase("Kes trel", CharacterNameResult.NotLettersOrDigits)]
        [TestCase("Kes_trel", CharacterNameResult.NotLettersOrDigits)]
        [TestCase("Késtrel", CharacterNameResult.NotLettersOrDigits)]
        [TestCase("K!", CharacterNameResult.NotLettersOrDigits)]
        public void Choose_city_accepts_only_three_to_sixteen_latin_letters_or_digits(string name,
            CharacterNameResult expected)
        {
            var flow = OpenLook(Lance);
            flow.ChangeName(name);

            Assert.That(flow.ChooseCity(), Is.EqualTo(expected));
        }

        [Test]
        public void Back_from_the_city_step_shows_the_look_with_the_name_kept()
        {
            var flow = OpenCity(Lance);

            flow.GoBack();

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Look));
            Assert.That(flow.CharacterName, Is.EqualTo("Kestrel"));
        }

        [Test]
        public void A_city_click_opens_the_confirm_of_that_city()
        {
            var flow = OpenCity(Lance);

            flow.SelectCity(ArgentCity);

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Confirm));
            Assert.That(flow.City, Is.SameAs(ArgentCity));
        }

        [Test]
        public void Cancel_on_the_confirm_clears_the_city_and_shows_the_map_again()
        {
            var flow = OpenCity(Lance);
            flow.SelectCity(ArgentCity);

            flow.GoBack();

            Assert.That(flow.Step, Is.EqualTo(CreationStep.City));
            Assert.That(flow.City, Is.Null);
        }

        [Test]
        public void Create_sends_the_name_the_city_and_the_chosen_look()
        {
            var flow = OpenCity(Ami);
            flow.StepHair(2);
            flow.StepFace(-1);
            flow.SelectCity(ArgentCity);

            var command = flow.Create();

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Creating));
            Assert.That(command.CharacterName, Is.EqualTo("Kestrel"));
            Assert.That(command.Birthplace, Is.EqualTo("Argent City"));
            Assert.That(command.TypeId, Is.EqualTo(4));
            Assert.That(command.HairId, Is.EqualTo(2293));
            Assert.That(command.FaceId, Is.EqualTo(2561));
        }

        [Test]
        public void Back_while_creating_does_nothing()
        {
            var flow = OpenCity(Lance);
            flow.SelectCity(ArgentCity);
            flow.Create();

            flow.GoBack();

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Creating));
        }

        [Test]
        public void A_created_character_ends_the_flow()
        {
            var flow = OpenCreating();

            flow.CompleteCreation();

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Created));
        }

        [Test]
        public void A_name_in_use_goes_back_to_the_look_so_that_the_player_can_change_the_name()
        {
            var flow = OpenCreating();

            flow.FailCreation(ServerErrorCode.CharacterNameTaken);

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Look));
            Assert.That(flow.City, Is.Null);
        }

        [Test]
        public void A_different_refusal_goes_back_to_the_confirm_of_the_same_city()
        {
            var flow = OpenCreating();

            flow.FailCreation(ServerErrorCode.TooManyCharacters);

            Assert.That(flow.Step, Is.EqualTo(CreationStep.Confirm));
            Assert.That(flow.City, Is.SameAs(ArgentCity));
        }

        [Test]
        public void A_turn_left_from_the_front_shows_the_angle_in_a_full_circle()
        {
            var flow = OpenLook(Lance);

            flow.Turn(-45f);

            Assert.That(flow.TurnDegrees, Is.EqualTo(315f));
        }

        [Test]
        public void Face_front_sets_the_angle_back_to_zero()
        {
            var flow = OpenLook(Lance);
            flow.Turn(400f);

            flow.FaceFront();

            Assert.That(flow.TurnDegrees, Is.EqualTo(0f));
        }

        [Test]
        public void A_new_character_pick_faces_the_front()
        {
            var flow = OpenLook(Lance);
            flow.Turn(90f);
            flow.GoBack();
            flow.GoBack();

            flow.PickCharacter(Ami);

            Assert.That(flow.TurnDegrees, Is.EqualTo(0f));
        }

        private static CharacterCreationFlow OpenCreating()
        {
            var flow = OpenCity(Lance);
            flow.SelectCity(ArgentCity);
            flow.Create();

            return flow;
        }

        private static CharacterCreationFlow OpenCity(StartingCharacterLook character)
        {
            var flow = OpenLook(character);
            flow.ChangeName("Kestrel");
            flow.ChooseCity();

            return flow;
        }

        private static CharacterCreationFlow OpenLook(StartingCharacterLook character)
        {
            var flow = new CharacterCreationFlow();
            flow.StartJourney();
            flow.PickCharacter(character);
            flow.Continue();

            return flow;
        }

        private static readonly StartingCharacterLook Lance = new(TypeId: 1, FirstHairId: 2000, HairCount: 8, FirstFaceId: 2554,
            FaceCount: 8);

        private static readonly StartingCity ArgentCity = StartingCityList.Cities[0];

        private static readonly StartingCharacterLook Ami = new(TypeId: 4, FirstHairId: 2291, HairCount: 4, FirstFaceId: 2554,
            FaceCount: 8);
    }
}
