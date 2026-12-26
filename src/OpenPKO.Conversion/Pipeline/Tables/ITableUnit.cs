using System.Collections.Generic;
using OpenPKO.Contracts.Tables;

namespace OpenPKO.Conversion.Pipeline.Tables
{
    /// <summary>
    /// A table the pipeline emits. Entries are null when the client is
    /// missing the source table.
    /// </summary>
    public interface ITableUnit
    {
        string Name { get; }

        string Path { get; }

        IEnumerable<TableEntry> Entries();
    }
}
