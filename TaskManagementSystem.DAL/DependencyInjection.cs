using Microsoft.Extensions.DependencyInjection;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;

namespace TaskManagementSystem.DAL;

public static class DependencyInjection
{
    // Program.cs: builder.Services.AddDataAccessRepositories();
    public static IServiceCollection AddDataAccessRepositories(this IServiceCollection services)
    {
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ITeamRoleRepository, TeamRoleRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();
        services.AddScoped<IWorkspaceRepository, WorkspaceRepository>();
        services.AddScoped<ITeamRepository, TeamRepository>();
        services.AddScoped<ITeamMembershipRepository, TeamMembershipRepository>();
        services.AddScoped<IInvitationRepository, InvitationRepository>();
        services.AddScoped<IProjectTemplateRepository, ProjectTemplateRepository>();
        services.AddScoped<IProjectTemplateColumnRepository, ProjectTemplateColumnRepository>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<ITeamProjectRepository, TeamProjectRepository>();
        services.AddScoped<IBoardRepository, BoardRepository>();
        services.AddScoped<IBoardColumnRepository, BoardColumnRepository>();
        services.AddScoped<ISwimlaneRepository, SwimlaneRepository>();
        services.AddScoped<ISprintRepository, SprintRepository>();
        services.AddScoped<IMilestoneRepository, MilestoneRepository>();
        services.AddScoped<ILabelRepository, LabelRepository>();
        services.AddScoped<ICustomFieldRepository, CustomFieldRepository>();
        services.AddScoped<IApplicationUserRepository, ApplicationUserRepository>();

<<<<<<< HEAD
        // Tasks
        services.AddScoped<ITaskItemRepository, TaskItemRepository>();
        services.AddScoped<ITaskDependencyRepository, TaskDependencyRepository>();
        services.AddScoped<ITaskAssigneeRepository, TaskAssigneeRepository>();
        services.AddScoped<ITaskLabelRepository, TaskLabelRepository>();
        services.AddScoped<ITaskCustomFieldValueRepository, TaskCustomFieldValueRepository>();
        services.AddScoped<IChecklistItemRepository, ChecklistItemRepository>();
        services.AddScoped<ITaskTemplateRepository, TaskTemplateRepository>();
        services.AddScoped<ITaskTemplateChecklistItemRepository, TaskTemplateChecklistItemRepository>();
        services.AddScoped<ICustomFieldAllowedValueRepository, CustomFieldAllowedValueRepository>();
=======
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<ICommentMentionRepository, CommentMentionRepository>();
        services.AddScoped<IAttachmentRepository, AttachmentRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationChannelRepository, NotificationChannelRepository>();
        services.AddScoped<INotificationPreferenceRepository, NotificationPreferenceRepository>();
        services.AddScoped<IActivityLogEntryRepository, ActivityLogEntryRepository>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();

>>>>>>> b545495 (Add collaboration and notification services)

        return services;
    }
}