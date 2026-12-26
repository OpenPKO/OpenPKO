using System;
using Godot;
using OpenPKO.Logging;

namespace OpenPKO.Client.Core;

public class GodotLogWriter : ILogWriter
{
    public void Write(LogLevel level, string message, Exception? exception)
    {
        var text = exception == null ? message : $"{message}: {exception}";

        switch (level)
        {
            case LogLevel.Error:
            case LogLevel.Warning:
                GD.PrintErr(text);
                break;
            default:
                GD.Print(text);
                break;
        }
    }
}
