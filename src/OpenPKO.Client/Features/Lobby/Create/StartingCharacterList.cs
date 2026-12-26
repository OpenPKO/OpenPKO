using System.Collections.Generic;

namespace OpenPKO.Client.Features.Lobby.Create;

public static class StartingCharacterList
{
    public const int NewbieJobId = 0;

    public const int StartLevel = 1;

    private const int Swordsman = 1;

    private const int Hunter = 2;

    private const int Explorer = 4;

    private const int Herbalist = 5;

    private const int Champion = 8;

    private const int Crusader = 9;

    private const int Sharpshooter = 12;

    private const int Cleric = 13;

    private const int SealMaster = 14;

    private const int Voyager = 16;

    private const int FirstFaceId = 2554;

    private const int FaceCount = 8;

    public static readonly IReadOnlyList<StartingCharacter> Characters =
    [
        new StartingCharacter(new StartingCharacterLook(1, 2000, 8, FirstFaceId, FaceCount), new CharacterScenePart(1, 125), "lance",
        [
            new CharacterBranch(Swordsman, [Crusader]),
            new CharacterBranch(Hunter, [Sharpshooter]),
            new CharacterBranch(Explorer, [Voyager]),
        ], new StartingCharacterPortrait(BodyItemId: 1930, GlovesItemId: 1937, ShoesItemId: 1941, WeaponItemId: 3800, Height: 2.6f,
            OffHandItemId: 3800)),
        new StartingCharacter(new StartingCharacterLook(2, 2062, 8, FirstFaceId, FaceCount), new CharacterScenePart(3, 360, FollowerPartId: 0),
            "carsise",
        [
            new CharacterBranch(Swordsman, [Champion]),
        ], new StartingCharacterPortrait(BodyItemId: 765, GlovesItemId: 4287, ShoesItemId: 4284, WeaponItemId: 6133, Height: 2.785f)),
        new StartingCharacter(new StartingCharacterLook(3, 2124, 8, FirstFaceId, FaceCount), new CharacterScenePart(2, 200), "phyllis",
        [
            new CharacterBranch(Hunter, [Sharpshooter]),
            new CharacterBranch(Herbalist, [Cleric, SealMaster]),
            new CharacterBranch(Explorer, [Voyager]),
        ], new StartingCharacterPortrait(BodyItemId: 1946, GlovesItemId: 1950, ShoesItemId: 1954, WeaponItemId: 0, Height: 2.245f,
            OffHandItemId: 31)),
        new StartingCharacter(new StartingCharacterLook(4, 2291, 4, FirstFaceId, FaceCount), new CharacterScenePart(4, 500, CarrierDummyId: 99),
            "ami",
        [
            new CharacterBranch(Herbalist, [Cleric, SealMaster]),
            new CharacterBranch(Explorer, [Voyager]),
        ], new StartingCharacterPortrait(BodyItemId: 1960, GlovesItemId: 1967, ShoesItemId: 1974, WeaponItemId: 3814, Height: 1.65f)),
    ];
}
