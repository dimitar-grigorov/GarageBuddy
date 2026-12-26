namespace GarageBuddy.Kernel;

/// <summary>Who is making the request. No user means the system itself.</summary>
public interface ICurrentUser
{
    Guid? Id { get; }
}
