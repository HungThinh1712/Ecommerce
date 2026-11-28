using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record GetProductByIdQuery(Guid Id, bool PublishedOnly, bool IncludeStock) : IQuery<ProductDetailsDto?>;

public sealed class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductDetailsDto?>
{
    private readonly IProductReadStore _store;

    public GetProductByIdQueryHandler(IProductReadStore store) => _store = store;

    public Task<ProductDetailsDto?> Handle(GetProductByIdQuery query, CancellationToken cancellationToken) =>
        _store.GetByIdAsync(query.Id, query.PublishedOnly, query.IncludeStock, cancellationToken);
}

public sealed record GetProductsQuery(int Page, int PageSize, string? Search, Guid? CategoryId, ProductStatus? Status, bool PublishedOnly, bool IncludeStock) : IQuery<Common.PagedResult<ProductListItemDto>>;

public sealed class GetProductsQueryValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        RuleFor(query => query.Search).MaximumLength(200);
    }
}

public sealed class GetProductsQueryHandler : IRequestHandler<GetProductsQuery, Common.PagedResult<ProductListItemDto>>
{
    private readonly IProductReadStore _store;

    public GetProductsQueryHandler(IProductReadStore store) => _store = store;

    public Task<Common.PagedResult<ProductListItemDto>> Handle(GetProductsQuery query, CancellationToken cancellationToken) =>
        _store.SearchAsync(new ProductSearchCriteria(query.Page, query.PageSize, query.Search, query.CategoryId, query.PublishedOnly ? ProductStatus.Active : query.Status, query.PublishedOnly, query.IncludeStock), cancellationToken);
}
