using System;
using OpenPKO.Contracts;

namespace OpenPKO.Client.Messages.Play.Commands
{
    public class SpendStatPointCommand : IServerCommand
    {
        public SpendStatPointCommand(CharacterStat stat)
        {
            if (stat is < CharacterStat.Strength or > CharacterStat.Luck)
            {
                throw new ArgumentOutOfRangeException(nameof(stat), stat, "A stat point goes only to a base stat.");
            }

            Stat = stat;
        }

        public CharacterStat Stat { get; }
    }
}
