using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace OpenPKO.Client.LegacyBridge.Tests
{
    internal static class Fixtures
    {
        internal static string FixturesPath => typeof(Fixtures).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .First(a => a.Key == "FixturesPath").Value;

        internal static string Path(string relative)
        {
            return System.IO.Path.GetFullPath(System.IO.Path.Combine(FixturesPath, relative));
        }

        internal static byte[] ReadPacket(string name)
        {
            return Convert.FromHexString(File.ReadAllText(Path($"packets/{name}.hex")).Trim());
        }
    }
}
