
using System;
using System.Collections.Generic;
using System.Linq;
using TaskManagementSystem.Domain.Entities;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Mappers
{
    public static class TaskViewModelMapper
    {
        // ---------- Display helpers ----------

        public static string ProjectPrefix(string projectName)
        {
            var letters = string.Concat(
                projectName
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Take(2)
                    .Select(w => char.ToUpper(w[0])));

            return letters.Length == 0 ? "TF" : letters;
        }

        public static string TaskKey(string projectName, int taskId)
            => $"{ProjectPrefix(projectName)}-{taskId}";

        public static string DisplayName(ApplicationUser user)
        {
            var name = $"{user.FirstName} {user.LastName}".Trim();

            return name.Length > 0
                ? name
                : (user.Email ?? user.Id);
        }

        public static string Initials(ApplicationUser user)
        {
            return string.Concat(
                DisplayName(user)
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Take(2)
                    .Select(w => char.ToUpper(w[0])));
        }

        // ---------- Board ----------

        public static BoardViewModel ToBoardViewModel(
            Board board,
            Project project,
            IReadOnlyList<TaskItem> tasks)
        {
            return new BoardViewModel
            {
                Id = board.Id,
                Name = board.Name,
                ProjectId = project.Id,
                ProjectName = project.Name,

                Swimlanes = board.Swimlanes
                    .OrderBy(s => s.Position)
                    .Select(s => new SwimlaneViewModel
                    {
                        Id = s.Id,
                        Name = s.Name,
                        Position = s.Position
                    })
                    .ToList(),

                Columns = board.Columns
                    .OrderBy(c => c.Position)
                    .Select(c => new ColumnViewModel
                    {
                        Id = c.Id,
                        Name = c.Name,
                        Position = c.Position,
                        WipLimit = c.WipLimit,
                        IsCompletionColumn = c.IsCompletionColumn,

                        Tasks = tasks
                            .Where(t => t.ColumnId == c.Id)
                            .OrderBy(t => t.BoardPosition)
                            .Select(t => new TaskCardViewModel
                            {
                                Id = t.Id,
                                Key = TaskKey(project.Name, t.Id),
                                Title = t.Title,
                                Priority = t.Priority,
                                DueDate = t.DueDate,

                                SwimlaneId = t.SwimlaneId,
                                SwimlaneName = t.Swimlane?.Name,

                                Labels = t.Labels
                                    .Select(l => l.Label.Name)
                                    .ToList(),

                                AssigneeInitials = t.Assignees
                                    .Select(a => Initials(a.User))
                                    .ToList(),

                                ChecklistTotal = t.ChecklistItems.Count,
                                ChecklistDone = t.ChecklistItems
                                    .Count(i => i.IsCompleted)
                            })
                            .ToList()
                    })
                    .ToList()
            };
        }

        // ---------- Task form options ----------

        public static TaskFormOptionsViewModel ToFormOptions(
            Board board,
            Project project,
            IReadOnlyList<Label> labels,
            IReadOnlyList<ApplicationUser> users,
            IReadOnlyList<Sprint> sprints,
            IReadOnlyList<Milestone> milestones)
        {
            return new TaskFormOptionsViewModel
            {
                BoardId = board.Id,
                BoardName = board.Name,
                ProjectId = project.Id,
                ProjectName = project.Name,

                Columns = board.Columns
                    .OrderBy(c => c.Position)
                    .Select(c => new OptionItemViewModel
                    {
                        Value = c.Id.ToString(),
                        Text = c.Name
                    })
                    .ToList(),

                Swimlanes = board.Swimlanes
                    .OrderBy(s => s.Position)
                    .Select(s => new OptionItemViewModel
                    {
                        Value = s.Id.ToString(),
                        Text = s.Name
                    })
                    .ToList(),

                Labels = labels
                    .Select(l => new OptionItemViewModel
                    {
                        Value = l.Id.ToString(),
                        Text = l.Name,
                        Extra = l.Color
                    })
                    .ToList(),

                Users = users
                    .Select(u => new OptionItemViewModel
                    {
                        Value = u.Id,
                        Text = DisplayName(u)
                    })
                    .ToList(),

                Sprints = sprints
                    .Select(s => new OptionItemViewModel
                    {
                        Value = s.Id.ToString(),
                        Text = s.Name
                    })
                    .ToList(),

                Milestones = milestones
                    .Select(m => new OptionItemViewModel
                    {
                        Value = m.Id.ToString(),
                        Text = m.Name
                    })
                    .ToList()
            };
        }

        // ---------- Task input ----------

        public static TaskInputViewModel ToInput(TaskItem task)
        {
            return new TaskInputViewModel
            {
                Id = task.Id,
                ColumnId = task.ColumnId,
                SwimlaneId = task.SwimlaneId,
                Title = task.Title,
                Description = task.Description,
                Priority = task.Priority,
                StartDate = task.StartDate,
                DueDate = task.DueDate,
                EstimatedHours = task.EstimatedHours,
                SprintId = task.SprintId,
                MilestoneId = task.MilestoneId,

                AssigneeIds = task.Assignees
                    .Select(a => a.UserId)
                    .ToList(),

                LabelIds = task.Labels
                    .Select(l => l.LabelId)
                    .ToList(),

                RowVersion = Convert.ToBase64String(task.RowVersion)
            };
        }

        public static TaskItem ToDraft(TaskInputViewModel input)
        {
            return new TaskItem
            {
                Id = input.Id ?? 0,
                ColumnId = input.ColumnId,
                SwimlaneId = input.SwimlaneId,
                Title = input.Title,
                Description = input.Description,
                Priority = input.Priority,
                StartDate = input.StartDate,
                DueDate = input.DueDate,
                EstimatedHours = input.EstimatedHours,
                SprintId = input.SprintId,
                MilestoneId = input.MilestoneId
            };
        }

        // ---------- Move targets ----------

        public static List<OptionItemViewModel> ToMoveTargets(
            IReadOnlyList<(Project Project, Board Board, BoardColumn Column)> targets)
        {
            return targets
                .Select(t => new OptionItemViewModel
                {
                    Value = t.Column.Id.ToString(),
                    Text = $"{t.Project.Name} / {t.Board.Name} / {t.Column.Name}"
                })
                .ToList();
        }

        // ---------- Task details ----------

        public static TaskDetailsViewModel ToDetailsViewModel(
            TaskItem task,
            IReadOnlyList<TaskDependency> predecessors,
            IReadOnlyList<TaskDependency> successors,
            IReadOnlyList<CustomField> fields,
            IReadOnlyList<CustomFieldAllowedValue> allowedValues)
        {
            var project = task.Column.Board.Project;

            return new TaskDetailsViewModel
            {
                Id = task.Id,
                Key = TaskKey(project.Name, task.Id),
                Title = task.Title,
                Description = task.Description,
                Priority = task.Priority,
                ColumnId = task.ColumnId,
                ColumnName = task.Column.Name,
                BoardId = task.Column.BoardId,
                ProjectId = project.Id,
                ProjectName = project.Name,

                SprintName = task.Sprint?.Name,
                MilestoneName = task.Milestone?.Name,

                StartDate = task.StartDate,
                DueDate = task.DueDate,
                EstimatedHours = task.EstimatedHours,

                CreatedBy = DisplayName(task.CreatedBy),
                CreatedAt = task.CreatedAt,
                LastModifiedAt = task.LastModifiedAt,
                CompletedAt = task.CompletedAt,

                Assignees = task.Assignees
                    .Select(a => DisplayName(a.User))
                    .ToList(),

                Labels = task.Labels
                    .Select(l => l.Label.Name)
                    .ToList(),

                Checklist = task.ChecklistItems
                    .OrderBy(i => i.Position)
                    .Select(i => new ChecklistItemViewModel
                    {
                        Id = i.Id,
                        Title = i.Title,
                        IsCompleted = i.IsCompleted
                    })
                    .ToList(),

                Predecessors = predecessors
                    .Select(d => new DependencyViewModel
                    {
                        TaskId = d.PredecessorTaskId,
                        Key = TaskKey(project.Name, d.PredecessorTaskId),
                        Title = d.PredecessorTask.Title,
                        DependencyType = d.DependencyType,
                        LagMinutes = d.LagMinutes
                    })
                    .ToList(),

                Successors = successors
                    .Select(d => new DependencyViewModel
                    {
                        TaskId = d.SuccessorTaskId,
                        Key = TaskKey(project.Name, d.SuccessorTaskId),
                        Title = d.SuccessorTask.Title,
                        DependencyType = d.DependencyType,
                        LagMinutes = d.LagMinutes
                    })
                    .ToList(),

                CustomFields = fields
                    .Select(f => new CustomFieldValueViewModel
                    {
                        CustomFieldId = f.Id,
                        Name = f.Name,
                        DataType = f.DataType,

                        Value = task.CustomFieldValues
                            .FirstOrDefault(v => v.CustomFieldId == f.Id)?.Value,

                        AllowedValues = allowedValues
                            .Where(a => a.CustomFieldId == f.Id)
                            .Select(a => a.Value)
                            .ToList()
                    })
                    .ToList()
            };
        }
    }
}
