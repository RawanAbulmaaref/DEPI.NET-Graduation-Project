using Microsoft.Extensions.DependencyInjection;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.BLL.Service;

namespace TaskManagementSystem.BLL;

public static class DependencyInjection
{
    // Program.cs: builder.Services.AddBusinessServices();
    // Every team member adds ONE line here for each service he builds.
    public static IServiceCollection AddBusinessServices(this IServiceCollection services)
    {
        services.AddScoped<IPermissionChecker, PermissionChecker>();
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IInvitationService, InvitationService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<ISystemSettingService, SystemSettingService>();
        services.AddScoped<IRoleAdminService, RoleAdminService>();
        return services;
    }
}