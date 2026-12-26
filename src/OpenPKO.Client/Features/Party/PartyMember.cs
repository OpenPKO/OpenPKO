using OpenPKO.Client.Messages.Party.Data;

namespace OpenPKO.Client.Features.Party;

public record PartyMember(uint CharacterId, string Name, bool IsLeader, PartyMemberVitals? Vitals);
