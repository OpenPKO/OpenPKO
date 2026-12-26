using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenPKO.Client.Core;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.MainMenu.Servers;

public class ServerStore
{
    private const string AccountNamesProperty = "AccountNames";

    private readonly string _path;

    private readonly string _folderRootPath;

    private readonly List<ServerEntry> _entries = [];

    public ServerStore(string path, string folderRootPath)
    {
        _path = path;
        _folderRootPath = folderRootPath;

        Read();
    }

    public IReadOnlyList<ServerEntry> Entries => _entries;

    public ServerEntry? LastServer => _entries
        .Where(entry => entry.LastLogin.HasValue)
        .MaxBy(entry => entry.LastLogin);

    public ServerEntry Add(string name, string host, int port)
    {
        ServerEntry entry = new ServerEntry { Name = name, Host = host, Port = port };

        _entries.Add(entry);

        Save();

        return entry;
    }

    public void Edit(ServerEntry entry, string name, string host, int port)
    {
        entry.Name = name;
        entry.Host = host;
        entry.Port = port;

        Save();
    }

    public void Remove(ServerEntry entry)
    {
        _entries.Remove(entry);

        Save();
        DeleteFolder(entry);
    }

    public string FindFolderPath(ServerEntry entry)
    {
        return Path.Combine(_folderRootPath, entry.Id);
    }

    public void RememberLogin(ServerEntry entry, string accountName, DateTime time)
    {
        entry.RememberLogin(accountName, time);

        Save();
    }

    public void ForgetAccount(ServerEntry entry, string accountName)
    {
        entry.ForgetAccount(accountName);

        Save();
    }

    private static ServerEntry? ToServerEntry(JsonElement row)
    {
        if (row.Deserialize<ServerEntry>() is not { } entry)
        {
            return null;
        }

        if (!row.TryGetProperty(nameof(ServerEntry.Accounts), out _)
            && row.TryGetProperty(AccountNamesProperty, out JsonElement names)
            && names.ValueKind == JsonValueKind.Array)
        {
            entry.Accounts = names.EnumerateArray()
                .Where(name => name.ValueKind == JsonValueKind.String)
                .Select(name => new AccountEntry(name.GetString()!, null))
                .ToList();
        }

        return entry;
    }

    private static bool HasSavedId(JsonElement row)
    {
        return row.TryGetProperty(nameof(ServerEntry.Id), out JsonElement id)
               && id.ValueKind == JsonValueKind.String
               && Guid.TryParse(id.GetString(), out _);
    }

    private void DeleteFolder(ServerEntry entry)
    {
        string folderPath = FindFolderPath(entry);

        try
        {
            if (Directory.Exists(folderPath))
            {
                Directory.Delete(folderPath, true);
            }
        }
        catch (Exception exception) when (JsonFile.IsFileError(exception))
        {
            Log.Error($"{folderPath} of the removed server did not delete", exception);
        }
    }

    private void Save()
    {
        try
        {
            JsonFile.Write(_path, _entries);
        }
        catch (Exception exception) when (JsonFile.IsFileError(exception))
        {
            Log.Error($"{_path} did not save", exception);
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
            using JsonDocument saved = JsonDocument.Parse(File.ReadAllText(_path));

            if (saved.RootElement.ValueKind != JsonValueKind.Array)
            {
                Log.Error($"{_path} is not a list of servers, starting with no servers");

                return;
            }

            bool hasNewIds = false;

            foreach (JsonElement row in saved.RootElement.EnumerateArray())
            {
                if (ToServerEntry(row) is not { } entry)
                {
                    continue;
                }

                if (!HasSavedId(row))
                {
                    entry.Id = ServerEntry.CreateId();
                    hasNewIds = true;
                }

                _entries.Add(entry);
            }

            if (hasNewIds)
            {
                Save();
            }
        }
        catch (JsonException exception)
        {
            Log.Error($"{_path} did not parse, starting with no servers", exception);
        }
    }
}
