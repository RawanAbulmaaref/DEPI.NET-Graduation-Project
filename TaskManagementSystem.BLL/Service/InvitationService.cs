using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class InvitationService : IInvitationService
{
    private const int WorkspaceOwnerLevel = 100;
    private const int ExpiryDays = 7;

    private const string Pending = "Pending";
    private const string Accepted = "Accepted";
    private const string Declined = "Declined";
    private const string Revoked = "Revoked";
    private const string Expired = "Expired";

    private readonly IInvitationRepository _invitations;
    private readonly ITeamRepository _teams;
    private readonly ITeamMembershipRepository _memberships;
    private readonly ITeamRoleRepository _roles;
    private readonly IApplicationUserRepository _users;
    private readonly IEmailService _email;
    private readonly IUnitOfWork _uow;

    public InvitationService(IInvitationRepository invitations,
                             ITeamRepository teams,
                             ITeamMembershipRepository memberships,
                             ITeamRoleRepository roles,
                             IApplicationUserRepository users,
                             IEmailService email,
                             IUnitOfWork uow)
    {
        _invitations = invitations;
        _teams = teams;
        _memberships = memberships;
        _roles = roles;
        _users = users;
        _email = email;
        _uow = uow;
    }

    public async Task<ServiceResult<int>> SendAsync(string actorId, SendInvitationDto dto, Func<string> linkFactory)
    {
        var email = (dto.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (!IsValidEmail(email))
            return ServiceResult<int>.Fail("Enter a valid email address.", "Email");

        var team = await _uow.Repository<Team>().Query(asNoTracking: true)
            .Include(t => t.Workspace)
            .FirstOrDefaultAsync(t => t.Id == dto.TeamId);
        if (team == null)
            return ServiceResult<int>.Fail("Team not found.");

        var role = await _roles.GetByIdAsync(dto.RoleId);
        if (role == null)
            return ServiceResult<int>.Fail("Choose a role.", "RoleId");

        // You can't invite someone with a role stronger than your own
        var actorLevel = await GetActorLevelAsync(team, actorId);
        if (actorLevel < role.HierarchyLevel)
            return ServiceResult<int>.Fail("You can't invite someone with a role higher than your own.", "RoleId");

        var existingUser = await _users.GetByEmailAsync(email);
        if (existingUser != null && await _memberships.IsMemberAsync(team.Id, existingUser.Id))
            return ServiceResult<int>.Fail("This person is already a member of the team.", "Email");

        if (await _invitations.HasPendingInvitationAsync(team.Id, email))
            return ServiceResult<int>.Fail("There is already a pending invitation for this email.", "Email");

        var invitation = new Invitation
        {
            TeamId = team.Id,
            RoleId = role.Id,
            SentById = actorId,
            InviteeEmail = email,
            SentAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(ExpiryDays),
            Status = Pending
        };

        await _invitations.AddAsync(invitation);
        await _uow.SaveChangesAsync();

        // The invitation is saved even if the email provider has a problem; it can be revoked and re-sent
        try
        {
            await _email.SendAsync(
                email,
                $"You're invited to join {team.Name} on TaskFlow",
                $"You have been invited to join the team \"{team.Name}\" in the workspace \"{team.Workspace.Name}\" as {role.Name}.\n\n" +
                $"Open this link to accept (you need to sign in or create an account with this email):\n{linkFactory()}\n\n" +
                $"The invitation expires in {ExpiryDays} days.");
        }
        catch
        {
            // Intentionally ignored: see comment above
        }

        return ServiceResult<int>.Ok(invitation.Id);
    }

    public async Task<IReadOnlyList<InvitationDto>> GetPendingForTeamAsync(int teamId)
    {
        var now = DateTime.UtcNow;

        return await _uow.Repository<Invitation>().Query(asNoTracking: true)
            .Where(i => i.TeamId == teamId && i.Status == Pending && i.ExpiresAt > now)
            .OrderByDescending(i => i.SentAt)
            .Select(i => new InvitationDto
            {
                Id = i.Id,
                TeamId = i.TeamId,
                TeamName = i.Team.Name,
                WorkspaceName = i.Team.Workspace.Name,
                Email = i.InviteeEmail,
                RoleName = i.Role.Name,
                SentByName = (i.SentBy.FirstName + " " + i.SentBy.LastName).Trim(),
                SentAt = i.SentAt,
                ExpiresAt = i.ExpiresAt,
                Status = i.Status
            })
            .ToListAsync();
    }

    public async Task<ServiceResult> RevokeAsync(int teamId, int invitationId, string actorId)
    {
        var invitation = await _invitations.GetByIdAsync(invitationId);

        // The teamId check stops someone from revoking an invitation that belongs to another team
        if (invitation == null || invitation.TeamId != teamId)
            return ServiceResult.Fail("Invitation not found.");
        if (invitation.Status != Pending)
            return ServiceResult.Fail("This invitation is no longer pending.");

        invitation.Status = Revoked;
        _invitations.Update(invitation);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<IReadOnlyList<InvitationDto>> GetMineAsync(string email)
    {
        var normalized = (email ?? string.Empty).Trim().ToLowerInvariant();
        var now = DateTime.UtcNow;

        return await _uow.Repository<Invitation>().Query(asNoTracking: true)
            .Where(i => i.InviteeEmail == normalized && i.Status == Pending && i.ExpiresAt > now)
            .OrderByDescending(i => i.SentAt)
            .Select(i => new InvitationDto
            {
                Id = i.Id,
                TeamId = i.TeamId,
                TeamName = i.Team.Name,
                WorkspaceName = i.Team.Workspace.Name,
                Email = i.InviteeEmail,
                RoleName = i.Role.Name,
                SentByName = (i.SentBy.FirstName + " " + i.SentBy.LastName).Trim(),
                SentAt = i.SentAt,
                ExpiresAt = i.ExpiresAt,
                Status = i.Status
            })
            .ToListAsync();
    }

    public async Task<ServiceResult<AcceptedInvitationDto>> AcceptAsync(int invitationId, string userId, string userEmail)
    {
        var invitation = await _invitations.GetWithDetailsAsync(invitationId);
        var check = Validate(invitation, userEmail);
        if (check != null) return ServiceResult<AcceptedInvitationDto>.Fail(check);

        if (invitation!.ExpiresAt <= DateTime.UtcNow)
        {
            invitation.Status = Expired;
            _invitations.Update(invitation);
            await _uow.SaveChangesAsync();
            return ServiceResult<AcceptedInvitationDto>.Fail("This invitation has expired. Ask for a new one.");
        }

        if (!await _memberships.IsMemberAsync(invitation.TeamId, userId))
        {
            await _memberships.AddAsync(new TeamMembership
            {
                TeamId = invitation.TeamId,
                UserId = userId,
                RoleId = invitation.RoleId,
                Status = "Active"
            });
        }

        invitation.Status = Accepted;
        _invitations.Update(invitation);
        await _uow.SaveChangesAsync();

        return ServiceResult<AcceptedInvitationDto>.Ok(new AcceptedInvitationDto
        {
            TeamId = invitation.TeamId,
            WorkspaceId = invitation.Team.WorkspaceId
        });
    }

    public async Task<ServiceResult> DeclineAsync(int invitationId, string userEmail)
    {
        var invitation = await _invitations.GetByIdAsync(invitationId);
        var check = Validate(invitation, userEmail);
        if (check != null) return ServiceResult.Fail(check);

        invitation!.Status = Declined;
        _invitations.Update(invitation);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------------------------------------------------------------- helpers

    // Returns an error message, or null when the invitation can be used by this person
    private static string? Validate(Invitation? invitation, string userEmail)
    {
        if (invitation == null) return "Invitation not found.";

        // Only the person the invitation was sent to can use it
        if (!string.Equals(invitation.InviteeEmail, (userEmail ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
            return "Invitation not found.";

        if (invitation.Status != Pending) return "This invitation is no longer pending.";
        return null;
    }

    private async Task<int> GetActorLevelAsync(Team team, string actorId)
    {
        if (team.Workspace.OwnerId == actorId) return WorkspaceOwnerLevel;

        var membership = await _memberships.GetByTeamAndUserAsync(team.Id, actorId);
        return membership != null && membership.Status == "Active" ? membership.Role.HierarchyLevel : 0;
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256) return false;
        try { return new MailAddress(email).Address == email; }
        catch { return false; }
    }
}
