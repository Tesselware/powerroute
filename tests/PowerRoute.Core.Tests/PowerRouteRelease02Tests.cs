using PowerRoute.Core.Models;
using PowerRoute.Core.Storage;
using PowerRoute.Platform.Windows;

namespace PowerRoute.Core.Tests;

[TestClass]
public sealed class PowerRouteRelease02Tests
{
    [TestMethod]
    public void SwitchRecord_FormatsResultLabels()
    {
        var record = new PowerPlanSwitchRecord { Succeeded = true, IsUndo = false };
        Assert.AreEqual("Применено", record.ResultLabel);
        record.IsUndo = true;
        Assert.AreEqual("Отменено", record.ResultLabel);
        record.Succeeded = false;
        Assert.AreEqual("Ошибка", record.ResultLabel);
    }

    [TestMethod]
    public void Rule_FormatsSourceSummary()
    {
        var rule = new PowerRouteRule
        {
            Source = PowerRuleSource.Battery,
            TargetPlanName = "Тихий"
        };

        StringAssert.Contains(rule.Summary, "от батареи");
        StringAssert.Contains(rule.Summary, "Тихий");
    }

    [TestMethod]
    public async Task LocalDataStore_RoundTripsSwitchesRulesAndBackup()
    {
        var directory = Path.Combine(Path.GetTempPath(), "PowerRoute.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var store = new LocalDataStore(directory);
            var state = new LocalDataState
            {
                Rules =
                [
                    new PowerRouteRule
                    {
                        Source = PowerRuleSource.Ac,
                        TargetPlanId = Guid.NewGuid(),
                        TargetPlanName = "Производительность",
                        IsEnabled = true
                    }
                ],
                SwitchHistory =
                [
                    new PowerPlanSwitchRecord
                    {
                        FromPlanName = "Сбалансированный",
                        ToPlanName = "Производительность",
                        Succeeded = true
                    }
                ],
                LastSwitchBackup = new PowerPlanBackup
                {
                    PreviousPlanId = Guid.NewGuid(),
                    PreviousPlanName = "Сбалансированный",
                    AppliedPlanId = Guid.NewGuid(),
                    AppliedPlanName = "Производительность",
                    CreatedAt = DateTimeOffset.UtcNow
                }
            };

            await store.SaveAsync(state);
            var restored = await store.LoadAsync();

            Assert.HasCount(1, restored.Rules);
            Assert.IsTrue(restored.Rules[0].IsEnabled);
            Assert.HasCount(1, restored.SwitchHistory);
            Assert.AreEqual("Производительность", restored.SwitchHistory[0].ToPlanName);
            Assert.IsNotNull(restored.LastSwitchBackup);
            Assert.AreEqual("Сбалансированный", restored.LastSwitchBackup!.PreviousPlanName);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public async Task WindowsPowerPlanManager_ReadsPlansAndActivePlan()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var manager = new WindowsPowerPlanManager();
        var plans = await manager.GetPlansAsync();
        var active = await manager.GetActivePlanAsync();

        Assert.IsNotEmpty(plans);
        Assert.IsNotNull(active);
        Assert.IsTrue(plans.Any(plan => plan.IsActive));
        Assert.AreEqual(active!.Id, plans.First(plan => plan.IsActive).Id);
    }
    [TestMethod]
    public async Task WindowsPowerPlanManager_CanReapplyActivePlanThroughWriteApi()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var manager = new WindowsPowerPlanManager();
        var active = await manager.GetActivePlanAsync();
        Assert.IsNotNull(active);

        await manager.ApplyPlanAsync(active!.Id);
        var after = await manager.GetActivePlanAsync();

        Assert.IsNotNull(after);
        Assert.AreEqual(active.Id, after!.Id);
    }
}
