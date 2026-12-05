namespace TaskManagementSystem.BLL.DTOs.Webhooks;

public record WebhookDto(
    int Id,
    int ProjectId,
    string ProjectName,
    string Name,
    string TargetUrl,
    bool IsActive,
    IReadOnlyList<string> Events)
{
    public string StatusText => IsActive ? "Active" : "Paused";

    public string EventsText => Events.Count == 0 ? "No events subscribed" : string.Join(", ", Events);

    public int EventCount => Events.Count;
}

public record WebhookInputDto(
    int ProjectId,
    string Name,
    string TargetUrl,
    bool IsActive,
    IReadOnlyList<string> Events);

public record WebhookDeliveryResultDto(bool Succeeded, int? StatusCode, string Message, long ElapsedMilliseconds)
{
    public string StatusText => Succeeded
        ? StatusCode.HasValue ? $"{StatusCode} OK in {ElapsedMilliseconds} ms" : $"Delivered in {ElapsedMilliseconds} ms"
        : $"Failed: {Message}";
}
