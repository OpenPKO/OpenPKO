using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Legacy.Tables.Readers
{
    public static class ResourceInfoReader
    {
        public static ResourceInfoRecord Read(TableRow row)
        {
            return new ResourceInfoRecord
            {
                Id = row.NextInt(),
                Name = row.NextString(),
                Type = row.NextEnum<ResourceType>()
            };
        }
    }
}
