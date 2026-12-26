using PowerRoute.Core.Models;
using PowerRoute.Core.Storage;

namespace PowerRoute.Core.Tests;

[TestClass]
public sealed class PowerRouteCoreTests
{
    [TestMethod]
    public void Snapshot_FormatsBatteryAndSourceLabels()
    {
        var snapshot = new PowerStateSnapshot
        {
            PowerSource = PowerSource.Battery,
            BatteryPercent = 78,
            EstimatedRemaining = TimeSpan.FromHours(2) + TimeSpan.FromMinutes(14)
        };

        Assert.AreEqual("От батареи", snapshot.SourceLabel);
        Assert.AreEqual("78%", snapshot.BatteryLabel);
        Assert.AreEqual("2 ч 14 мин", snapshot.RemainingLabel);
    }

    [TestMethod]
    public void Snapshot_UsesUnavailableLabelsWhenWindowsHasNoBatteryData()
    {
        var snapshot = new PowerStateSnapshot
        {
            PowerSource = PowerSource.Ac,
            BatteryPercent = -1,
            EstimatedRemaining = null
        };

        Assert.AreEqual("От сети", snapshot.SourceLabel);
        Assert.AreEqual("Недоступно", snapshot.BatteryLabel);
        Assert.AreEqual("Недоступно", snapshot.RemainingLabel);
    }

    [TestMethod]
    public async Task LocalDataStore_RoundTripsState()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new LocalDataStore(directory);
            var state = new LocalDataState
            {
                Settings = new AppSettings { Theme = "Dark" },
                History =
                [
                    new PowerStateSnapshot
                    {
                        CapturedAt = DateTimeOffset.Parse("2026-01-02T03:04:05+03:00"),
                        ActivePlanName = "Сбалансированный",
                        PowerSource = PowerSource.Ac,
                        BatteryPercent = 91
                    }
                ]
            };

            await store.SaveAsync(state);
            var restored = await store.LoadAsync();

            Assert.AreEqual("Dark", restored.Settings.Theme);
            Assert.HasCount(1, restored.History);
            Assert.AreEqual("Сбалансированный", restored.History[0].ActivePlanName);
            Assert.AreEqual(PowerSource.Ac, restored.History[0].PowerSource);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task LocalDataStore_LoadsEmptyStateWhenFileIsMissing()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new LocalDataStore(directory);
            var state = await store.LoadAsync();

            Assert.IsNotNull(state.Settings);
            Assert.HasCount(0, state.History);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void AddSnapshot_KeepsNewestEntriesFirstAndTrimsHistory()
    {
        var state = new LocalDataState();
        for (var index = 0; index < 4; index++)
        {
            LocalDataStore.AddSnapshot(
                state,
                new PowerStateSnapshot { ActivePlanName = $"План {index}" },
                maxEntries: 3);
        }

        Assert.HasCount(3, state.History);
        Assert.AreEqual("План 3", state.History[0].ActivePlanName);
        Assert.AreEqual("План 1", state.History[2].ActivePlanName);
    }

    private static string CreateTemporaryDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "PowerRoute.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        return directory;
    }
}




