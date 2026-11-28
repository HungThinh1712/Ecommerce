using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record UpdateProductCommand(
    Guid Id,
    long ExpectedVersion,
    string Name,
    string? Slug,
    string? Description,
    string? MetadataJson,
    Guid CategoryId,
    IReadOnlyList<AttributeInput>? Attributes) : ICommand<WriteResult>;
