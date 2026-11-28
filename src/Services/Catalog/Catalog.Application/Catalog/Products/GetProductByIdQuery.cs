using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record GetProductByIdQuery(Guid Id, bool PublishedOnly, bool IncludeStock) : IQuery<ProductDetailsDto?>;
