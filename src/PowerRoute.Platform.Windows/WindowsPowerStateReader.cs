using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using PowerRoute.Core.Models;
using PowerRoute.Core.Services;

namespace PowerRoute.Platform.Windows;

public sealed class WindowsPowerStateReader : IPowerStateReader
{
    public Task<PowerStateSnapshot> ReadAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() => ReadSynchronously(cancellationToken), cancellationToken);
    }

    private static PowerStateSnapshot ReadSynchronously(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!NativeMethods.GetSystemPowerStatus(out var systemStatus))
        {
            throw new InvalidOperationException("Windows не вернула состояние питания.");
        }

        var plan = TryReadActivePlanNative() ?? TryReadActivePlanWithPowerCfg();
        if (plan is null)
        {
            throw new InvalidOperationException("Не удалось прочитать активный план питания.");
        }

        var batteryPercent = systemStatus.BatteryLifePercent == 255
            ? -1
            : Math.Clamp((int)systemStatus.BatteryLifePercent, 0, 100);

        TimeSpan? remaining = systemStatus.BatteryLifeTime >= 0
            ? TimeSpan.FromSeconds(systemStatus.BatteryLifeTime)
            : null;

        var source = systemStatus.ACLineStatus switch
        {
            1 => PowerSource.Ac,
            0 => PowerSource.Battery,
            _ => PowerSource.Unknown
        };

        return new PowerStateSnapshot
        {
            CapturedAt = DateTimeOffset.Now,
            ActivePlanName = plan.Value.Name,
            ActivePlanId = plan.Value.Id,
            PowerSource = source,
            BatteryPercent = batteryPercent,
            EstimatedRemaining = remaining,
            ReadMethod = plan.Value.ReadMethod,
            Warning = source == PowerSource.Unknown ? "Windows не сообщила источник питания." : null
        };
    }

    private static (string Id, string Name, string ReadMethod)? TryReadActivePlanNative()
    {
        var result = NativeMethods.PowerGetActiveScheme(IntPtr.Zero, out var schemePointer);
        if (result != 0 || schemePointer == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var schemeGuid = Marshal.PtrToStructure<Guid>(schemePointer);
            var name = TryReadFriendlyName(schemeGuid);
            return (schemeGuid.ToString(), name ?? "Активный план Windows", "Windows Power API");
        }
        finally
        {
            NativeMethods.LocalFree(schemePointer);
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

    private static (string Id, string Name, string ReadMethod)? TryReadActivePlanWithPowerCfg()
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = "/GETACTIVESCHEME",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.Unicode,
                StandardErrorEncoding = Encoding.Unicode
            }
        };

        try
        {
            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(3000);
            if (process.ExitCode != 0)
            {
                return null;
            }

            var match = Regex.Match(
                output,
                @"(?<guid>[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})(?:\s*\((?<name>[^)]*)\))?");

            if (!match.Success)
            {
                return null;
            }

            var name = match.Groups["name"].Success && !string.IsNullOrWhiteSpace(match.Groups["name"].Value)
                ? match.Groups["name"].Value.Trim()
                : "Активный план Windows";

            return (match.Groups["guid"].Value, name, "powercfg read-only fallback");
        }
        catch
        {
            return null;
        }
    }

    private static class NativeMethods
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetSystemPowerStatus(out SystemPowerStatus systemPowerStatus);

        [DllImport("powrprof.dll", SetLastError = true)]
        public static extern uint PowerGetActiveScheme(IntPtr userRootPowerKey, out IntPtr activePolicyGuid);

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

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte Reserved1;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }
}


