using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Attributes;

public sealed class GetAttributesByCategoryQueryHandler : IRequestHandler<GetAttributesByCategoryQuery, IReadOnlyList<AttributeDefinitionDto>>
{
    private readonly ICategoryRepository _categories;
    private readonly IAttributeDefinitionRepository _attributes;

    public GetAttributesByCategoryQueryHandler(ICategoryRepository categories, IAttributeDefinitionRepository attributes)
    {
        _categories = categories;
        _attributes = attributes;
    }

    public async Task<IReadOnlyList<AttributeDefinitionDto>> Handle(GetAttributesByCategoryQuery query, CancellationToken cancellationToken)
    {
        _ = await _categories.GetByIdAsync(query.CategoryId, cancellationToken) ?? throw AppException.NotFound("Category was not found.");
        var definitions = await _attributes.ListByCategoryAsync(query.CategoryId, cancellationToken);
        return definitions
            .OrderBy(definition => definition.SortOrder)
            .Select(definition => new AttributeDefinitionDto(definition.Id, definition.CategoryId, definition.Name, definition.Code, definition.DataType.ToString(), definition.IsRequired, definition.SortOrder))
            .ToArray();
    }
}
