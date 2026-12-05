namespace TaskManagementSystem.BLL.DTOs;

public class WebhookDto
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TargetUrl { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<string> Events { get; set; } = new();
}

public class WebhookFormDto
{
    public int ProjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TargetUrl { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public List<string> Events { get; set; } = new();
}
