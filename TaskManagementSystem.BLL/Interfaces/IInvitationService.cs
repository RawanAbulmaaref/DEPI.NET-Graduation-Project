using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IInvitationService
{
    // linkFactory builds the link that goes in the email (the PL knows the URLs, the BLL does not)
    Task<ServiceResult<int>> SendAsync(string actorId, SendInvitationDto dto, Func<string> linkFactory);

    Task<IReadOnlyList<InvitationDto>> GetPendingForTeamAsync(int teamId);
    Task<ServiceResult> RevokeAsync(int teamId, int invitationId, string actorId);

    // Invitations sent to the signed-in user's email
    Task<IReadOnlyList<InvitationDto>> GetMineAsync(string email);
    Task<ServiceResult<AcceptedInvitationDto>> AcceptAsync(int invitationId, string userId, string userEmail);
    Task<ServiceResult> DeclineAsync(int invitationId, string userEmail);
}
