using System.Data;
using Catalog.Application.Abstractions;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Catalog.Infrastructure.Persistence.Repositories;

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
