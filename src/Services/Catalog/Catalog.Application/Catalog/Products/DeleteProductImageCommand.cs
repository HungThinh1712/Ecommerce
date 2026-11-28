using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed record DeleteProductImageCommand(Guid ProductId, Guid ImageId, long ExpectedVersion) : ICommand<WriteResult>;
