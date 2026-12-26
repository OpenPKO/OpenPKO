using System.Numerics;

namespace OpenPKO.Client.Messages.Play.Data
{
    public record CharacterPosture(int Action, int Angle, Vector2 Position, float Height);
}
