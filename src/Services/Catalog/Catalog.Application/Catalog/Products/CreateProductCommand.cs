using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record CreateProductCommand(
    string Name,
    string? Slug,
    string? Description,
    string? MetadataJson,
    Guid CategoryId,
    IReadOnlyList<VariantInput> Variants,
    IReadOnlyList<ImageInput> Images,
    IReadOnlyList<AttributeInput> Attributes) : ICommand<WriteResult>;
