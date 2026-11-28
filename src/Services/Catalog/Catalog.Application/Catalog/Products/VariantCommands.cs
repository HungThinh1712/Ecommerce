using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record AddProductVariantCommand(Guid ProductId, long ExpectedVersion, string Sku, string Name, decimal Price, string Currency, int Quantity) : ICommand<WriteResult>;

public sealed class AddProductVariantCommandValidator : AbstractValidator<AddProductVariantCommand>
{
    public AddProductVariantCommandValidator()
    {
        RuleFor(command => command.ProductId).NotEmpty();
        RuleFor(command => command.ExpectedVersion).GreaterThan(0);
        RuleFor(command => command).SetValidator(new VariantCommandRules());
    }
}

internal sealed class VariantCommandRules : AbstractValidator<AddProductVariantCommand>
{
    public VariantCommandRules()
    {
        RuleFor(command => command.Sku).NotEmpty().MaximumLength(Sku.MaxLength);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Price).GreaterThan(0);
        RuleFor(command => command.Currency).NotEmpty().Length(3);
        RuleFor(command => command.Quantity).GreaterThanOrEqualTo(0);
    }
}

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

public sealed record UpdateProductVariantCommand(Guid ProductId, Guid VariantId, long ExpectedVersion, string Name, decimal Price, string Currency, bool IsActive) : ICommand<WriteResult>;

public sealed class UpdateProductVariantCommandValidator : AbstractValidator<UpdateProductVariantCommand>
{
    public UpdateProductVariantCommandValidator()
    {
        RuleFor(command => command.ProductId).NotEmpty();
        RuleFor(command => command.VariantId).NotEmpty();
        RuleFor(command => command.ExpectedVersion).GreaterThan(0);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Price).GreaterThan(0);
        RuleFor(command => command.Currency).NotEmpty().Length(3);
    }
}

public sealed class UpdateProductVariantCommandHandler : IRequestHandler<UpdateProductVariantCommand, WriteResult>
{
    private readonly IProductRepository _products;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public UpdateProductVariantCommandHandler(IProductRepository products, IClock clock, CacheInvalidationBuffer cache)
    {
        _products = products;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(UpdateProductVariantCommand command, CancellationToken cancellationToken)
    {
        var product = await _products.GetByIdAsync(command.ProductId, cancellationToken) ?? throw AppException.NotFound("Product was not found.");
        Versions.EnsureMatch(product.Version, command.ExpectedVersion);
        product.UpdateVariant(command.VariantId, command.Name, new Money(command.Price, command.Currency), command.IsActive, _clock.UtcNow);
        _cache.ProductChanged(product.Id);
        return new WriteResult(product.Id, product.Version);
    }
}

public sealed record DeleteProductVariantCommand(Guid ProductId, Guid VariantId, long ExpectedVersion) : ICommand<WriteResult>;

public sealed class DeleteProductVariantCommandValidator : AbstractValidator<DeleteProductVariantCommand>
{
    public DeleteProductVariantCommandValidator()
    {
        RuleFor(command => command.ProductId).NotEmpty();
        RuleFor(command => command.VariantId).NotEmpty();
        RuleFor(command => command.ExpectedVersion).GreaterThan(0);
    }
}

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

public sealed record AddProductImageCommand(Guid ProductId, long ExpectedVersion, string Url, string? AltText, int SortOrder, bool IsPrimary) : ICommand<WriteResult>;

public sealed class AddProductImageCommandValidator : AbstractValidator<AddProductImageCommand>
{
    public AddProductImageCommandValidator()
    {
        RuleFor(command => command.ProductId).NotEmpty();
        RuleFor(command => command.ExpectedVersion).GreaterThan(0);
        RuleFor(command => command.Url).NotEmpty().MaximumLength(2048);
        RuleFor(command => command.AltText).MaximumLength(300);
        RuleFor(command => command.SortOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class AddProductImageCommandHandler : IRequestHandler<AddProductImageCommand, WriteResult>
{
    private readonly IProductRepository _products;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public AddProductImageCommandHandler(IProductRepository products, IClock clock, CacheInvalidationBuffer cache)
    {
        _products = products;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(AddProductImageCommand command, CancellationToken cancellationToken)
    {
        var product = await _products.GetByIdAsync(command.ProductId, cancellationToken) ?? throw AppException.NotFound("Product was not found.");
        Versions.EnsureMatch(product.Version, command.ExpectedVersion);
        product.AddImage(command.Url, command.AltText, command.SortOrder, command.IsPrimary, _clock.UtcNow);
        _cache.ProductChanged(product.Id);
        return new WriteResult(product.Id, product.Version);
    }
}

public sealed record DeleteProductImageCommand(Guid ProductId, Guid ImageId, long ExpectedVersion) : ICommand<WriteResult>;

public sealed class DeleteProductImageCommandValidator : AbstractValidator<DeleteProductImageCommand>
{
    public DeleteProductImageCommandValidator()
    {
        RuleFor(command => command.ProductId).NotEmpty();
        RuleFor(command => command.ImageId).NotEmpty();
        RuleFor(command => command.ExpectedVersion).GreaterThan(0);
    }
}

public sealed class DeleteProductImageCommandHandler : IRequestHandler<DeleteProductImageCommand, WriteResult>
{
    private readonly IProductRepository _products;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public DeleteProductImageCommandHandler(IProductRepository products, IClock clock, CacheInvalidationBuffer cache)
    {
        _products = products;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(DeleteProductImageCommand command, CancellationToken cancellationToken)
    {
        var product = await _products.GetByIdAsync(command.ProductId, cancellationToken) ?? throw AppException.NotFound("Product was not found.");
        Versions.EnsureMatch(product.Version, command.ExpectedVersion);
        product.RemoveImage(command.ImageId, _clock.UtcNow);
        _cache.ProductChanged(product.Id);
        return new WriteResult(product.Id, product.Version);
    }
}
