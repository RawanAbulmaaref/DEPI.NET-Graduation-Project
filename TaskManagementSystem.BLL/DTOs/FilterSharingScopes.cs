namespace TaskManagementSystem.BLL.DTOs;

public static class FilterSharingScopes
{
    public const string Private = "Private";   // only the owner
    public const string Project = "Project";   // everyone who can view the project

    public static readonly IReadOnlyList<string> All = new[] { Private, Project };
}

