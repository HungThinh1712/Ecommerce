using Catalog.Application.Catalog;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using EventBus.Messages.Events;

namespace Catalog.Application.Abstractions;

public sealed record ProductSearchCriteria(
    int Page,
    int PageSize,
    string? Search,
    Guid? CategoryId,
    ProductStatus? Status,
    bool PublishedOnly,
    bool IncludeStock);
