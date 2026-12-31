using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace Helpdesk.ReadModels.Postgres;

internal static class PostgresErrors
{
    /// <summary>
    ///     Whether a save that failed with <paramref name="exception"/> may succeed when it is retried: another writer saved
    ///     first, the database can't be reached or is busy, or the silo hasn't created the tables yet.
    /// </summary>
    public static bool IsTransient(Exception? exception)
    {
        for (; exception is not null; exception = exception.InnerException)
        {
            if (exception is DbUpdateConcurrencyException
                or NpgsqlException { IsTransient: true }
                or PostgresException { SqlState: PostgresErrorCodes.UndefinedTable or PostgresErrorCodes.InvalidSchemaName })
            {
                return true;
            }
        }
        return false;
    }

    public static bool IsUniqueViolation(DbUpdateException exception)
        => exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
