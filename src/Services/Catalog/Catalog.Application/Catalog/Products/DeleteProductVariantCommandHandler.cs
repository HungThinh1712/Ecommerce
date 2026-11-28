using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed class DeleteProductVariantCommandHandler : IRequestHandler<DeleteProductVariantCommand, WriteResult>
{
    private readonly IProductRepository _products;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public DeleteProductVariantCommandHandler(IProductRepository products, IClock clock, CacheInvalidationBuffer cache)
    {
        _products = products;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(DeleteProductVariantCommand command, CancellationToken cancellationToken)
    {
        var product = await _products.GetByIdAsync(command.ProductId, cancellationToken) ?? throw AppException.NotFound("Product was not found.");
        Versions.EnsureMatch(product.Version, command.ExpectedVersion);
        product.RemoveVariant(command.VariantId, _clock.UtcNow);
        _cache.ProductChanged(product.Id);
        return new WriteResult(product.Id, product.Version);
    }
}
