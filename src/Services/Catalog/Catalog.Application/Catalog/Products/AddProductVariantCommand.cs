using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record AddProductVariantCommand(Guid ProductId, long ExpectedVersion, string Sku, string Name, decimal Price, string Currency, int Quantity) : ICommand<WriteResult>;
