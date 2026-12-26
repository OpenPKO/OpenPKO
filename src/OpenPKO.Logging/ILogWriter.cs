using System;

namespace OpenPKO.Logging
{
    public interface ILogWriter
    {
        void Write(LogLevel level, string message, Exception exception);
    }
}
