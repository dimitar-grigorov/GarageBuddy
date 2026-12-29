namespace GarageBuddy.Infrastructure.Identity.Models;

public sealed record UserListItem(Guid Id, string Email, IReadOnlyList<string> Roles, bool IsActive);
