namespace GarageBuddy.Kernel;

/// <summary>Who is making the request. No user means the system itself.</summary>
public interface ICurrentUser
{
    Guid? Id { get; }
}

/// <summary>Which garage the request is for. Every garage has its own database, so this decides where data is read and written.</summary>
public interface ICurrentGarage
{
    string Key { get; }
}
