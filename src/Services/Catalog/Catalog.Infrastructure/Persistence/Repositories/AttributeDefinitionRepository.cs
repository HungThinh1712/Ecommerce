using System.Data;
using Catalog.Application.Abstractions;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Catalog.Infrastructure.Persistence.Repositories;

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
