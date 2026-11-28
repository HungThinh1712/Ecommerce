using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Attributes;

public sealed record CreateAttributeCommand(Guid CategoryId, string Name, string Code, AttributeDataType DataType, bool IsRequired, int SortOrder) : ICommand<WriteResult>;
