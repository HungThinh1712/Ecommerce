using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed class ChangeProductStatusCommandHandler : IRequestHandler<ChangeProductStatusCommand, WriteResult>
{
    private readonly IProductRepository _products;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public ChangeProductStatusCommandHandler(IProductRepository products, IClock clock, CacheInvalidationBuffer cache)
    {
        _products = products;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(ChangeProductStatusCommand command, CancellationToken cancellationToken)
    {
        var product = await _products.GetByIdAsync(command.Id, cancellationToken) ?? throw AppException.NotFound("Product was not found.");
        Versions.EnsureMatch(product.Version, command.ExpectedVersion);
        product.ChangeStatus(command.Status, _clock.UtcNow);
        _cache.ProductChanged(product.Id);
        return new WriteResult(product.Id, product.Version);
    }
}
