namespace PowerRoute.Core.Models;

public sealed class PowerStateSnapshot
{
    public DateTimeOffset CapturedAt { get; set; }
    public string ActivePlanName { get; set; } = "Неизвестный план";
    public string? ActivePlanId { get; set; }
    public PowerSource PowerSource { get; set; }
    public int BatteryPercent { get; set; } = -1;
    public TimeSpan? EstimatedRemaining { get; set; }
    public string ReadMethod { get; set; } = "Windows API";
    public string? Warning { get; set; }

    public string SourceLabel => PowerSource switch
    {
        PowerSource.Ac => "От сети",
        PowerSource.Battery => "От батареи",
        _ => "Источник не определён"
    };

    public string BatteryLabel => BatteryPercent is >= 0 and <= 100
        ? $"{BatteryPercent}%"
        : "Недоступно";

    public string RemainingLabel => EstimatedRemaining is { } remaining && remaining.TotalSeconds >= 0
        ? FormatRemaining(remaining)
        : "Недоступно";

    public string CapturedLabel => CapturedAt.LocalDateTime.ToString("dd.MM.yyyy HH:mm");

    private static string FormatRemaining(TimeSpan value)
    {
        if (value.TotalHours >= 1)
        {
            return $"{(int)value.TotalHours} ч {value.Minutes} мин";
        }

        return $"{Math.Max(0, value.Minutes)} мин";
    }
}
