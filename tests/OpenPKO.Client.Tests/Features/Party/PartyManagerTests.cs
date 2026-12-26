using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.Messages.Party.Data;
using OpenPKO.Client.Messages.Party.Events;
using PartyMember = OpenPKO.Client.Features.Party.PartyMember;
using PartyMemberMessage = OpenPKO.Client.Messages.Party.Data.PartyMember;

namespace OpenPKO.Client.Tests.Features.Party;

public class PartyManagerTests
{
    private const uint PlayerId = 12;

    private static readonly PartyMemberMessage Player = new PartyMemberMessage(PlayerId, "T1");

    private static readonly PartyMemberMessage Anne = new PartyMemberMessage(4, "Anne");

    private static readonly PartyMemberMessage Mary = new PartyMemberMessage(7, "Mary");

    private static readonly PartyMemberMessage Jack = new PartyMemberMessage(9, "Jack");

    private static readonly PartyMemberVitals AnneVitals = new PartyMemberVitals(3, 80, 109, 20, 38, 1, null);

    private static readonly PartyMemberVitals AnneHurtVitals = new PartyMemberVitals(3, 40, 109, 20, 38, 1, null);

    private PartyManager _party;

    [SetUp]
    public void CreateParty()
    {
        _party = new PartyManager(PlayerId);
    }

    [Test]
    public void A_new_roster_has_no_party()
    {
        Assert.That(_party.Members, Is.Empty);
        Assert.That(_party.IsPlayerLeader, Is.False);
    }

    [Test]
    public void The_members_are_the_list_without_the_player_in_list_order_and_the_first_entry_leads()
    {
        Join(Anne, Player, Mary);

        Assert.That(_party.Members.Select(member => member.Name), Is.EqualTo(new[] { "Anne", "Mary" }));
        Assert.That(_party.Members.Select(member => member.IsLeader), Is.EqualTo(new[] { true, false }));
        Assert.That(_party.IsPlayerLeader, Is.False);
    }

    [Test]
    public void The_player_leads_when_the_player_is_the_first_entry()
    {
        Join(Player, Anne);

        Assert.That(_party.IsPlayerLeader, Is.True);
        Assert.That(_party.Members.Single().IsLeader, Is.False);
    }

    [Test]
    public void The_next_member_leads_after_the_leader_leaves()
    {
        Join(Anne, Player, Mary);

        Change(PartyChangeKind.Left, "Anne", Player, Mary);

        Assert.That(_party.IsPlayerLeader, Is.True);
        Assert.That(_party.Members.Select(member => member.Name), Is.EqualTo(new[] { "Mary" }));
        Assert.That(_party.Members.Single().IsLeader, Is.False);
    }

    [Test]
    public void A_list_without_the_player_is_no_party()
    {
        Join(Anne, Mary);

        Assert.That(_party.Members, Is.Empty);
        Assert.That(_party.IsPlayerLeader, Is.False);
    }

    [Test]
    public void A_new_member_has_a_name_and_no_vitals()
    {
        Join(Anne, Player);

        Assert.That(_party.Members.Single(), Is.EqualTo(new PartyMember(4, "Anne", true, null)));
    }

    [Test]
    public void Vitals_for_a_member_are_kept_on_the_member()
    {
        Join(Anne, Player);

        _party.ChangeVitals(new PartyMemberVitalsChangedEvent(Anne.CharacterId, AnneVitals));

        Assert.That(_party.Members.Single().Vitals, Is.EqualTo(AnneVitals));
    }

    [Test]
    public void New_vitals_replace_the_old_vitals()
    {
        Join(Anne, Player);
        _party.ChangeVitals(new PartyMemberVitalsChangedEvent(Anne.CharacterId, AnneVitals));

        _party.ChangeVitals(new PartyMemberVitalsChangedEvent(Anne.CharacterId, AnneHurtVitals));

        Assert.That(_party.Members.Single().Vitals, Is.EqualTo(AnneHurtVitals));
    }

    [Test]
    public void Vitals_for_an_unknown_id_are_ignored()
    {
        Join(Anne, Player);

        _party.ChangeVitals(new PartyMemberVitalsChangedEvent(Mary.CharacterId, AnneVitals));

        Assert.That(_party.Members.Single().Vitals, Is.Null);
    }

    [Test]
    public void A_hit_on_a_member_changes_the_hp_and_keeps_the_other_vitals()
    {
        Join(Anne, Player);
        _party.ChangeVitals(new PartyMemberVitalsChangedEvent(Anne.CharacterId, AnneVitals));

        var isChanged = _party.ChangeHp(Anne.CharacterId, 40);

        Assert.That(isChanged, Is.True);
        Assert.That(_party.Members.Single().Vitals, Is.EqualTo(AnneHurtVitals));
    }

    [Test]
    public void A_hit_on_a_member_with_no_vitals_yet_changes_nothing()
    {
        Join(Anne, Player);

        var isChanged = _party.ChangeHp(Anne.CharacterId, 40);

        Assert.That(isChanged, Is.False);
        Assert.That(_party.Members.Single().Vitals, Is.Null);
    }

    [Test]
    public void A_hit_on_a_character_out_of_the_party_changes_nothing()
    {
        Join(Anne, Player);
        _party.ChangeVitals(new PartyMemberVitalsChangedEvent(Anne.CharacterId, AnneVitals));

        var isChanged = _party.ChangeHp(Mary.CharacterId, 40);

        Assert.That(isChanged, Is.False);
        Assert.That(_party.Members.Single().Vitals, Is.EqualTo(AnneVitals));
    }

    [Test]
    public void Vitals_with_no_party_are_ignored()
    {
        _party.ChangeVitals(new PartyMemberVitalsChangedEvent(Anne.CharacterId, AnneVitals));

        Assert.That(_party.Members, Is.Empty);
    }

    [Test]
    public void A_member_that_stays_keeps_its_vitals_when_another_joins()
    {
        Join(Anne, Player);
        _party.ChangeVitals(new PartyMemberVitalsChangedEvent(Anne.CharacterId, AnneVitals));

        Join(Anne, Player, Mary);

        Assert.That(_party.Members.Select(member => member.Vitals), Is.EqualTo(new[] { AnneVitals, null }));
    }

    [Test]
    public void A_member_that_leaves_goes_away_and_the_others_keep_their_vitals()
    {
        Join(Anne, Player, Mary, Jack);
        _party.ChangeVitals(new PartyMemberVitalsChangedEvent(Anne.CharacterId, AnneVitals));

        Change(PartyChangeKind.Left, "Mary", Anne, Player, Jack);

        Assert.That(_party.Members.Select(member => member.Name), Is.EqualTo(new[] { "Anne", "Jack" }));
        Assert.That(_party.Members[0].Vitals, Is.EqualTo(AnneVitals));
    }

    [Test]
    public void A_kicked_member_goes_away()
    {
        Join(Player, Anne, Mary);

        Change(PartyChangeKind.Kicked, "Anne", Player, Mary);

        Assert.That(_party.Members.Select(member => member.Name), Is.EqualTo(new[] { "Mary" }));
    }

    [Test]
    public void The_end_of_the_party_removes_every_member()
    {
        Join(Anne, Player);

        Change(PartyChangeKind.Left, "Anne");

        Assert.That(_party.Members, Is.Empty);
        Assert.That(_party.IsPlayerLeader, Is.False);
    }

    [Test]
    public void The_player_leaving_ends_the_party_for_the_player()
    {
        Join(Anne, Player, Mary);

        Change(PartyChangeKind.Left, "T1", Anne, Mary);

        Assert.That(_party.Members, Is.Empty);
    }

    [Test]
    public void The_player_kicked_ends_the_party_for_the_player()
    {
        Join(Anne, Player, Mary);

        Change(PartyChangeKind.Kicked, "T1", Anne, Mary);

        Assert.That(_party.Members, Is.Empty);
    }

    [Test]
    public void The_party_stays_while_only_vitals_arrive_as_after_a_map_change()
    {
        Join(Anne, Player);

        _party.ChangeVitals(new PartyMemberVitalsChangedEvent(Anne.CharacterId, AnneVitals));
        _party.ChangeVitals(new PartyMemberVitalsChangedEvent(Anne.CharacterId, AnneHurtVitals));

        Assert.That(_party.Members.Single(), Is.EqualTo(new PartyMember(4, "Anne", true, AnneHurtVitals)));
    }

    [Test]
    public void The_name_of_a_party_member_comes_from_the_member_list()
    {
        Join(Player, Anne);

        Assert.That(_party.FindName(Anne.CharacterId), Is.EqualTo("Anne"));
    }

    [Test]
    public void The_name_of_the_player_in_a_party_is_the_player_name()
    {
        Join(Player, Anne);

        Assert.That(_party.FindName(PlayerId), Is.EqualTo("T1"));
    }

    [Test]
    public void A_character_that_is_not_in_the_party_has_no_name()
    {
        Join(Player, Anne);

        Assert.That(_party.FindName(Mary.CharacterId), Is.Null);
    }

    [Test]
    public void After_the_player_leaves_the_party_the_player_has_no_name()
    {
        Join(Player, Anne);
        Change(PartyChangeKind.Left, "T1", Anne);

        Assert.That(_party.FindName(PlayerId), Is.Null);
        Assert.That(_party.FindName(Anne.CharacterId), Is.Null);
    }

    private void Join(params PartyMemberMessage[] members)
    {
        Change(PartyChangeKind.Joined, members[^1].Name, members);
    }

    private void Change(PartyChangeKind kind, string changedMemberName, params PartyMemberMessage[] members)
    {
        _party.ChangeMembers(new PartyChangedEvent(kind, changedMemberName, members));
    }
}
