using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using EventBus.Messages.Events;

namespace Catalog.Application.Abstractions;

public interface IAttributeDefinitionRepository
{
    Task AddAsync(ProductAttributeDefinition definition, CancellationToken cancellationToken);
    Task<ProductAttributeDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductAttributeDefinition>> ListByCategoryAsync(Guid categoryId, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(Guid categoryId, string code, Guid? excludingId, CancellationToken cancellationToken);
    Task<bool> IsUsedAsync(Guid definitionId, CancellationToken cancellationToken);
    void Remove(ProductAttributeDefinition definition);
}
