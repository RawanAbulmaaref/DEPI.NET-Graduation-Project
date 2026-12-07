using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Seed;

// Adds one worked example of every screen so a fresh database is not empty.
// Safe to run on every startup: it does nothing once the demo workspace exists.
public static class DemoDataSeeder
{
    private const string DemoWorkspaceName = "TaskFlow Demo";

    // Startup path: gives the demo workspace to the first account that exists.
    public static async Task SeedAsync(AppDbContext context)
    {
        var firstUser = await context.Users.OrderBy(u => u.RegisteredAt).FirstOrDefaultAsync();
        if (firstUser == null)
            return;

        await SeedAsync(context, firstUser.Id);
    }

    // Sign-up path: gives one account its own copy of the demo workspace, so a new
    // account lands on screens that already have data. Safe to call on every sign-up.
    public static async Task SeedAsync(AppDbContext context, string ownerUserId)
    {
        if (await context.Workspaces.AnyAsync(w => w.OwnerId == ownerUserId && w.Name == DemoWorkspaceName))
            return;

        var owner = await context.Users.FirstOrDefaultAsync(u => u.Id == ownerUserId);
        if (owner == null)
            return;

        var ownerRole = await context.TeamRoles.FirstOrDefaultAsync(r => r.Name == RoleNames.Owner);
        if (ownerRole == null)
            return;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var workspace = new Workspace
        {
            OwnerId = owner.Id,
            Name = DemoWorkspaceName,
            Description = "Sample workspace created by the seeder so every screen has data.",
        };

        var team = new Team
        {
            Workspace = workspace,
            Name = "Product Team",
            Description = "The team that builds TaskFlow itself.",
        };

        var membership = new TeamMembership
        {
            Team = team,
            UserId = owner.Id,
            RoleId = ownerRole.Id,
            Status = "Active",
        };

        var project = new Project
        {
            Workspace = workspace,
            CreatedById = owner.Id,
            Name = "TaskFlow Website",
            Description = "Marketing site and onboarding flow.",
            PlannedStartDate = today.AddDays(-30),
            PlannedEndDate = today.AddDays(30),
        };

        var teamProject = new TeamProject { Team = team, Project = project };

        var board = new Board { Project = project, Name = "Main board", DisplayOrder = 0 };

        var backlog = new BoardColumn { Board = board, Name = "Backlog", Position = 1 };
        var inProgress = new BoardColumn { Board = board, Name = "In progress", Position = 2, WipLimit = 4 };
        var review = new BoardColumn { Board = board, Name = "Review", Position = 3 };
        var done = new BoardColumn { Board = board, Name = "Done", Position = 4, IsCompletionColumn = true };

        var labelDesign = new Label { Project = project, Name = "Design", Color = "#5b4bff" };
        var labelBug = new Label { Project = project, Name = "Bug", Color = "#ff5d6c" };
        var labelApi = new Label { Project = project, Name = "API", Color = "#12b886" };

        var sprint = new Sprint
        {
            Project = project,
            Name = "Sprint 1",
            StartDate = today.AddDays(-7),
            EndDate = today.AddDays(7),
            Goal = "Ship the landing page and the sign-up flow.",
        };

        var milestone1 = new Milestone
        {
            Project = project,
            Name = "Design handoff",
            MilestoneDate = today.AddDays(-3),
            Description = "Figma file signed off by the team.",
            Status = "Completed",
        };

        var milestone2 = new Milestone
        {
            Project = project,
            Name = "Public launch",
            MilestoneDate = today.AddDays(14),
            Description = "Site live with the pricing page.",
            Status = "Pending",
        };

        var webhook = new Webhook
        {
            Project = project,
            Name = "Build notifications",
            TargetUrl = "https://example.com/hooks/taskflow",
            IsActive = true,
        };

        webhook.WebhookEvents = new List<WebhookEvent>
        {
            new() { EventName = "task.created" },
            new() { EventName = "task.completed" },
        };

        var rule = new AutomationRule
        {
            Project = project,
            Name = "Tell the team when a task moves",
            TriggerType = "TaskStatusChanged",
            ActionType = "Notify",
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow,
        };

        var tasks = new[]
        {
            NewTask("Landing page hero", backlog, owner.Id, "High", 6, today.AddDays(-2), today.AddDays(4)),
            NewTask("Pricing table", backlog, owner.Id, "Medium", 4, today.AddDays(-1), today.AddDays(6)),
            NewTask("Sign-up form", inProgress, owner.Id, "High", 8, today.AddDays(-4), today.AddDays(2)),
            NewTask("Email verification", inProgress, owner.Id, "Medium", 5, today.AddDays(-3), today.AddDays(3)),
            NewTask("Password reset", review, owner.Id, "Low", 3, today.AddDays(-6), today.AddDays(-1)),
            NewTask("Fix broken footer link", review, owner.Id, "Critical", 1, today.AddDays(-8), today.AddDays(-2)),
            NewTask("Project settings page", done, owner.Id, "Medium", 6, today.AddDays(-12), today.AddDays(-5)),
            NewTask("Workspace switcher", done, owner.Id, "Low", 4, today.AddDays(-14), today.AddDays(-7)),
        };

        foreach (var task in tasks)
        {
            task.Sprint = sprint;
            task.Assignees.Add(new TaskAssignee { UserId = owner.Id });
        }

        tasks[0].Labels.Add(new TaskLabel { Label = labelDesign });
        tasks[2].Labels.Add(new TaskLabel { Label = labelApi });
        tasks[3].Labels.Add(new TaskLabel { Label = labelApi });
        tasks[5].Labels.Add(new TaskLabel { Label = labelBug });

        tasks[2].Milestone = milestone2;
        tasks[0].Milestone = milestone1;

        tasks[0].ChecklistItems.Add(new ChecklistItem { Title = "Copy approved", IsCompleted = true, Position = 1, CompletedAt = DateTime.UtcNow.AddDays(-1) });
        tasks[0].ChecklistItems.Add(new ChecklistItem { Title = "Images exported", IsCompleted = false, Position = 2 });
        tasks[2].ChecklistItems.Add(new ChecklistItem { Title = "Validation rules", IsCompleted = true, Position = 1, CompletedAt = DateTime.UtcNow.AddDays(-2) });
        tasks[2].ChecklistItems.Add(new ChecklistItem { Title = "Error states", IsCompleted = false, Position = 2 });

        tasks[1].Predecessors.Add(new TaskDependency { PredecessorTask = tasks[0], DependencyType = "FinishToStart" });

        var entries = new[]
        {
            NewEntry(tasks[0], owner.Id, today.AddDays(-3), 90, "Hero layout and spacing."),
            NewEntry(tasks[2], owner.Id, today.AddDays(-2), 150, "Form validation."),
            NewEntry(tasks[2], owner.Id, today.AddDays(-1), 75, "Wired the API call."),
            NewEntry(tasks[3], owner.Id, today.AddDays(-1), 45, "Verification email copy."),
            NewEntry(tasks[6], owner.Id, today.AddDays(-5), 120, "Settings page tabs."),
        };

        var widgets = new[]
        {
            "ProjectProgress", "MyTasks", "TeamWorkload", "TasksByStatus",
            "OverdueTasks", "TimeTracked", "Velocity",
        }.Select((type, index) => new DashboardWidget
        {
            UserId = owner.Id,
            WidgetType = type,
            DisplayPosition = index,
            IsVisible = true,
        }).ToList();

        context.Workspaces.Add(workspace);
        context.Teams.Add(team);
        context.TeamMemberships.Add(membership);
        context.Projects.Add(project);
        context.TeamProjects.Add(teamProject);
        context.Boards.Add(board);
        context.BoardColumns.AddRange(backlog, inProgress, review, done);
        context.Labels.AddRange(labelDesign, labelBug, labelApi);
        context.Sprints.Add(sprint);
        context.Milestones.AddRange(milestone1, milestone2);
        context.Webhooks.Add(webhook);
        context.AutomationRules.Add(rule);
        context.Tasks.AddRange(tasks);
        context.TimeEntries.AddRange(entries);
        context.DashboardWidgets.AddRange(widgets);

        await context.SaveChangesAsync();
    }

    private static TaskItem NewTask(
        string title,
        BoardColumn column,
        string ownerId,
        string priority,
        double estimatedHours,
        DateOnly start,
        DateOnly due)
    {
        var task = new TaskItem
        {
            Title = title,
            Column = column,
            CreatedById = ownerId,
            Priority = priority,
            EstimatedHours = estimatedHours,
            StartDate = start.ToDateTime(TimeOnly.MinValue),
            DueDate = due.ToDateTime(new TimeOnly(17, 0)),
            BoardPosition = 0,
            CreatedAt = start.ToDateTime(TimeOnly.MinValue),
        };

        if (column.IsCompletionColumn)
            task.CompletedAt = due.ToDateTime(new TimeOnly(15, 0));

        return task;
    }

    private static TimeEntry NewEntry(TaskItem task, string userId, DateOnly day, int minutes, string note)
    {
        var started = day.ToDateTime(new TimeOnly(9, 30));

        return new TimeEntry
        {
            Task = task,
            UserId = userId,
            StartedAt = started,
            EndedAt = started.AddMinutes(minutes),
            DurationMinutes = minutes,
            EntryMethod = "Manual",
            WorkNote = note,
        };
    }
}
