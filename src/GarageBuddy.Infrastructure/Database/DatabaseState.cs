namespace GarageBuddy.Infrastructure.Database;

public enum DatabaseState
{
    /// <summary>The server answers, but the database is not there yet. It will be created.</summary>
    Missing,
    Empty,
    GarageBuddy,

    /// <summary>A later version of the program has already changed it. This one does not know its tables.</summary>
    Newer,

    /// <summary>It holds tables of another program, which must not be touched.</summary>
    Foreign,
}
