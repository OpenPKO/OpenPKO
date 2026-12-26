using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace OpenPKO.Client.UI.Fonts;

public static class PictureFontWriter
{
    private const int UnitsPerPixel = 64;

    private const ushort FirstPictureGlyph = 1;

    private const uint TrueTypeVersion = 0x00010000;

    private const uint TableVersion = 0x00010000;

    private const int TableDirectoryHeaderLength = 12;

    private const int TableRecordLength = 16;

    private const int TableAlignment = 4;

    private const int HeaderChecksumAdjustmentOffset = 8;

    private const uint ChecksumBase = 0xB1B0AFBA;

    private const ushort WindowsPlatform = 3;

    private const ushort UnicodeBasicPlaneEncoding = 1;

    private const ushort EnglishUnitedStatesLanguage = 0x0409;

    private const ushort FamilyNameIdentifier = 1;

    private const string FamilyName = "Pictures";

    public static byte[] Write(PictureFontLayout layout, char firstCharacter, IReadOnlyList<byte[]> pictures)
    {
        if (pictures.Count == 0)
        {
            throw new ArgumentException("a picture font needs one picture or more", nameof(pictures));
        }

        var font = new PictureFont(layout, firstCharacter, pictures);
        var tables = new SortedDictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["CBDT"] = font.WriteBitmapData(out var pictureOffsets),
            ["CBLC"] = font.WriteBitmapLocations(pictureOffsets),
            ["OS/2"] = font.WriteMetrics(),
            ["cmap"] = font.WriteCharacterMap(),
            ["head"] = font.WriteHeader(),
            ["hhea"] = font.WriteHorizontalHeader(),
            ["hmtx"] = font.WriteHorizontalMetrics(),
            ["maxp"] = font.WriteMaximumProfile(),
            ["name"] = WriteNames(),
            ["post"] = font.WritePostScript()
        };

        return WriteFile(tables);
    }

    private static byte[] WriteFile(SortedDictionary<string, byte[]> tables)
    {
        var entrySelector = (int)Math.Log2(tables.Count);
        var searchRange = (1 << entrySelector) * TableRecordLength;
        var file = new FontStream();

        file.WriteUInt32(TrueTypeVersion);
        file.WriteUInt16(tables.Count);
        file.WriteUInt16(searchRange);
        file.WriteUInt16(entrySelector);
        file.WriteUInt16((tables.Count * TableRecordLength) - searchRange);

        var offset = TableDirectoryHeaderLength + (tables.Count * TableRecordLength);
        var headerOffset = 0;

        foreach (var (tag, table) in tables)
        {
            file.WriteTag(tag);
            file.WriteUInt32(ComputeChecksum(table));
            file.WriteUInt32((uint)offset);
            file.WriteUInt32((uint)table.Length);

            if (tag == "head")
            {
                headerOffset = offset;
            }

            offset += AlignLength(table.Length);
        }

        foreach (var table in tables.Values)
        {
            file.WriteBytes(table);
            file.WriteZeros(AlignLength(table.Length) - table.Length);
        }

        var bytes = file.ToArray();

        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(headerOffset + HeaderChecksumAdjustmentOffset),
            ChecksumBase - ComputeChecksum(bytes));

        return bytes;
    }

    private static byte[] WriteNames()
    {
        const ushort format = 0;
        const ushort recordCount = 1;
        const ushort stringOffset = 6 + (12 * recordCount);
        var family = Encoding.BigEndianUnicode.GetBytes(FamilyName);
        var table = new FontStream();

        table.WriteUInt16(format);
        table.WriteUInt16(recordCount);
        table.WriteUInt16(stringOffset);
        table.WriteUInt16(WindowsPlatform);
        table.WriteUInt16(UnicodeBasicPlaneEncoding);
        table.WriteUInt16(EnglishUnitedStatesLanguage);
        table.WriteUInt16(FamilyNameIdentifier);
        table.WriteUInt16(family.Length);
        table.WriteUInt16(0);
        table.WriteBytes(family);

        return table.ToArray();
    }

    private static int AlignLength(int length)
    {
        return (length + TableAlignment - 1) & ~(TableAlignment - 1);
    }

    private static uint ComputeChecksum(byte[] bytes)
    {
        var sum = 0u;

        for (var index = 0; index < bytes.Length; index += 4)
        {
            var word = 0u;

            for (var part = 0; part < 4; part++)
            {
                word = (word << 8) | (index + part < bytes.Length ? bytes[index + part] : 0u);
            }

            sum += word;
        }

        return sum;
    }

    private class PictureFont(PictureFontLayout layout, char firstCharacter, IReadOnlyList<byte[]> pictures)
    {
        private const ushort BitmapTableMajorVersion = 3;

        private const ushort BitmapTableMinorVersion = 0;

        private const int BitmapLocationHeaderLength = 8;

        private const int BitmapSizeLength = 48;

        private const int IndexSubTableArrayLength = 8;

        private const int IndexSubTableHeaderLength = 8;

        private const ushort OffsetIndexFormat = 1;

        private const ushort SmallMetricsPngImageFormat = 17;

        private const int ColorBitDepth = 32;

        private const int HorizontalMetricsFlag = 1;

        private const int LineMetricsCaretAndBearingLength = 5;

        private const int LineMetricsPaddingLength = 2;

        private const ushort MetricsVersion = 4;

        private const ushort RegularWeight = 400;

        private const ushort MediumWidth = 5;

        private const int ScriptAndStrikeoutFieldsLength = 10 * 2;

        private const int FamilyClassLength = 2;

        private const int PanoseLength = 10;

        private const int PrivateUseAreaBitInSecondRange = 60 - 32;

        private const string NoVendor = "    ";

        private const ushort RegularSelection = 0x40;

        private const ushort TypographicMetricsSelection = 0x80;

        private const uint LatinCodePage = 1;

        private const ushort SegmentMappingFormat = 4;

        private const ushort SegmentMappingLength = 32;

        private const ushort SegmentCount = 2;

        private const ushort LastSegmentCharacter = 0xFFFF;

        private const uint HeaderMagicNumber = 0x5F0F3CF5;

        private const ushort BaselineAtZeroFlag = 0x0001;

        private const ushort LeftSideBearingAtZeroFlag = 0x0002;

        private const ushort IntegerScalingFlag = 0x0008;

        private const int DatesLength = 16;

        private const short LeftToRightDirectionHint = 2;

        private const short CaretSlopeRise = 1;

        private const int CaretOffsetAndReservedLength = 2 + 8;

        private const int MaximumProfileOutlineFieldsLength = 4 * 2;

        private const ushort MaximumZones = 2;

        private const int MaximumProfileInstructionFieldsLength = 8 * 2;

        private const uint PostScriptVersion = 0x00030000;

        private const int PostScriptFieldsLength = 28;

        private int GlyphCount => pictures.Count + 1;

        private int UnitsPerEm => layout.FontSize * UnitsPerPixel;

        private int Advance => layout.PictureSize * UnitsPerPixel;

        private char LastCharacter => (char)(firstCharacter + pictures.Count - 1);

        public byte[] WriteBitmapData(out uint[] pictureOffsets)
        {
            var table = new FontStream();

            table.WriteUInt16(BitmapTableMajorVersion);
            table.WriteUInt16(BitmapTableMinorVersion);
            pictureOffsets = new uint[pictures.Count + 1];

            for (var index = 0; index < pictures.Count; index++)
            {
                pictureOffsets[index] = (uint)table.Length;
                table.WriteByte(layout.PictureSize);
                table.WriteByte(layout.PictureSize);
                table.WriteByte(0);
                table.WriteByte(layout.PictureTop);
                table.WriteByte(layout.PictureSize);
                table.WriteUInt32((uint)pictures[index].Length);
                table.WriteBytes(pictures[index]);
            }

            pictureOffsets[pictures.Count] = (uint)table.Length;

            return table.ToArray();
        }

        public byte[] WriteBitmapLocations(uint[] pictureOffsets)
        {
            const uint sizeCount = 1;
            const uint indexSubTableCount = 1;
            var table = new FontStream();

            table.WriteUInt16(BitmapTableMajorVersion);
            table.WriteUInt16(BitmapTableMinorVersion);
            table.WriteUInt32(sizeCount);

            table.WriteUInt32(BitmapLocationHeaderLength + BitmapSizeLength);
            table.WriteUInt32((uint)(IndexSubTableArrayLength + IndexSubTableHeaderLength
                + (sizeof(uint) * pictureOffsets.Length)));
            table.WriteUInt32(indexSubTableCount);
            table.WriteUInt32(0);
            WriteLineMetrics(table);
            WriteLineMetrics(table);
            table.WriteUInt16(FirstPictureGlyph);
            table.WriteUInt16(pictures.Count);
            table.WriteByte(layout.FontSize);
            table.WriteByte(layout.FontSize);
            table.WriteByte(ColorBitDepth);
            table.WriteByte(HorizontalMetricsFlag);

            table.WriteUInt16(FirstPictureGlyph);
            table.WriteUInt16(pictures.Count);
            table.WriteUInt32(IndexSubTableArrayLength);

            table.WriteUInt16(OffsetIndexFormat);
            table.WriteUInt16(SmallMetricsPngImageFormat);
            table.WriteUInt32(pictureOffsets[0]);

            foreach (var offset in pictureOffsets)
            {
                table.WriteUInt32(offset - pictureOffsets[0]);
            }

            return table.ToArray();
        }

        public byte[] WriteMetrics()
        {
            var table = new FontStream();

            table.WriteUInt16(MetricsVersion);
            table.WriteInt16(UnitsPerEm);
            table.WriteUInt16(RegularWeight);
            table.WriteUInt16(MediumWidth);
            table.WriteUInt16(0);
            table.WriteZeros(ScriptAndStrikeoutFieldsLength + FamilyClassLength + PanoseLength);
            table.WriteUInt32(0);
            table.WriteUInt32(1u << PrivateUseAreaBitInSecondRange);
            table.WriteUInt32(0);
            table.WriteUInt32(0);
            table.WriteTag(NoVendor);
            table.WriteUInt16(RegularSelection | TypographicMetricsSelection);
            table.WriteUInt16(firstCharacter);
            table.WriteUInt16(LastCharacter);
            table.WriteInt16(layout.Ascent * UnitsPerPixel);
            table.WriteInt16(-layout.Descent * UnitsPerPixel);
            table.WriteInt16(0);
            table.WriteUInt16(layout.Ascent * UnitsPerPixel);
            table.WriteUInt16(layout.Descent * UnitsPerPixel);
            table.WriteUInt32(LatinCodePage);
            table.WriteUInt32(0);
            table.WriteInt16(0);
            table.WriteInt16(0);
            table.WriteUInt16(0);
            table.WriteUInt16(' ');
            table.WriteUInt16(0);

            return table.ToArray();
        }

        public byte[] WriteCharacterMap()
        {
            const ushort version = 0;
            const ushort encodingCount = 1;
            const uint subTableOffset = 4 + 8;
            const ushort segmentSearchRange = 4;
            const ushort segmentEntrySelector = 1;
            const ushort segmentRangeShift = (2 * SegmentCount) - segmentSearchRange;
            var table = new FontStream();

            table.WriteUInt16(version);
            table.WriteUInt16(encodingCount);
            table.WriteUInt16(WindowsPlatform);
            table.WriteUInt16(UnicodeBasicPlaneEncoding);
            table.WriteUInt32(subTableOffset);

            table.WriteUInt16(SegmentMappingFormat);
            table.WriteUInt16(SegmentMappingLength);
            table.WriteUInt16(0);
            table.WriteUInt16(2 * SegmentCount);
            table.WriteUInt16(segmentSearchRange);
            table.WriteUInt16(segmentEntrySelector);
            table.WriteUInt16(segmentRangeShift);
            table.WriteUInt16(LastCharacter);
            table.WriteUInt16(LastSegmentCharacter);
            table.WriteUInt16(0);
            table.WriteUInt16(firstCharacter);
            table.WriteUInt16(LastSegmentCharacter);
            table.WriteUInt16((FirstPictureGlyph - firstCharacter) & 0xFFFF);
            table.WriteUInt16(1);
            table.WriteUInt16(0);
            table.WriteUInt16(0);

            return table.ToArray();
        }

        public byte[] WriteHeader()
        {
            const uint fontRevision = 0x00010000;
            var table = new FontStream();

            table.WriteUInt32(TableVersion);
            table.WriteUInt32(fontRevision);
            table.WriteUInt32(0);
            table.WriteUInt32(HeaderMagicNumber);
            table.WriteUInt16(BaselineAtZeroFlag | LeftSideBearingAtZeroFlag | IntegerScalingFlag);
            table.WriteUInt16(UnitsPerEm);
            table.WriteZeros(DatesLength);
            table.WriteInt16(0);
            table.WriteInt16((layout.PictureTop - layout.PictureSize) * UnitsPerPixel);
            table.WriteInt16(Advance);
            table.WriteInt16(layout.PictureTop * UnitsPerPixel);
            table.WriteUInt16(0);
            table.WriteUInt16(layout.FontSize);
            table.WriteInt16(LeftToRightDirectionHint);
            table.WriteInt16(0);
            table.WriteInt16(0);

            return table.ToArray();
        }

        public byte[] WriteHorizontalHeader()
        {
            const int metricDataFormatLength = 2;
            var table = new FontStream();

            table.WriteUInt32(TableVersion);
            table.WriteInt16(layout.Ascent * UnitsPerPixel);
            table.WriteInt16(-layout.Descent * UnitsPerPixel);
            table.WriteInt16(0);
            table.WriteUInt16(Advance);
            table.WriteInt16(0);
            table.WriteInt16(0);
            table.WriteInt16(Advance);
            table.WriteInt16(CaretSlopeRise);
            table.WriteInt16(0);
            table.WriteZeros(CaretOffsetAndReservedLength + metricDataFormatLength);
            table.WriteUInt16(GlyphCount);

            return table.ToArray();
        }

        public byte[] WriteHorizontalMetrics()
        {
            var table = new FontStream();

            foreach (var _ in Enumerable.Range(0, GlyphCount))
            {
                table.WriteUInt16(Advance);
                table.WriteInt16(0);
            }

            return table.ToArray();
        }

        public byte[] WriteMaximumProfile()
        {
            var table = new FontStream();

            table.WriteUInt32(TableVersion);
            table.WriteUInt16(GlyphCount);
            table.WriteZeros(MaximumProfileOutlineFieldsLength);
            table.WriteUInt16(MaximumZones);
            table.WriteZeros(MaximumProfileInstructionFieldsLength);

            return table.ToArray();
        }

        public byte[] WritePostScript()
        {
            var table = new FontStream();

            table.WriteUInt32(PostScriptVersion);
            table.WriteZeros(PostScriptFieldsLength);

            return table.ToArray();
        }

        private void WriteLineMetrics(FontStream table)
        {
            table.WriteByte(layout.Ascent);
            table.WriteByte(-layout.Descent);
            table.WriteByte(layout.PictureSize);
            table.WriteZeros(LineMetricsCaretAndBearingLength);
            table.WriteByte(layout.PictureTop);
            table.WriteByte(layout.PictureTop - layout.PictureSize);
            table.WriteZeros(LineMetricsPaddingLength);
        }
    }

    private class FontStream
    {
        private readonly MemoryStream _stream = new();

        public int Length => (int)_stream.Length;

        public void WriteByte(int value)
        {
            _stream.WriteByte(unchecked((byte)value));
        }

        public void WriteUInt16(int value)
        {
            Span<byte> bytes = stackalloc byte[2];

            BinaryPrimitives.WriteUInt16BigEndian(bytes, unchecked((ushort)value));
            _stream.Write(bytes);
        }

        public void WriteInt16(int value)
        {
            WriteUInt16(value);
        }

        public void WriteUInt32(uint value)
        {
            Span<byte> bytes = stackalloc byte[4];

            BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
            _stream.Write(bytes);
        }

        public void WriteTag(string tag)
        {
            _stream.Write(Encoding.ASCII.GetBytes(tag));
        }

        public void WriteBytes(byte[] bytes)
        {
            _stream.Write(bytes);
        }

        public void WriteZeros(int count)
        {
            _stream.Write(new byte[count]);
        }

        public byte[] ToArray()
        {
            return _stream.ToArray();
        }
    }
}
