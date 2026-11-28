using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record GetProductsQuery(int Page, int PageSize, string? Search, Guid? CategoryId, ProductStatus? Status, bool PublishedOnly, bool IncludeStock) : IQuery<Common.PagedResult<ProductListItemDto>>;
