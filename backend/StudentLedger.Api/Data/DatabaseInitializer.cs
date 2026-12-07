using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace StudentLedger.Api.Data;

public static class DatabaseInitializer
{
    private const long InitializationLockId = 7_318_204_611;

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
        await db.Database.OpenConnectionAsync(cancellationToken);
        var connection = db.Database.GetDbConnection();
        var lockAcquired = false;

        try
        {
            await ExecuteCommandAsync(connection,
                $"SELECT pg_advisory_lock({InitializationLockId});", cancellationToken);
            lockAcquired = true;
            await db.Database.EnsureCreatedAsync(cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO \"Counters\" (\"Key\", \"Value\") VALUES ('branch-code', 0) ON CONFLICT (\"Key\") DO NOTHING;",
                cancellationToken);
        }
        finally
        {
            if (lockAcquired)
            {
                await ExecuteCommandAsync(connection,
                    $"SELECT pg_advisory_unlock({InitializationLockId});", cancellationToken);
            }

            await db.Database.CloseConnectionAsync();
        }
    }

    private static async Task ExecuteCommandAsync(
        DbConnection connection,
        string commandText,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
