using System.Net.Sockets;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace GarageBuddy.Infrastructure.Data.Connection;

/// <summary>Says in plain words what is wrong with a connection to the database.</summary>
public static class DatabaseErrors
{
    /// <summary>Null for an exception that has nothing to do with the database.</summary>
    public static string? Describe(Exception exception)
    {
        return exception switch
        {
            PostgresException { SqlState: PostgresErrorCodes.InvalidPassword or PostgresErrorCodes.InvalidAuthorizationSpecification } =>
                "The server refused the user name or the password.",
            PostgresException { SqlState: PostgresErrorCodes.InsufficientPrivilege } => "This user is not allowed to create the database or its tables.",
            PostgresException { SqlState: PostgresErrorCodes.CannotConnectNow } => "The server is still starting. Try again in a few seconds.",
            PostgresException postgres => $"The server answered: {postgres.MessageText}",
            SqlException { Number: 18456 } => "The server refused the user name or the password.",

            // 262: it may not create one. 4060: it may not open this one. 1801: it is there, but this user does not see it.
            SqlException { Number: 262 or 1801 or 4060 } => "This user is not allowed to open or create the database.",

            // The codes of Windows for an unknown issuer and for a certificate made for another name.
            SqlException { Number: -2146893019 or -2146893022 } =>
                "The certificate of the server is self-signed or made for another name. Mark that you trust it only if the server is yours.",
            SqlException { Number: > 0, Class: < 20 } sql => $"The server answered: {sql.Message}",

            // Not the inner exception, which says only "Success" on Linux.
            SqlException sql => DescribeNoConnection(sql.Message),
            NpgsqlException or SocketException or TimeoutException => DescribeNoConnection(exception.GetBaseException().Message),
            InvalidConnectionStringException => exception.Message,
            InvalidOperationException or RetryLimitExceededException when exception.InnerException is { } inner => Describe(inner),
            _ => null,
        };
    }

    private static string DescribeNoConnection(string reason) =>
        $"There is no connection to the server. Check the address, the port and whether it accepts connections from this machine. The reason: {reason}";
}
