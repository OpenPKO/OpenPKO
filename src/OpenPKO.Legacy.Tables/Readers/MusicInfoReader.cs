using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Legacy.Tables.Readers
{
    public static class MusicInfoReader
    {
        public static MusicInfoRecord Read(TableRow row)
        {
            return new MusicInfoRecord
            {
                Id = row.NextInt(),
                Name = row.NextString(),
                IsSound = row.NextBool()
            };
        }
    }
}
