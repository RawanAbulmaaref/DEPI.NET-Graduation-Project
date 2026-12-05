using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class AdminService : IAdminService
{
    private const string Active = "Active";
    private const string Deactivated = "Deactivated";

    private readonly IApplicationUserRepository _users;
    private readonly IUnitOfWork _uow;

    public AdminService(IApplicationUserRepository users, IUnitOfWork uow)
    {
        _users = users;
        _uow = uow;
    }

    public async Task<AdminOverviewDto> GetOverviewAsync()
    {
        var users = _users.Query(asNoTracking: true);

        return new AdminOverviewDto
        {
            UserCount = await users.CountAsync(),
            ActiveUserCount = await users.CountAsync(u => u.AccountStatus == Active),
            WorkspaceCount = await _uow.Repository<Workspace>().Query(asNoTracking: true).CountAsync(),
            TeamCount = await _uow.Repository<Team>().Query(asNoTracking: true).CountAsync(),
            ProjectCount = await _uow.Repository<Project>().Query(asNoTracking: true).CountAsync(),
            RecentUsers = (await users.OrderByDescending(u => u.RegisteredAt).Take(5).ToListAsync())
                .Select(ToDto).ToList()
        };
    }

    public async Task<PagedResult<AdminUserDto>> GetUsersAsync(string? search, int page, int pageSize = 20)
    {
        if (page < 1) page = 1;

        var query = _users.Query(asNoTracking: true);

        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term))
            query = query.Where(u => (u.Email != null && u.Email.Contains(term))
                                     || u.FirstName.Contains(term)
                                     || u.LastName.Contains(term));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(u => u.FirstName).ThenBy(u => u.Email)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<AdminUserDto>
        {
            Items = items.Select(ToDto).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<ServiceResult> SetUserActiveAsync(string userId, string actorId, bool active)
    {
        if (userId == actorId)
            return ServiceResult.Fail("You can't deactivate your own account.");

        var user = await _users.GetByIdAsync(userId);
        if (user == null) return ServiceResult.Fail("User not found.");

        user.AccountStatus = active ? Active : Deactivated;

        // Changing the security stamp makes the user's current sign-in invalid at the next check
        if (!active) user.SecurityStamp = Guid.NewGuid().ToString();

        _users.Update(user);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private static AdminUserDto ToDto(ApplicationUser u)
    {
        var name = $"{u.FirstName} {u.LastName}".Trim();
        return new AdminUserDto
        {
            Id = u.Id,
            FullName = string.IsNullOrEmpty(name) ? (u.Email ?? "User") : name,
            Email = u.Email ?? string.Empty,
            AccountStatus = u.AccountStatus,
            RegisteredAt = u.RegisteredAt
        };
    }
}
