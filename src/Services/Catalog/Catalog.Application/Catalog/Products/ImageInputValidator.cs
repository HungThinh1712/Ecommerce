using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.ValueObjects;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Products;

public sealed class ImageInputValidator : AbstractValidator<ImageInput>
{
    public ImageInputValidator()
    {
        RuleFor(image => image.Url).NotEmpty().MaximumLength(2048);
        RuleFor(image => image.AltText).MaximumLength(300);
        RuleFor(image => image.SortOrder).GreaterThanOrEqualTo(0);
    }
}
