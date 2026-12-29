namespace GarageBuddy.Application.Common.Interfaces;

/// <summary>Who is making the request. No user means the system itself.</summary>
public interface ICurrentUser
{
    Guid? Id { get; }
}
