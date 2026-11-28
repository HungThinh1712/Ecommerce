using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using EventBus.Messages.Events;

namespace Catalog.Application.Abstractions;

public interface ICategoryRepository
{
    Task AddAsync(Category category, CancellationToken cancellationToken);
    Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken);
    Task<bool> SlugExistsAsync(string slug, Guid? excludingCategoryId, CancellationToken cancellationToken);
    Task<bool> HasChildrenAsync(Guid categoryId, CancellationToken cancellationToken);
    Task<bool> HasProductsAsync(Guid categoryId, CancellationToken cancellationToken);
}
