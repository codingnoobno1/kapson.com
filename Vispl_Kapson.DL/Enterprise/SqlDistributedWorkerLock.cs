using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.DL.Enterprise;

/// <summary>
/// SQL Server sp_getapplock distributed lock over KapsonErpDb (Session-scoped, LockTimeout=0).
/// Ensures only one node drains integration.OutboxMessages at a time under multi-instance scale-out.
/// </summary>
public sealed class SqlDistributedWorkerLock(
    IConfiguration configuration,
    ILogger<SqlDistributedWorkerLock> logger) : IDistributedWorkerLock
{
    public async Task<IAsyncDisposable?> TryAcquireAsync(string lockName, CancellationToken ct = default)
    {
        var connStr = configuration.GetConnectionString("EnterpriseErp");
        if (string.IsNullOrWhiteSpace(connStr))
        {
            return NoOpLease.Instance;
        }

        SqlConnection? connection = null;
        try
        {
            connection = new SqlConnection(connStr);
            await connection.OpenAsync(ct);

            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "sp_getapplock";
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add(new SqlParameter("@Resource", SqlDbType.NVarChar, 255) { Value = lockName });
            cmd.Parameters.Add(new SqlParameter("@LockMode", SqlDbType.NVarChar, 32) { Value = "Exclusive" });
            cmd.Parameters.Add(new SqlParameter("@LockOwner", SqlDbType.NVarChar, 32) { Value = "Session" });
            cmd.Parameters.Add(new SqlParameter("@LockTimeout", SqlDbType.Int) { Value = 0 });
            var rcParam = cmd.Parameters.Add(new SqlParameter("@ReturnValue", SqlDbType.Int)
            {
                Direction = ParameterDirection.ReturnValue
            });

            await cmd.ExecuteNonQueryAsync(ct);
            var rc = rcParam.Value is int code ? code : -999;
            if (rc >= 0)
            {
                return new SqlAppLockLease(connection, lockName, logger);
            }

            await connection.DisposeAsync();
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not acquire distributed SQL lock '{LockName}'; skipping cycle.", lockName);
            if (connection is not null)
            {
                await connection.DisposeAsync();
            }
            return null;
        }
    }

    private sealed class NoOpLease : IAsyncDisposable
    {
        public static readonly NoOpLease Instance = new();
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class SqlAppLockLease(
        SqlConnection connection,
        string lockName,
        ILogger logger) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                if (connection.State == ConnectionState.Open)
                {
                    await using var cmd = connection.CreateCommand();
                    cmd.CommandText = "sp_releaseapplock";
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add(new SqlParameter("@Resource", SqlDbType.NVarChar, 255) { Value = lockName });
                    cmd.Parameters.Add(new SqlParameter("@LockOwner", SqlDbType.NVarChar, 32) { Value = "Session" });
                    await cmd.ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Error releasing distributed SQL lock '{LockName}'.", lockName);
            }
            finally
            {
                await connection.DisposeAsync();
            }
        }
    }
}
