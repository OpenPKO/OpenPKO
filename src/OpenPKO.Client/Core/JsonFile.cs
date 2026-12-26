using System;
using System.IO;
using System.Text.Json;

namespace OpenPKO.Client.Core;

public static class JsonFile
{
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    public static T? Read<T>(string path)
    {
        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options);
    }

    public static void Write<T>(string path, T value)
    {
        var text = JsonSerializer.Serialize(value, Options);
        var temporaryPath = $"{path}.{Path.GetRandomFileName()}.tmp";

        try
        {
            File.WriteAllText(temporaryPath, text);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public static bool IsFileError(Exception exception)
    {
        return exception is IOException or UnauthorizedAccessException;
    }
}
