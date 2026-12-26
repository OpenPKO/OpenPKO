using NUnit.Framework;
using OpenPKO.Client.Features.Chat;

namespace OpenPKO.Client.Tests.Features.Chat;

public class ChatTextTests
{
    [Test]
    public void A_code_from_00_to_20_is_an_emoticon()
    {
        Assert.That(ChatText.Parse("hello #05").Parts,
            Is.EqualTo(new[] { new ChatTextPart("hello "), new ChatTextPart("#05", 5) }));
        Assert.That(ChatText.Parse("#20 bye").Parts,
            Is.EqualTo(new[] { new ChatTextPart("#20", 20), new ChatTextPart(" bye") }));
    }

    [Test]
    public void A_code_with_no_picture_stays_text()
    {
        Assert.That(ChatText.Parse("#21 and #5").Parts, Is.EqualTo(new[] { new ChatTextPart("#21 and #5") }));
    }

    [Test]
    public void Two_codes_with_no_space_between_them_are_two_emoticons()
    {
        Assert.That(ChatText.Parse("#05#06").Parts,
            Is.EqualTo(new[] { new ChatTextPart("#05", 5), new ChatTextPart("#06", 6) }));
    }

    [Test]
    public void A_code_inside_markup_characters_is_an_emoticon_and_the_markup_stays_text()
    {
        Assert.That(ChatText.Parse("[b]#05[/b]").Parts,
            Is.EqualTo(new[] { new ChatTextPart("[b]"), new ChatTextPart("#05", 5), new ChatTextPart("[/b]") }));
    }

    [Test]
    public void A_text_with_no_code_is_one_part()
    {
        Assert.That(ChatText.Parse("##0 #x5 #").Parts, Is.EqualTo(new[] { new ChatTextPart("##0 #x5 #") }));
    }

    [Test]
    public void A_line_break_is_one_space()
    {
        Assert.That(ChatText.Parse("wait\nfor me").Parts, Is.EqualTo(new[] { new ChatTextPart("wait for me") }));
    }

    [Test]
    public void A_picture_counts_as_one_character()
    {
        Assert.That(ChatText.Parse("hi #05").Length, Is.EqualTo(4));
    }

    [Test]
    public void Take_cuts_a_text_part_and_never_splits_a_code()
    {
        var text = ChatText.Parse("hi #05 bye");

        Assert.That(text.Take(2).Parts, Is.EqualTo(new[] { new ChatTextPart("hi") }));
        Assert.That(text.Take(4).Parts, Is.EqualTo(new[] { new ChatTextPart("hi "), new ChatTextPart("#05", 5) }));
        Assert.That(text.Take(6).Parts,
            Is.EqualTo(new[] { new ChatTextPart("hi "), new ChatTextPart("#05", 5), new ChatTextPart(" b") }));
    }
}
