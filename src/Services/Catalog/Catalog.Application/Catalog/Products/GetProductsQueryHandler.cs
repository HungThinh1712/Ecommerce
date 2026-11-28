using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed class GetProductsQueryHandler : IRequestHandler<GetProductsQuery, Common.PagedResult<ProductListItemDto>>
{
    private readonly IProductReadStore _store;

    public GetProductsQueryHandler(IProductReadStore store) => _store = store;

    public Task<Common.PagedResult<ProductListItemDto>> Handle(GetProductsQuery query, CancellationToken cancellationToken) =>
        _store.SearchAsync(new ProductSearchCriteria(query.Page, query.PageSize, query.Search, query.CategoryId, query.PublishedOnly ? ProductStatus.Active : query.Status, query.PublishedOnly, query.IncludeStock), cancellationToken);
}
