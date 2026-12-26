using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Commands;

namespace OpenPKO.Client.Features.Lobby.Create;

public enum CreationStep
{
    Closed,
    Intro,
    Pick,
    Paths,
    Look,
    City,
    Confirm,
    Creating,
    Created,
}

public enum CharacterNameResult
{
    Valid,
    Empty,
    TooShort,
    TooLong,
    NotLettersOrDigits,
}

public class CharacterCreationFlow
{
    public const int ShortestNameLength = 3;

    public const int LongestNameLength = 16;

    private const float FullTurn = 360f;

    public CreationStep Step { get; private set; } = CreationStep.Intro;

    public StartingCharacterLook? StartingCharacter { get; private set; }

    public int HairIndex { get; private set; }

    public int FaceIndex { get; private set; }

    public int HairId => (StartingCharacter?.FirstHairId ?? 0) + HairIndex;

    public int FaceId => (StartingCharacter?.FirstFaceId ?? 0) + FaceIndex;

    public string CharacterName { get; private set; } = string.Empty;

    public StartingCity? City { get; private set; }

    public float TurnDegrees { get; private set; }

    public void StartJourney()
    {
        Step = CreationStep.Pick;
    }

    public void PickCharacter(StartingCharacterLook character)
    {
        StartingCharacter = character;
        HairIndex = 0;
        FaceIndex = 0;
        CharacterName = string.Empty;
        TurnDegrees = 0f;
        Step = CreationStep.Paths;
    }

    public void Continue()
    {
        Step = CreationStep.Look;
    }

    public void ChangeName(string characterName)
    {
        CharacterName = characterName;
    }

    public CharacterNameResult ChooseCity()
    {
        var result = CheckName(CharacterName);

        if (result == CharacterNameResult.Valid)
        {
            Step = CreationStep.City;
        }

        return result;
    }

    private static CharacterNameResult CheckName(string name)
    {
        if (name.Length == 0)
        {
            return CharacterNameResult.Empty;
        }

        if (!name.All(char.IsAsciiLetterOrDigit))
        {
            return CharacterNameResult.NotLettersOrDigits;
        }

        return name.Length switch
        {
            < ShortestNameLength => CharacterNameResult.TooShort,
            > LongestNameLength => CharacterNameResult.TooLong,
            _ => CharacterNameResult.Valid,
        };
    }

    public void SelectCity(StartingCity city)
    {
        City = city;
        Step = CreationStep.Confirm;
    }

    public CreateCharacterCommand Create()
    {
        Step = CreationStep.Creating;

        return new CreateCharacterCommand(CharacterName, City?.Birthplace ?? string.Empty, StartingCharacter?.TypeId ?? 0,
            HairId, FaceId);
    }

    public void CompleteCreation()
    {
        Step = CreationStep.Created;
    }

    public void FailCreation(ServerErrorCode code)
    {
        if (code == ServerErrorCode.CharacterNameTaken)
        {
            City = null;
            Step = CreationStep.Look;
        }
        else
        {
            Step = CreationStep.Confirm;
        }
    }

    public void Turn(float degrees)
    {
        TurnDegrees = (((TurnDegrees + degrees) % FullTurn) + FullTurn) % FullTurn;
    }

    public void FaceFront()
    {
        TurnDegrees = 0f;
    }

    public void StepHair(int step)
    {
        HairIndex = Wrap(HairIndex + step, StartingCharacter?.HairCount ?? 1);
    }

    public void StepFace(int step)
    {
        FaceIndex = Wrap(FaceIndex + step, StartingCharacter?.FaceCount ?? 1);
    }

    private static int Wrap(int index, int count)
    {
        return ((index % count) + count) % count;
    }

    public void GoBack()
    {
        if (Step == CreationStep.Creating)
        {
            return;
        }

        if (Step == CreationStep.Confirm)
        {
            City = null;
        }

        Step = Step switch
        {
            CreationStep.Confirm => CreationStep.City,
            CreationStep.City => CreationStep.Look,
            CreationStep.Look => CreationStep.Paths,
            CreationStep.Paths => CreationStep.Pick,
            CreationStep.Pick => CreationStep.Intro,
            _ => CreationStep.Closed,
        };
    }
}
