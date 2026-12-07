using System.Text.Json;
using TaskManagementSystem.BLL.DTOs;

namespace TaskMangementSystem.PL.ViewModels
{
    // Shared by the screens that work on one project of the current workspace
    // (saved filters). The automation rules, webhooks and dashboard widgets screens
    // belong to the planning / automation feature and have their own view models.
    public class ProjectScopeViewModel
    {
        public int WorkspaceId { get; set; }
        public string WorkspaceName { get; set; } = string.Empty;

        // false when the user does not have the permission this screen needs
        public bool HasPermission { get; set; }

        public IReadOnlyList<ProjectOptionDto> Projects { get; set; } = new List<ProjectOptionDto>();
        public int? ProjectId { get; set; }
        public string? ProjectName => Projects.FirstOrDefault(p => p.Id == ProjectId)?.Name;
    }

    // ------------------------------------------------------------------ saved filters

    public class SavedFilterIndexViewModel : ProjectScopeViewModel
    {
        public IReadOnlyList<SavedFilterDto> Filters { get; set; } = new List<SavedFilterDto>();
    }

    // The form edits the filter as simple fields; they are stored in SavedFilter.CriteriaJson
    public class SavedFilterFormViewModel
    {
        public int? FilterId { get; set; }
        public string WorkspaceName { get; set; } = string.Empty;
        public IReadOnlyList<ProjectOptionDto> Projects { get; set; } = new List<ProjectOptionDto>();
        public SavedFilterInput Input { get; set; } = new();
        public bool IsEdit => FilterId.HasValue;
    }

    public class SavedFilterInput
    {
        public int? ProjectId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string SharingScope { get; set; } = FilterSharingScopes.Private;

        public string? Keyword { get; set; }
        public string? Priority { get; set; }
        public string? Status { get; set; }
        public bool AssignedToMe { get; set; }
        public bool OverdueOnly { get; set; }

        public SavedFilterFormDto ToDto() => new()
        {
            ProjectId = ProjectId,
            Name = Name ?? string.Empty,
            SharingScope = SharingScope,
            CriteriaJson = JsonSerializer.Serialize(new FilterCriteria
            {
                Keyword = Clean(Keyword),
                Priority = Clean(Priority),
                Status = Clean(Status),
                AssignedToMe = AssignedToMe,
                OverdueOnly = OverdueOnly
            }, FilterCriteria.JsonOptions)
        };

        public static SavedFilterInput FromDto(SavedFilterDto dto)
        {
            var c = FilterCriteria.Parse(dto.CriteriaJson);
            return new SavedFilterInput
            {
                ProjectId = dto.ProjectId,
                Name = dto.Name,
                SharingScope = dto.SharingScope,
                Keyword = c.Keyword,
                Priority = c.Priority,
                Status = c.Status,
                AssignedToMe = c.AssignedToMe,
                OverdueOnly = c.OverdueOnly
            };
        }

        private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }

    public class FilterCriteria
    {
        public static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public static readonly string[] Priorities = { "Low", "Medium", "High", "Critical" };

        public string? Keyword { get; set; }
        public string? Priority { get; set; }
        public string? Status { get; set; }
        public bool AssignedToMe { get; set; }
        public bool OverdueOnly { get; set; }

        public static FilterCriteria Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new FilterCriteria();
            try { return JsonSerializer.Deserialize<FilterCriteria>(json, JsonOptions) ?? new FilterCriteria(); }
            catch (JsonException) { return new FilterCriteria(); }
        }

        // "Priority is High · Overdue only" - shown in the list
        public static string Describe(string? json)
        {
            var c = Parse(json);
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(c.Keyword)) parts.Add($"Contains \"{c.Keyword}\"");
            if (!string.IsNullOrWhiteSpace(c.Priority)) parts.Add($"Priority is {c.Priority}");
            if (!string.IsNullOrWhiteSpace(c.Status)) parts.Add($"Status is {c.Status}");
            if (c.AssignedToMe) parts.Add("Assigned to me");
            if (c.OverdueOnly) parts.Add("Overdue only");
            return parts.Count == 0 ? "No conditions (all tasks)" : string.Join(" · ", parts);
        }
    }
}