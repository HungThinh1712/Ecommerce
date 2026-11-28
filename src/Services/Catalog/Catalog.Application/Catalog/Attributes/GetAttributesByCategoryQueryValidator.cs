using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Attributes;

public sealed class GetAttributesByCategoryQueryValidator : AbstractValidator<GetAttributesByCategoryQuery>
{
    public GetAttributesByCategoryQueryValidator() => RuleFor(query => query.CategoryId).NotEmpty();
}
