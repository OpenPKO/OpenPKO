using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using OpenPKO.Legacy.Text;

namespace OpenPKO.Legacy.Tables.Custom
{
    /// <summary>
    /// Reads scripts/lua/filter.clu, which fills the name table of the original client text filter with one
    /// <c>UI_AddFilterTextToNameTable("text")</c> call for each forbidden text. A name, a ship name or a stall name
    /// that contains one of the texts is not legal.
    /// </summary>
    public class NameFilterScript
    {
        private static readonly Regex NameTableCall = new Regex(
            @"^\s*UI_AddFilterTextToNameTable\s*\(\s*""(?<text>[^""]*)""\s*\)");

        private NameFilterScript(IReadOnlyList<string> nameTexts)
        {
            NameTexts = nameTexts;
        }

        public IReadOnlyList<string> NameTexts { get; }

        public static NameFilterScript Read(Stream stream)
        {
            return new NameFilterScript(Gbk.ReadLines(stream)
                .Select(line => NameTableCall.Match(line))
                .Where(call => call.Success)
                .Select(call => call.Groups["text"].Value)
                .ToArray());
        }
    }
}
