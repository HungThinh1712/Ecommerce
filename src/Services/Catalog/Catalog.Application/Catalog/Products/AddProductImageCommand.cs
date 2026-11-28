using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record AddProductImageCommand(Guid ProductId, long ExpectedVersion, string Url, string? AltText, int SortOrder, bool IsPrimary) : ICommand<WriteResult>;
