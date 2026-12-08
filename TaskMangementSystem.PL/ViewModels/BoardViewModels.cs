
using System;
using System.Collections.Generic;

namespace TaskMangementSystem.PL.ViewModels
{
    public class BoardViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int ProjectId { get; set; }

        public string ProjectName { get; set; } = string.Empty;

        public List<SwimlaneViewModel> Swimlanes { get; set; } = new();

        public List<ColumnViewModel> Columns { get; set; } = new();

        // Permission flags: the view hides what the user is not allowed to do
        public bool CanCreate { get; set; }
        public bool CanMove { get; set; }
    }

    public class SwimlaneViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int Position { get; set; }
    }

    public class ColumnViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int Position { get; set; }

        public int? WipLimit { get; set; }

        public bool IsCompletionColumn { get; set; }

        public List<TaskCardViewModel> Tasks { get; set; } = new();
    }

    public class TaskCardViewModel
    {
        public int Id { get; set; }

        public string Key { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Priority { get; set; } = "Medium";

        public DateTime? DueDate { get; set; }

        public int? SwimlaneId { get; set; }

        public string? SwimlaneName { get; set; }

        public List<string> Labels { get; set; } = new();

        public List<string> AssigneeInitials { get; set; } = new();

        public int ChecklistTotal { get; set; }

        public int ChecklistDone { get; set; }
    }
}

