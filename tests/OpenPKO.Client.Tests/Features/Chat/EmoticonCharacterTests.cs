using NUnit.Framework;
using OpenPKO.Client.Features.Chat;

namespace OpenPKO.Client.Tests.Features.Chat;

public class EmoticonCharacterTests
{
    [Test]
    public void A_code_from_00_to_20_changes_to_its_picture()
    {
        Assert.That(EmoticonCharacter.ReplaceCodes("hi #05"), Is.EqualTo("hi \uE005"));
        Assert.That(EmoticonCharacter.ReplaceCodes("#20"), Is.EqualTo("\uE014"));
    }

    [Test]
    public void A_code_with_no_picture_stays_text()
    {
        Assert.That(EmoticonCharacter.ReplaceCodes("#21 #5 #"), Is.EqualTo("#21 #5 #"));
    }

    [Test]
    public void Two_codes_with_no_space_between_them_change_to_two_pictures()
    {
        Assert.That(EmoticonCharacter.ReplaceCodes("#05#06"), Is.EqualTo("\uE005\uE006"));
    }

    [Test]
    public void A_hash_before_a_code_stays_text()
    {
        Assert.That(EmoticonCharacter.ReplaceCodes("##05"), Is.EqualTo("#\uE005"));
    }

    [Test]
    public void Find_codes_gives_the_columns_of_each_code_with_a_picture()
    {
        Assert.That(EmoticonCharacter.FindCodes("a#05 #21#20"),
            Is.EqualTo(new[] { new EmoticonCode(1, 4, 5), new EmoticonCode(8, 11, 20) }));
    }

    [Test]
    public void A_picture_changes_back_to_its_code()
    {
        Assert.That(EmoticonCharacter.RestoreCodes("hi \uE005\uE014!"), Is.EqualTo("hi #05#20!"));
    }

    [Test]
    public void A_private_use_character_with_no_picture_stays_as_it_is()
    {
        Assert.That(EmoticonCharacter.RestoreCodes("\uE015"), Is.EqualTo("\uE015"));
    }

    [Test]
    public void A_picture_counts_as_its_3_characters_in_the_length_with_codes()
    {
        Assert.That(EmoticonCharacter.RestoreCodes("hi \uE005").Length, Is.EqualTo(6));
    }
}
