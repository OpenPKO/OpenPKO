using OpenPKO.Legacy.Tables.Records;

namespace OpenPKO.Legacy.Tables.Readers
{
    public static class AreaSetReader
    {
        public static AreaRecord Read(TableRow row)
        {
            return new AreaRecord
            {
                Id = row.NextInt(),
                Name = row.NextString(),
                Color = row.NextIntList(),
                Music = row.NextInt(),
                EnvColor = row.NextIntList(),
                LightColor = row.NextIntList(),
                LightDir = row.NextVector3(),
                IsCity = row.NextBool()
            };
        }
    }
}
