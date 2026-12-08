using TodoApi.DTOs;

namespace TodoApi.Services.Auth;

public sealed record CreateInvitationResult(InvitationCreatedResponse? Invitation, string? Error = null);

public enum AcceptInvitationStatus
{
    Accepted,
    Invalid
}

public sealed record AcceptInvitationResult(AcceptInvitationStatus Status, string? Error = null);

public interface IInvitationService
{
    Task<CreateInvitationResult> CreateAsync(int adminUserId, CreateInvitationRequest request);
    Task<IReadOnlyList<InvitationResponse>> GetRecentAsync();
    Task<bool> RevokeAsync(int invitationId);
    Task<AcceptInvitationResult> AcceptAsync(AcceptInvitationRequest request);
}
