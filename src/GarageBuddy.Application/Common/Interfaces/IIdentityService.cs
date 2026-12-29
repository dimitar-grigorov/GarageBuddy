namespace GarageBuddy.Application.Common.Interfaces;

/// <summary>What the services may ask about the accounts, which are kept outside this project.</summary>
public interface IIdentityService
{
    Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, string>> GetUserEmailsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);
}
