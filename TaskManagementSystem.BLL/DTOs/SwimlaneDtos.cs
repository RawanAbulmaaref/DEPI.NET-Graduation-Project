
namespace TaskManagementSystem.BLL.DTOs;

public class SwimlaneDto
{
    public int Id { get; set; }
    public int BoardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }
    public string? CategorizationCriterion { get; set; }
}

public class SwimlaneFormDto
{
    public int BoardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }
    public string? CategorizationCriterion { get; set; }
}
