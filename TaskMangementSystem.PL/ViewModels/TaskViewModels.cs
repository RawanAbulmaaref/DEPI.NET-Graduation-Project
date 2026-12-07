
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using TaskManagementSystem.Domain.Entities;

namespace TaskMangementSystem.PL.ViewModels
{
    // ---------- Create / edit form ----------
    public class TaskInputViewModel
    {
        public int? Id { get; set; }

        [Required]
        public int ColumnId { get; set; }

        public int? SwimlaneId { get; set; }

        [Required, StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required]
        public string Priority { get; set; } = "Medium";

        [DataType(DataType.Date)]
        [Display(Name = "Start date")]
        public DateTime? StartDate { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Due date")]
        public DateTime? DueDate { get; set; }

        [Range(0, 10000)]
        [Display(Name = "Estimated hours")]
        public double? EstimatedHours { get; set; }

        public int? SprintId { get; set; }
        public int? MilestoneId { get; set; }

        public List<string> AssigneeIds { get; set; } = new();
        public List<int> LabelIds { get; set; } = new();

        // Base64 of TaskItem.RowVersion, sent back on edit to detect concurrent changes
        public string? RowVersion { get; set; }
    }

    public class OptionItemViewModel
    {
        public string Value { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string? Extra { get; set; }
    }

    public class TaskFormOptionsViewModel
    {
        public int BoardId { get; set; }
        public string BoardName { get; set; } = string.Empty;
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;

        public List<OptionItemViewModel> Columns { get; set; } = new();
        public List<OptionItemViewModel> Swimlanes { get; set; } = new();
        public List<OptionItemViewModel> Labels { get; set; } = new();
        public List<OptionItemViewModel> Users { get; set; } = new();
        public List<OptionItemViewModel> Sprints { get; set; } = new();
        public List<OptionItemViewModel> Milestones { get; set; } = new();
    }

    public class TaskFormViewModel
    {
        public TaskInputViewModel Input { get; set; } = new();

        // Filled by the controller, never posted back, so it must not be bound or validated
        [BindNever, ValidateNever]
        public TaskFormOptionsViewModel Options { get; set; } = new();

        public bool IsEdit { get; set; }

        // Task.Assign: without it the assignee picker is hidden and the current assignees are kept
        public bool CanAssign { get; set; }
    }

    public class MoveTaskViewModel
    {
        public int TaskId { get; set; }
        public string TaskTitle { get; set; } = string.Empty;
        public int TargetColumnId { get; set; }

        [BindNever, ValidateNever]
        public List<OptionItemViewModel> Targets { get; set; } = new();
    }

    // ---------- Details page ----------
    public class ChecklistItemViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
    }

    public class DependencyViewModel
    {
        public int TaskId { get; set; }
        public string Key { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string DependencyType { get; set; } = string.Empty;
        public int LagMinutes { get; set; }
    }

    public class CustomFieldValueViewModel
    {
        public int CustomFieldId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string DataType { get; set; } = string.Empty;
        public string? Value { get; set; }

        // When not empty, the value must be one of these
        public List<string> AllowedValues { get; set; } = new();
    }

    public class TaskDetailsViewModel
    {
        public int Id { get; set; }
        public string Key { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Priority { get; set; } = string.Empty;
        public int ColumnId { get; set; }
        public string ColumnName { get; set; } = string.Empty;
        public int BoardId { get; set; }
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public string? SprintName { get; set; }
        public string? MilestoneName { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? DueDate { get; set; }
        public double? EstimatedHours { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime LastModifiedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public List<string> Assignees { get; set; } = new();
        public List<string> Labels { get; set; } = new();
        public List<ChecklistItemViewModel> Checklist { get; set; } = new();
        public List<DependencyViewModel> Predecessors { get; set; } = new();
        public List<DependencyViewModel> Successors { get; set; } = new();
        public List<CustomFieldValueViewModel> CustomFields { get; set; } = new();

        // Comments
        public IReadOnlyList<Comment> Comments { get; set; } = Array.Empty<Comment>();
        public string CurrentUserId { get; set; } = string.Empty;
        public bool CanComment { get; set; }

        // Attachments
        public IReadOnlyList<Attachment> Attachments { get; set; }
            = Array.Empty<Attachment>();

        public bool CanUploadAttachment { get; set; }

        // Permission flags: the view hides what the user is not allowed to do
        public bool CanEdit { get; set; }
        public bool CanCreate { get; set; }
        public bool CanMove { get; set; }
        public bool CanArchive { get; set; }
    }
}
