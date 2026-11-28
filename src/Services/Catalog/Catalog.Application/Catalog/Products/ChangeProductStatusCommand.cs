using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record ChangeProductStatusCommand(Guid Id, long ExpectedVersion, ProductStatus Status) : ICommand<WriteResult>;
