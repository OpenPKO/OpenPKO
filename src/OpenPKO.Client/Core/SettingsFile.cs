using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using OpenPKO.Logging;

namespace OpenPKO.Client.Core;

internal class SettingsFile(string path)
{
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
    {
        Converters = { new EnumNameConverter() }
    };

    private readonly JsonObject _savedAtStart = ReadSavedAtStart(path);

    public Setting<T> Read<T>(string name, Func<T> createDefault)
    {
        return new Setting<T>(this, name, createDefault, ReadValue(_savedAtStart, name, createDefault));
    }

    public void Save<T>(string name, Func<T> createDefault, Func<T, T> change)
    {
        try
        {
            var saved = ReadSaved(path);
            saved[name] = JsonSerializer.SerializeToNode(change(ReadValue(saved, name, createDefault)), Options);
            JsonFile.Write(path, saved);
        }
        catch (Exception exception) when (JsonFile.IsFileError(exception))
        {
            Log.Error($"{name} in {path} did not save", exception);
        }
    }

    public void Remove(string name)
    {
        try
        {
            var saved = ReadSaved(path);
            saved.Remove(name);
            JsonFile.Write(path, saved);
        }
        catch (Exception exception) when (JsonFile.IsFileError(exception))
        {
            Log.Error($"{name} in {path} did not reset", exception);
        }
    }

    private static JsonObject ReadSavedAtStart(string path)
    {
        try
        {
            return ReadSaved(path);
        }
        catch (Exception exception) when (JsonFile.IsFileError(exception))
        {
            Log.Error($"{path} did not read, starting with the default settings", exception);

            return [];
        }
    }

    private static JsonObject ReadSaved(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            return JsonFile.Read<JsonNode>(path) as JsonObject ?? [];
        }
        catch (JsonException exception)
        {
            Log.Error($"{path} did not read, starting with the default settings", exception);

            return [];
        }
    }

    private T ReadValue<T>(JsonObject saved, string name, Func<T> createDefault)
    {
        if (saved[name] is not { } node)
        {
            return createDefault();
        }

        try
        {
            return node.Deserialize<T>(Options) ?? createDefault();
        }
        catch (JsonException exception)
        {
            Log.Error($"{name} in {path} did not read, starting with its default", exception);

            return createDefault();
        }
    }
}
