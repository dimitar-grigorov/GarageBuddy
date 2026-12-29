namespace GarageBuddy.Infrastructure.Data.Connection;

/// <summary>The kind of database server. Its migrations are in the project whose name ends the same way.</summary>
public enum DatabaseProvider
{
    PostgreSql,
    SqlServer,
}
