using Top.Client.Messages.Party.Data;

namespace Top.Client.Features.Party;

public record PartyMember(uint CharacterId, string Name, bool IsLeader, PartyMemberVitals? Vitals);
