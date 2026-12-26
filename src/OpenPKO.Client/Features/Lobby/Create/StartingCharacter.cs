using System.Collections.Generic;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Features.Lobby.Create;

public record CharacterBranch(int JobId, IReadOnlyList<int> AdvancedJobIds);

public record CharacterScenePart(uint PartId, int RestEndFrame, uint? FollowerPartId = null, uint? CarrierDummyId = null);

public record StartingCharacterPortrait(
    int BodyItemId,
    int GlovesItemId,
    int ShoesItemId,
    int WeaponItemId,
    float Height,
    int OffHandItemId = 0);

public record StartingCharacter(
    StartingCharacterLook Look,
    CharacterScenePart ScenePart,
    string TextKey,
    IReadOnlyList<CharacterBranch> Branches,
    StartingCharacterPortrait Portrait)
{
    public CharacterLook ToPortraitLook()
    {
        var equipment = new int[(int)EquipmentSlot.RightHand + 1];

        equipment[(int)EquipmentSlot.Face] = Look.FirstFaceId;
        equipment[(int)EquipmentSlot.Body] = Portrait.BodyItemId;
        equipment[(int)EquipmentSlot.Gloves] = Portrait.GlovesItemId;
        equipment[(int)EquipmentSlot.Shoes] = Portrait.ShoesItemId;
        equipment[(int)EquipmentSlot.RightHand] = Portrait.WeaponItemId;
        equipment[(int)EquipmentSlot.LeftHand] = Portrait.OffHandItemId;

        return new CharacterLook(Look.FirstHairId, equipment);
    }
}
