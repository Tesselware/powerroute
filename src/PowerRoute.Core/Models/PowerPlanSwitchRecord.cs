namespace PowerRoute.Core.Models;

public sealed class PowerPlanSwitchRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; set; }
    public Guid? FromPlanId { get; set; }
    public string FromPlanName { get; set; } = "Неизвестный план";
    public Guid ToPlanId { get; set; }
    public string ToPlanName { get; set; } = "План Windows";
    public bool Succeeded { get; set; }
    public bool IsUndo { get; set; }
    public string? Error { get; set; }

    public string ResultLabel => Succeeded ? (IsUndo ? "Отменено" : "Применено") : "Ошибка";
    public string OccurredLabel => OccurredAt.LocalDateTime.ToString("dd.MM.yyyy HH:mm");
}
