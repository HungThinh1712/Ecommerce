using System.Data;
using Catalog.Application.Abstractions;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Catalog.Infrastructure.Persistence.Repositories;

internal static class MySqlRowLock
{
    public static async Task AcquireAsync(CatalogDbContext db, string sql, CancellationToken cancellationToken, object parameter)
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
