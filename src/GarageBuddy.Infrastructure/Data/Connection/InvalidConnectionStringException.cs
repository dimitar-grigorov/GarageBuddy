namespace GarageBuddy.Infrastructure.Data.Connection;

/// <summary>The client of the database cannot read the connection string from the settings.</summary>
public sealed class InvalidConnectionStringException()
    : Exception("The connection details cannot be read. Something is missing or mistyped, or a password with ; in it is not in quotes.");
