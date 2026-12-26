using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace OpenPKO.Content
{
    public interface IContentSource
    {
        Task<byte[]> Read(string path);

        Stream Open(string path);

        bool Exists(string path);

        IEnumerable<string> List(string prefix);
    }
}
