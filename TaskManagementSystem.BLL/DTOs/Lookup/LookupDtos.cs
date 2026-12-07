namespace TaskManagementSystem.BLL.DTOs.Lookup;

// Small option lists the forms and filters bind to
public record ProjectOptionDto(int Id, string Name);

public record TaskOptionDto(int Id, string Title, string ProjectName, double? EstimatedHours)
{
    public string Label => string.IsNullOrWhiteSpace(ProjectName) ? Title : $"{Title} · {ProjectName}";
}

public record UserOptionDto(string Id, string Name)
{
    public string DisplayName => Name;
}

public record LabelOptionDto(int Id, string Name, string Color);

public record ColumnOptionDto(int Id, string Name, string BoardName)
{
    public string Label => string.IsNullOrWhiteSpace(BoardName) ? Name : $"{BoardName} / {Name}";
}

public record WebhookOptionDto(int Id, string Name, string TargetUrl);
