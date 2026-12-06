using Microsoft.AspNetCore.Authorization;

namespace TaskMangementSystem.PL.Authorization
{
    public class PermissionRequirement : IAuthorizationRequirement
    {
        public string Permission { get; }

        public PermissionRequirement(string permission) => Permission = permission;
    }
}