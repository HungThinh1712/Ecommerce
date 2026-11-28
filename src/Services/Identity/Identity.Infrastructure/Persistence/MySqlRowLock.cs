using System.Data;
using Identity.Application.Abstractions;
using Identity.Domain.Identity;
using Identity.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Identity.Infrastructure.Persistence;

internal static class MySqlRowLock
{
    public static async Task AcquireAsync(IdentityDbContext db, string sql, CancellationToken cancellationToken, object parameter)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Row locks require an active database transaction.");

        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.Transaction = db.Database.CurrentTransaction.GetDbTransaction();
        command.CommandText = sql;
        var dbParameter = command.CreateParameter();
        dbParameter.ParameterName = "@p0";
        dbParameter.Value = parameter;
        command.Parameters.Add(dbParameter);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
        }
    }
}
