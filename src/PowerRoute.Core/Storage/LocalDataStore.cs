using System.Text.Json;
using System.Text.Json.Serialization;
using PowerRoute.Core.Models;

namespace PowerRoute.Core.Storage;

public sealed class LocalDataStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public LocalDataStore(string? rootDirectory = null)
    {
        var configuredRoot = Environment.GetEnvironmentVariable("POWERROUTE_DATA_ROOT");
        RootDirectory = rootDirectory
            ?? (string.IsNullOrWhiteSpace(configuredRoot)
                ? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Tesselware",
                    "PowerRoute")
                : configuredRoot);

        DataFilePath = Path.Combine(RootDirectory, "local-state.json");
    }

    public string RootDirectory { get; }
    public string DataFilePath { get; }

    public async Task<LocalDataState> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(DataFilePath))
        {
            return new LocalDataState();
        }

        await using var stream = File.OpenRead(DataFilePath);
        var state = await JsonSerializer.DeserializeAsync<LocalDataState>(stream, JsonOptions, cancellationToken);
        return state ?? new LocalDataState();
    }

    public async Task SaveAsync(LocalDataState state, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(RootDirectory);
        var temporaryPath = $"{DataFilePath}.{Guid.NewGuid():N}.tmp";

        try
        {
            await using (var stream = File.Create(temporaryPath))
            {
                await JsonSerializer.SerializeAsync(stream, state, JsonOptions, cancellationToken);
            }

            File.Move(temporaryPath, DataFilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public static void AddSnapshot(LocalDataState state, PowerStateSnapshot snapshot, int maxEntries = 20)
    {
        state.History.Insert(0, snapshot);
        if (state.History.Count > maxEntries)
        {
            state.History.RemoveRange(maxEntries, state.History.Count - maxEntries);
        }
    }

    public static void AddSwitchRecord(LocalDataState state, PowerPlanSwitchRecord record, int maxEntries = 30)
    {
        state.SwitchHistory.Insert(0, record);
        if (state.SwitchHistory.Count > maxEntries)
        {
            state.SwitchHistory.RemoveRange(maxEntries, state.SwitchHistory.Count - maxEntries);
        }
    }

    public static void SetBackup(LocalDataState state, PowerPlanBackup backup)
    {
        state.LastSwitchBackup = backup;
    }

    public static void MarkBackupReverted(LocalDataState state, DateTimeOffset revertedAt)
    {
        if (state.LastSwitchBackup is null)
        {
            return;
        }

        state.LastSwitchBackup.IsReverted = true;
        state.LastSwitchBackup.RevertedAt = revertedAt;
    }
}


