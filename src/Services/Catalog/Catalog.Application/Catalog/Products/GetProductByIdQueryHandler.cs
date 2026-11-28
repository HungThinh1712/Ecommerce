using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductDetailsDto?>
{
    private readonly IProductReadStore _store;

    public GetProductByIdQueryHandler(IProductReadStore store) => _store = store;

    public Task<ProductDetailsDto?> Handle(GetProductByIdQuery query, CancellationToken cancellationToken) =>
        _store.GetByIdAsync(query.Id, query.PublishedOnly, query.IncludeStock, cancellationToken);
}
