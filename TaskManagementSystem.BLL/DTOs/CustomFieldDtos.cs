
namespace TaskManagementSystem.BLL.DTOs;

public class CustomFieldDto
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public List<string> AllowedValues { get; set; } = new();
}

public class CustomFieldFormDto
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = "Text";

    // One value per line in the form
    public string? AllowedValuesText { get; set; }
}
