using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Top.Client.Core;
using Top.Logging;

namespace Top.Client.Features.Blocking;

public class BlockList
{
    public const string FileName = "block_list.json";

    private readonly string _path;

    private readonly HashSet<string> _playerNames = new(StringComparer.Ordinal);

    public BlockList(string path)
    {
        _path = path;

        Read();
    }

    public bool Contains(string playerName)
    {
        return _playerNames.Contains(playerName);
    }

    public void Block(string playerName)
    {
        if (_playerNames.Add(playerName))
        {
            Save();
        }
    }

    public void Unblock(string playerName)
    {
        if (_playerNames.Remove(playerName))
        {
            Save();
        }
    }

    private void Read()
    {
        if (!File.Exists(_path))
        {
            return;
        }

        try
        {
            if (JsonFile.Read<string[]>(_path) is { } playerNames)
            {
                _playerNames.UnionWith(playerNames.Where(playerName => playerName != null));
            }
        }
        catch (JsonException exception)
        {
            Log.Error($"{_path} did not parse, starting with no blocked players", exception);
        }
        catch (IOException exception)
        {
            Log.Error($"{_path} did not read, starting with no blocked players", exception);
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            JsonFile.Write(_path, _playerNames.Order(StringComparer.Ordinal).ToArray());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Log.Error($"{_path} did not save", exception);
        }
    }
}
