
namespace TaskManagementSystem.BLL.DTOs;

public class SavedFilterDto
{
    public int Id { get; set; }
    public int? ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CriteriaJson { get; set; } = string.Empty;
    public string SharingScope { get; set; } = string.Empty;

    // True when the current user owns the filter.
    // Only the owner can edit or delete it.
    public bool IsMine { get; set; }
}

public class SavedFilterFormDto
{
    public int? ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CriteriaJson { get; set; } = "{}";
    public string SharingScope { get; set; } = FilterSharingScopes.Private;
}
public class SavedFilterCriteriaDto
{
    public string? Keyword { get; set; }
    public string? Priority { get; set; }
    public string? Status { get; set; }
    public bool AssignedToMe { get; set; }
    public bool OverdueOnly { get; set; }
}