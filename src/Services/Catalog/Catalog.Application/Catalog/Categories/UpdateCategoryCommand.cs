using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Categories;

public sealed record UpdateCategoryCommand(Guid Id, long ExpectedVersion, string Name, string? Slug, string? Description, Guid? ParentCategoryId) : ICommand<WriteResult>;
