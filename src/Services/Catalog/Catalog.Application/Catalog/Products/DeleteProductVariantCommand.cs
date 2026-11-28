using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record DeleteProductVariantCommand(Guid ProductId, Guid VariantId, long ExpectedVersion) : ICommand<WriteResult>;
