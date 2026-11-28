using System.Data;
using Catalog.Application.Abstractions;
using Catalog.Domain.Catalog;
using Catalog.Domain.Identity;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Catalog.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly CatalogDbContext _db;

    public ProductRepository(CatalogDbContext db) => _db = db;

    public Task AddAsync(Product product, CancellationToken cancellationToken) =>
        _db.Products.AddAsync(product, cancellationToken).AsTask();

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Products
            .Include(product => product.Variants).ThenInclude(variant => variant.Inventory)
            .Include(product => product.Images)
            .Include(product => product.AttributeValues)
            .FirstOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, Guid? excludingProductId, CancellationToken cancellationToken) =>
        _db.Products.AnyAsync(product => product.Slug == new Slug(slug) && product.Id != excludingProductId, cancellationToken);

    public Task<bool> SkuExistsAsync(string sku, CancellationToken cancellationToken) =>
        _db.ProductVariants.AnyAsync(variant => variant.Sku == new Sku(sku), cancellationToken);
}

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly CatalogDbContext _db;

    public CategoryRepository(CatalogDbContext db) => _db = db;

    public Task AddAsync(Category category, CancellationToken cancellationToken) =>
        _db.Categories.AddAsync(category, cancellationToken).AsTask();

    public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Categories.FirstOrDefaultAsync(category => category.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken) =>
        await _db.Categories.AsNoTracking().OrderBy(category => category.Name).ToListAsync(cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, Guid? excludingCategoryId, CancellationToken cancellationToken) =>
        _db.Categories.AnyAsync(category => category.Slug == new Slug(slug) && category.Id != excludingCategoryId, cancellationToken);

    public Task<bool> HasChildrenAsync(Guid categoryId, CancellationToken cancellationToken) =>
        _db.Categories.AnyAsync(category => category.ParentCategoryId == categoryId, cancellationToken);

    public Task<bool> HasProductsAsync(Guid categoryId, CancellationToken cancellationToken) =>
        _db.Products.AnyAsync(product => product.CategoryId == categoryId, cancellationToken);
}

public sealed class AttributeDefinitionRepository : IAttributeDefinitionRepository
{
    private readonly CatalogDbContext _db;

    public AttributeDefinitionRepository(CatalogDbContext db) => _db = db;

    public Task AddAsync(ProductAttributeDefinition definition, CancellationToken cancellationToken) =>
        _db.ProductAttributeDefinitions.AddAsync(definition, cancellationToken).AsTask();

    public Task<ProductAttributeDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.ProductAttributeDefinitions.FirstOrDefaultAsync(definition => definition.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ProductAttributeDefinition>> ListByCategoryAsync(Guid categoryId, CancellationToken cancellationToken) =>
        await _db.ProductAttributeDefinitions.Where(definition => definition.CategoryId == categoryId).ToListAsync(cancellationToken);

    public Task<bool> CodeExistsAsync(Guid categoryId, string code, Guid? excludingId, CancellationToken cancellationToken) =>
        _db.ProductAttributeDefinitions.AnyAsync(definition => definition.CategoryId == categoryId && definition.Code == code && definition.Id != excludingId, cancellationToken);

    public Task<bool> IsUsedAsync(Guid definitionId, CancellationToken cancellationToken) =>
        _db.ProductAttributeValues.AnyAsync(value => value.DefinitionId == definitionId, cancellationToken);

    public void Remove(ProductAttributeDefinition definition) => _db.ProductAttributeDefinitions.Remove(definition);
}

public sealed class UserRepository : IUserRepository
{
    private readonly CatalogDbContext _db;

    public UserRepository(CatalogDbContext db) => _db = db;

    public Task AddAsync(User user, CancellationToken cancellationToken) =>
        _db.Users.AddAsync(user, cancellationToken).AsTask();

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.Users.Include(user => user.RoleAssignments).FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var address = new EmailAddress(email);
        return _db.Users.Include(user => user.RoleAssignments).FirstOrDefaultAsync(user => user.Email == address, cancellationToken);
    }
}

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly CatalogDbContext _db;

    public RefreshTokenRepository(CatalogDbContext db) => _db = db;

    public Task AddAsync(RefreshToken token, CancellationToken cancellationToken) =>
        _db.RefreshTokens.AddAsync(token, cancellationToken).AsTask();

    public async Task<RefreshToken?> LockByHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        await MySqlRowLock.AcquireAsync(_db, "SELECT Id FROM RefreshTokens WHERE TokenHash = @p0 FOR UPDATE", cancellationToken, tokenHash);
        return await _db.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
    }

    public async Task<IReadOnlyList<RefreshToken>> LockFamilyAsync(Guid familyId, CancellationToken cancellationToken)
    {
        await MySqlRowLock.AcquireAsync(_db, "SELECT Id FROM RefreshTokens WHERE FamilyId = @p0 FOR UPDATE", cancellationToken, familyId);
        return await _db.RefreshTokens.Where(token => token.FamilyId == familyId).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RefreshToken>> LockActiveByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        await MySqlRowLock.AcquireAsync(_db, "SELECT Id FROM RefreshTokens WHERE UserId = @p0 AND RevokedAt IS NULL FOR UPDATE", cancellationToken, userId);
        return await _db.RefreshTokens.Where(token => token.UserId == userId && token.RevokedAt == null).ToListAsync(cancellationToken);
    }
}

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
