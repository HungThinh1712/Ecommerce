using System.Data;
using Catalog.Application.Abstractions;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Catalog.Infrastructure.Persistence.Repositories;

public sealed class StockReservationRepository : IStockReservationRepository
{
    private readonly CatalogDbContext _db;

    public StockReservationRepository(CatalogDbContext db) => _db = db;

    public Task AddAsync(StockReservation reservation, CancellationToken cancellationToken) =>
        _db.StockReservations.AddAsync(reservation, cancellationToken).AsTask();

    public async Task<StockReservation?> LockAsync(Guid reservationId, CancellationToken cancellationToken)
    {
        await MySqlRowLock.AcquireAsync(_db, "SELECT Id FROM StockReservations WHERE Id = @p0 FOR UPDATE", cancellationToken, reservationId);
        return await _db.StockReservations.FirstOrDefaultAsync(reservation => reservation.Id == reservationId, cancellationToken);
    }
}
