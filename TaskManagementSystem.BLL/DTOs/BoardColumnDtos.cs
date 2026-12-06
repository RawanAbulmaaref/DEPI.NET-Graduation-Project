
namespace TaskManagementSystem.BLL.DTOs;

public class BoardColumnDto
{
    public int Id { get; set; }
    public int BoardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }
    public int? WipLimit { get; set; }
    public bool IsCompletionColumn { get; set; }
}

public class BoardColumnFormDto
{
    public int BoardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Position { get; set; }
    public int? WipLimit { get; set; }
    public bool IsCompletionColumn { get; set; }
}
