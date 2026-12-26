using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Party.Data
{
    public record PartyMemberVitals(
        int Level,
        int Hp,
        int MaxHp,
        int Sp,
        int MaxSp,
        int TypeId,
        CharacterLook? Look);
}
