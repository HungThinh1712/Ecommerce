using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed class AddProductVariantCommandHandler : IRequestHandler<AddProductVariantCommand, WriteResult>
{
    private readonly IProductRepository _products;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public AddProductVariantCommandHandler(IProductRepository products, IClock clock, CacheInvalidationBuffer cache)
    {
        _products = products;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(AddProductVariantCommand command, CancellationToken cancellationToken)
    {
        var product = await _products.GetByIdAsync(command.ProductId, cancellationToken) ?? throw AppException.NotFound("Product was not found.");
        Versions.EnsureMatch(product.Version, command.ExpectedVersion);
        await CatalogRules.EnsureSkusAvailableAsync(_products, [command.Sku], cancellationToken);
        product.AddVariant(new Sku(command.Sku), command.Name, new Money(command.Price, command.Currency), command.Quantity, _clock.UtcNow);
        _cache.ProductChanged(product.Id);
        return new WriteResult(product.Id, product.Version);
    }
}
