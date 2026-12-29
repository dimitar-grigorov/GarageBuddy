namespace GarageBuddy.Infrastructure.Data.Connection;

/// <summary>What is in a database that answers.</summary>
public enum DatabaseState
{
    /// <summary>The server answers, but the database is not there yet. A migration creates it.</summary>
    Missing,
    Empty,

    /// <summary>Ours, from this version or an older one.</summary>
    Compatible,

    /// <summary>A later version of the program has already changed it. This one does not know its tables.</summary>
    Newer,

    /// <summary>It holds tables of another program, which must not be touched.</summary>
    Foreign,
}
