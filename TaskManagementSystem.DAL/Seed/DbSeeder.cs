using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.DAL.DBContext;
using TaskManagementSystem.Domain.Entities;


namespace TaskManagementSystem.DAL.Seed;

// Safe to run on every startup: it only inserts rows that are missing.
public static class DbSeeder
{
    // HierarchyLevel: a higher number means more authority.
    private static readonly (string Name, int Level, string Description)[] Roles =
    {
        (RoleNames.Owner,  4, "Creates the workspace, manages teams and controls all access."),
        (RoleNames.Admin,  3, "Manages members, roles, projects and settings."),
        (RoleNames.Member, 2, "Works on tasks, comments, uploads files and logs time."),
        (RoleNames.Viewer, 1, "Read-only access to projects, tasks and reports."),
    };

    private static readonly (string Name, string Description)[] Permissions =
    {
        (PermissionNames.WorkspaceManage,   "Edit or delete the workspace and its settings."),
        (PermissionNames.TeamManage,        "Create, edit and delete teams."),
        (PermissionNames.TeamInviteMembers, "Invite members to a team by email."),
        (PermissionNames.MemberManageRoles, "Change the role of a team member or remove a member."),
        (PermissionNames.ProjectView,       "View projects, boards and Gantt charts."),
        (PermissionNames.ProjectCreate,     "Create projects."),
        (PermissionNames.ProjectEdit,       "Edit project details and settings."),
        (PermissionNames.ProjectArchive,    "Archive and restore projects."),
        (PermissionNames.BoardManage,       "Manage boards, columns, WIP limits and swimlanes."),
        (PermissionNames.LabelManage,       "Create, edit and delete labels."),
        (PermissionNames.TaskView,          "View tasks."),
        (PermissionNames.TaskCreate,        "Create tasks."),
        (PermissionNames.TaskEdit,          "Edit task details."),
        (PermissionNames.TaskMove,          "Move tasks between columns."),
        (PermissionNames.TaskAssign,        "Assign tasks to team members."),
        (PermissionNames.TaskDelete,        "Delete or archive tasks."),
        (PermissionNames.CommentCreate,     "Add comments and mention members."),
        (PermissionNames.AttachmentUpload,  "Upload attachments."),
        (PermissionNames.TimeEntryLog,      "Log time spent on tasks."),
        (PermissionNames.ReportView,        "View dashboards and reports."),
        (PermissionNames.ActivityLogView,   "View the activity log."),
        (PermissionNames.AutomationManage,  "Manage automation rules and webhooks."),
    };

    private static readonly string[] MemberPermissions =
    {
        PermissionNames.ProjectView,
        PermissionNames.TaskView,
        PermissionNames.TaskCreate,
        PermissionNames.TaskEdit,
        PermissionNames.TaskMove,
        PermissionNames.CommentCreate,
        PermissionNames.AttachmentUpload,
        PermissionNames.TimeEntryLog,
        PermissionNames.ReportView,
    };

    private static readonly string[] ViewerPermissions =
    {
        PermissionNames.ProjectView,
        PermissionNames.TaskView,
        PermissionNames.ReportView,
    };

    private static readonly (string Name, string Description, string[] Columns)[] Templates =
    {
        ("Basic",  "Simple board with three columns.",
            new[] { "To Do", "In Progress", "Done" }),
        ("Agile",  "Kanban-style flow with a review step.",
            new[] { "To Do", "In Progress", "Review", "Done" }),
        ("Scrum",  "Sprint-based flow with a backlog.",
            new[] { "Backlog", "Sprint Backlog", "In Progress", "Review", "Done" }),
    };

    public static async Task SeedAsync(AppDbContext context)
    {
        await SeedRolesAsync(context);
        await SeedPermissionsAsync(context);
        await SeedRolePermissionsAsync(context);
        await SeedProjectTemplatesAsync(context);
    }

    private static async Task SeedRolesAsync(AppDbContext context)
    {
        var existing = await context.TeamRoles.Select(r => r.Name).ToListAsync();

        foreach (var (name, level, description) in Roles)
        {
            if (existing.Contains(name)) continue;
            context.TeamRoles.Add(new TeamRole
            {
                Name = name,
                HierarchyLevel = level,
                Description = description
            });
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedPermissionsAsync(AppDbContext context)
    {
        var existing = await context.Permissions.Select(p => p.Name).ToListAsync();

        foreach (var (name, description) in Permissions)
        {
            if (existing.Contains(name)) continue;
            context.Permissions.Add(new Permission
            {
                Name = name,
                Description = description
            });
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedRolePermissionsAsync(AppDbContext context)
    {
        var roleIds = await context.TeamRoles.ToDictionaryAsync(r => r.Name, r => r.Id);
        var permissionIds = await context.Permissions.ToDictionaryAsync(p => p.Name, p => p.Id);

        var existing = await context.RolePermissions
            .Select(rp => new { rp.RoleId, rp.PermissionId })
            .ToListAsync();
        var existingPairs = existing.Select(e => (e.RoleId, e.PermissionId)).ToHashSet();

        var allPermissions = Permissions.Select(p => p.Name).ToArray();

        var map = new Dictionary<string, string[]>
        {
            [RoleNames.Owner] = allPermissions.Where(p => p != PermissionNames.WorkspaceManage).ToArray(),
            [RoleNames.Admin]  = allPermissions.Where(p => p != PermissionNames.WorkspaceManage).ToArray(),
            [RoleNames.Member] = MemberPermissions,
            [RoleNames.Viewer] = ViewerPermissions,
        };

        foreach (var (roleName, permissionNames) in map)
        {
            if (!roleIds.TryGetValue(roleName, out var roleId)) continue;

            foreach (var permissionName in permissionNames)
            {
                if (!permissionIds.TryGetValue(permissionName, out var permissionId)) continue;
                if (existingPairs.Contains((roleId, permissionId))) continue;

                context.RolePermissions.Add(new RolePermission
                {
                    RoleId = roleId,
                    PermissionId = permissionId
                });
            }
        }

        await context.SaveChangesAsync();
    }

    private static async Task SeedProjectTemplatesAsync(AppDbContext context)
    {
        foreach (var (name, description, columns) in Templates)
        {
            if (await context.ProjectTemplates.AnyAsync(t => t.Name == name)) continue;

            context.ProjectTemplates.Add(new ProjectTemplate
            {
                Name = name,
                Description = description,
                Columns = columns
                    .Select((columnName, index) => new ProjectTemplateColumn
                    {
                        Name = columnName,
                        Position = index + 1
                    })
                    .ToList()
            });
        }

        await context.SaveChangesAsync();
    }
}
