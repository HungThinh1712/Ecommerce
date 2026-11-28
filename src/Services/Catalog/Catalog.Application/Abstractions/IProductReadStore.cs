using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using EventBus.Messages.Events;

namespace Catalog.Application.Abstractions;

public interface IProductReadStore
{
    Task<ProductDetailsDto?> GetByIdAsync(Guid id, bool publishedOnly, bool includeStock, CancellationToken cancellationToken);
    Task<PagedResult<ProductListItemDto>> SearchAsync(ProductSearchCriteria criteria, CancellationToken cancellationToken);
}
