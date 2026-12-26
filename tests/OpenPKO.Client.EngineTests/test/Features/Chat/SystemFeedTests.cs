using System.Collections.Generic;
using System.IO;
using GdUnit4;
using OpenPKO.Client.Features.Blocking;
using OpenPKO.Client.Features.Chat;
using OpenPKO.Client.UI.Localization;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Chat;

[TestSuite]
[RequireGodotRuntime]
public class SystemFeedTests
{
    private ChatLog _chat = null!;

    private SystemFeed _feed = null!;

    private readonly List<string> _announcedTexts = [];

    [BeforeTest]
    public void CreateFeed()
    {
        _chat = new ChatLog("Xena",
            new BlockList(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName(), BlockList.FileName)));
        _feed = new SystemFeed(_chat, new Localizer("en"));
        _announcedTexts.Clear();
        _feed.Announced += _announcedTexts.Add;
    }

    [TestCase]
    public void A_written_text_is_a_system_message_with_no_announcement()
    {
        _feed.Write("Obtained Apple x 1");

        AssertThat(_chat.Messages).ContainsExactly(new SystemChatMessage("Obtained Apple x 1"));
        AssertThat(_announcedTexts).IsEmpty();
    }

    [TestCase]
    public void An_announced_text_is_a_system_message_and_an_announcement()
    {
        _feed.Announce("Quest slots are all taken.");

        AssertThat(_chat.Messages).ContainsExactly(new SystemChatMessage("Quest slots are all taken."));
        AssertThat(_announcedTexts).ContainsExactly("Quest slots are all taken.");
    }

    [TestCase]
    public void A_localized_text_is_written_in_the_language_of_the_localizer()
    {
        _feed.Write(new LocalizedText("ground-items.auto-pick-on"));
        _feed.Announce(new LocalizedText("navigation.no-route"));

        AssertThat(_chat.Messages).ContainsExactly(new SystemChatMessage("Auto pick is on"),
            new SystemChatMessage("There is no route to this place."));
        AssertThat(_announcedTexts).ContainsExactly("There is no route to this place.");
    }
}
