using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Legacy.Tables.Readers
{
    public static class SailLevelUpReader
    {
        public static SailLevelUpRecord Read(TableRow row)
        {
            return new SailLevelUpRecord
            {
                Id = row.NextInt(),
                Name = row.NextString(),
                Exp = row.NextLong(),
            };
        }
    }
}
