using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Attributes;

public sealed record UpdateAttributeCommand(Guid Id, string Name, bool IsRequired, int SortOrder) : ICommand<WriteResult>;
