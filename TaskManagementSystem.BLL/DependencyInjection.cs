
using Microsoft.Extensions.DependencyInjection;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.BLL.Service;
using TaskManagementSystem.BLL.Services;

namespace TaskManagementSystem.BLL;

public static class DependencyInjection
{
    // Program.cs: builder.Services.AddBusinessServices();
    public static IServiceCollection AddBusinessServices(
        this IServiceCollection services)
    {
        // Workspace, Teams and Admin Services
        services.AddScoped<IPermissionChecker, PermissionChecker>();
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IInvitationService, InvitationService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<ISystemSettingService, SystemSettingService>();
        services.AddScoped<IRoleAdminService, RoleAdminService>();

        // Boards and Tasks
        services.AddScoped<IBoardService, BoardService>();
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<ITaskDependencyService, TaskDependencyService>();
        services.AddScoped<IBoardColumnService, BoardColumnService>();
        services.AddScoped<ISwimlaneService, SwimlaneService>();
        services.AddScoped<ICustomFieldService, CustomFieldService>();
        services.AddScoped<ILabelService, LabelService>();
        services.AddScoped<ITaskTemplateService, TaskTemplateService>();

        // Project picker, filters, automation and dashboard
        services.AddScoped<IProjectPickerService, ProjectPickerService>();
        services.AddScoped<ISavedFilterService, SavedFilterService>();
        services.AddScoped<IGlobalSearchService, GlobalSearchService>();
        services.AddScoped<IWebhookService, WebhookService>();
        services.AddScoped<IAutomationRuleService, AutomationRuleService>();
        services.AddScoped<IDashboardWidgetService, DashboardWidgetService>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IProjectTeamService, ProjectTeamService>();


        // Collaboration and Notifications
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ICommentMentionService, CommentMentionService>();
        services.AddScoped<IAttachmentService, AttachmentService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationChannelService, NotificationChannelService>();
        services.AddScoped<INotificationPreferenceService, NotificationPreferenceService>();
        services.AddScoped<IActivityLogEntryService, ActivityLogEntryService>();

        // Planning, time tracking, dashboard, automation and webhooks (Rawan's features)
        services.AddScoped<ITimeTrackingService, TimeTrackingService>();
        services.AddScoped<IMilestoneService, MilestoneService>();
        services.AddScoped<ISprintService, SprintService>();
        services.AddScoped<ISprintMetricsService, SprintMetricsService>();
        services.AddScoped<IGanttService, GanttService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IDashboardWidgetService, DashboardWidgetService>();
        services.AddScoped<ILookupService, LookupService>();
        services.AddScoped<IAutomationRuleService, AutomationRuleService>();
        services.AddScoped<IAutomationEngineService, AutomationEngineService>();
        services.AddScoped<IWebhookService, WebhookService>();
        services.AddScoped<IWebhookDispatchService, WebhookDispatchService>();

        return services;
    }
}
