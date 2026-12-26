using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OpenPKO.Conversion
{
    /// <summary>
    /// Finds a file of the original client by a name from data. The original client runs on Windows, where names
    /// ignore case, so a name in a table or in another file can differ in case from the name on disk. Each segment
    /// of the path is looked up on its own: an exact match wins over a match that ignores case. Windows also drops
    /// the spaces and dots at the end of a name, so the lookup drops them too.
    /// </summary>
    public static class CaseInsensitivePath
    {
        private static readonly char[] Separators = ['/', '\\'];

        private static readonly char[] TrailingCharacters = [' ', '.'];

        private static readonly EnumerationOptions AnyCase = new EnumerationOptions
        {
            MatchCasing = MatchCasing.CaseInsensitive,
            AttributesToSkip = 0,
        };

        public static string Find(string root, params string[] segments)
        {
            var path = root;

            foreach (var segment in Split(segments))
            {
                path = FindEntry(path, segment) ?? Path.Combine(path, segment);
            }

            return path;
        }

        public static string FindFile(string folder, string relativePath)
        {
            var path = Find(folder, relativePath);

            return File.Exists(path) ? path : null;
        }

        public static string FindFolder(string parentFolder, string relativePath)
        {
            var path = Find(parentFolder, relativePath);

            return Directory.Exists(path) ? path : null;
        }

        public static List<string> FindFiles(string folder, string pattern)
        {
            return Directory.Exists(folder)
                ? Directory.EnumerateFiles(folder, pattern, AnyCase).Order(StringComparer.Ordinal).ToList()
                : [];
        }

        private static IEnumerable<string> Split(string[] segments)
        {
            return segments
                .SelectMany(path => (path ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries))
                .Select(TrimEnd)
                .Where(segment => segment.Length > 0);
        }

        private static string TrimEnd(string segment)
        {
            return segment is "." or ".." ? segment : segment.TrimEnd(TrailingCharacters);
        }

        private static string FindEntry(string folder, string name)
        {
            var exact = Path.Combine(folder, name);

            if (Path.Exists(exact))
            {
                return exact;
            }

            return Directory.Exists(folder)
                ? Directory.EnumerateFileSystemEntries(folder)
                    .Where(entry => string.Equals(Path.GetFileName(entry), name, StringComparison.OrdinalIgnoreCase))
                    .Order(StringComparer.Ordinal)
                    .FirstOrDefault()
                : null;
        }
    }
}
