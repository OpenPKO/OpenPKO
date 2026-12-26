using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Legacy.Tables.Readers
{
    public static class CharacterLevelUpReader
    {
        public static CharacterLevelUpRecord Read(TableRow row)
        {
            return new CharacterLevelUpRecord
            {
                Id = row.NextInt(),
                Name = row.NextString(),
                Exp = row.NextLong(),
            };
        }
    }
}
