using System.Collections.Generic;
using System.IO;
using OpenPKO.Legacy.Text;

namespace OpenPKO.Legacy.Tables.Custom
{
    public class ItemLight
    {
        public string File;
        public int AnimationType;
        public int TransparencyType;
        public float Opacity;
    }

    public class ItemLitEntry
    {
        public readonly List<ItemLight> Lights = new List<ItemLight>();
    }

    public class ItemLitTable
    {
        private const int HeaderBytes = 24;

        private const int IdBytes = 4;

        private const int NameBytes = 64;

        private const int FileBytes = 128;

        public readonly List<ItemLitEntry> Items = new List<ItemLitEntry>();

        public static ItemLitTable Read(Stream stream)
        {
            using var reader = new BinaryReader(stream);
            var table = new ItemLitTable();

            reader.ReadBytes(HeaderBytes);

            var itemCount = reader.ReadUInt32();

            for (var i = 0; i < itemCount; i++)
            {
                reader.ReadBytes(IdBytes + NameBytes + FileBytes);

                var entry = new ItemLitEntry();
                var lightCount = reader.ReadUInt32();

                for (var j = 0; j < lightCount; j++)
                {
                    reader.ReadBytes(IdBytes);

                    entry.Lights.Add(new ItemLight
                    {
                        File = ReadFixedString(reader, FileBytes),
                        AnimationType = (int)reader.ReadUInt32(),
                        TransparencyType = (int)reader.ReadUInt32(),
                        Opacity = reader.ReadSingle(),
                    });
                }

                table.Items.Add(entry);
            }

            return table;
        }

        private static string ReadFixedString(BinaryReader reader, int length)
        {
            var bytes = reader.ReadBytes(length);
            var end = System.Array.IndexOf(bytes, (byte)0);

            return Gbk.GetString(bytes, 0, end < 0 ? length : end);
        }
    }
}
