using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record UpdateProductVariantCommand(Guid ProductId, Guid VariantId, long ExpectedVersion, string Name, decimal Price, string Currency, bool IsActive) : ICommand<WriteResult>;
