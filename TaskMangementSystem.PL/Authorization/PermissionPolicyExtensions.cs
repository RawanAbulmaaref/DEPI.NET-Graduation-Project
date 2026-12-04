using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using TaskManagementSystem.DAL.Seed;

namespace TaskMangementSystem.PL.Authorization
{
    public static class PermissionPolicyExtensions
    {
        // Program.cs: builder.Services.AddPermissionPolicies();
        public static IServiceCollection AddPermissionPolicies(this IServiceCollection services)
        {
            services.AddScoped<IAuthorizationHandler, PermissionHandler>();

            services.AddAuthorization(options =>
            {
                var names = typeof(PermissionNames)
                    .GetFields(BindingFlags.Public | BindingFlags.Static)
                    .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                    .Select(f => (string)f.GetRawConstantValue()!);

                foreach (var name in names)
                    options.AddPolicy(name, policy => policy.AddRequirements(new PermissionRequirement(name)));
            });

            return services;
        }
    }
}