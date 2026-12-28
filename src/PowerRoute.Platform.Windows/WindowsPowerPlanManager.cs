using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using PowerRoute.Core.Models;
using PowerRoute.Core.Services;

namespace PowerRoute.Platform.Windows;

public sealed class WindowsPowerPlanManager : IPowerPlanManager
{
    private static readonly Regex PowerSchemeRegex = new(
        @"(?<guid>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})(?:\s*\((?<name>[^)]*)\))?(?<active>\s*\*)?",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public Task<IReadOnlyList<PowerPlanInfo>> GetPlansAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() => ReadPlans(cancellationToken), cancellationToken);
    }

    public async Task<PowerPlanInfo?> GetActivePlanAsync(CancellationToken cancellationToken = default)
    {
        var plans = await GetPlansAsync(cancellationToken);
        return plans.FirstOrDefault(plan => plan.IsActive);
    }

    public Task ApplyPlanAsync(Guid planId, CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (planId == Guid.Empty)
            {
                throw new ArgumentException("Идентификатор плана пуст.", nameof(planId));
            }

            var result = NativeMethods.PowerSetActiveScheme(IntPtr.Zero, ref planId);
            if (result != 0)
            {
                throw new InvalidOperationException($"Windows не применила план питания. Код {result}.");
            }
        }, cancellationToken);
    }

    private static IReadOnlyList<PowerPlanInfo> ReadPlans(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var output = RunPowerCfgList();
        var activePlanId = TryGetActivePlanId();
        var plans = new List<PowerPlanInfo>();

        foreach (Match match in PowerSchemeRegex.Matches(output))
        {
            if (!Guid.TryParse(match.Groups["guid"].Value, out var id))
            {
                continue;
            }

            var parsedName = match.Groups["name"].Success && !string.IsNullOrWhiteSpace(match.Groups["name"].Value)
                ? match.Groups["name"].Value.Trim()
                : "План Windows";
            var name = TryReadFriendlyName(id) ?? parsedName;
            plans.Add(new PowerPlanInfo
            {
                Id = id,
                Name = name,
                IsActive = activePlanId == id || match.Groups["active"].Success
            });
        }

        if (plans.Count == 0)
        {
            throw new InvalidOperationException("Windows не вернула список планов питания.");
        }

        return plans
            .OrderByDescending(plan => plan.IsActive)
            .ThenBy(plan => plan.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    private static string RunPowerCfgList()
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = "/LIST",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            }
        };

        process.Start();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit(3000);
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException("Windows не вернула список планов питания.");
        }

        return output;
    }

    private static Guid? TryGetActivePlanId()
    {
        var result = NativeMethods.PowerGetActiveScheme(IntPtr.Zero, out var pointer);
        if (result != 0 || pointer == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            return Marshal.PtrToStructure<Guid>(pointer);
        }
        finally
        {
            NativeMethods.LocalFree(pointer);
        }
    }

    private static string? TryReadFriendlyName(Guid schemeGuid)
    {
        var buffer = new byte[1024];
        uint bufferSize = (uint)buffer.Length;
        var result = NativeMethods.PowerReadFriendlyName(
            IntPtr.Zero,
            ref schemeGuid,
            IntPtr.Zero,
            IntPtr.Zero,
            buffer,
            ref bufferSize);

        if (result != 0 || bufferSize < 2)
        {
            return null;
        }

        return Encoding.Unicode.GetString(buffer, 0, (int)bufferSize).TrimEnd('\0', ' ', '\r', '\n');
    }

    private static class NativeMethods
    {
        [DllImport("powrprof.dll", SetLastError = true)]
        public static extern uint PowerGetActiveScheme(IntPtr userRootPowerKey, out IntPtr activePolicyGuid);

        [DllImport("powrprof.dll", SetLastError = true)]
        public static extern uint PowerSetActiveScheme(IntPtr userRootPowerKey, ref Guid activePolicyGuid);

        [DllImport("powrprof.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern uint PowerReadFriendlyName(
            IntPtr rootPowerKey,
            ref Guid schemeGuid,
            IntPtr subGroupOfPowerSettingsGuid,
            IntPtr powerSettingGuid,
            [Out] byte[] buffer,
            ref uint bufferSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr LocalFree(IntPtr handle);
    }
}

