using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Common;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;
using Catalog.Domain.Constants;

namespace Catalog.Application.Catalog.Attributes;

public sealed class CreateAttributeCommandHandler : IRequestHandler<CreateAttributeCommand, WriteResult>
{
    private readonly ICategoryRepository _categories;
    private readonly IAttributeDefinitionRepository _attributes;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public CreateAttributeCommandHandler(ICategoryRepository categories, IAttributeDefinitionRepository attributes, IClock clock, CacheInvalidationBuffer cache)
    {
        _categories = categories;
        _attributes = attributes;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(CreateAttributeCommand command, CancellationToken cancellationToken)
    {
        _ = await _categories.GetByIdAsync(command.CategoryId, cancellationToken) ?? throw AppException.NotFound("Category was not found.");
        var code = ProductAttributeDefinition.NormalizeCode(command.Code);
        if (await _attributes.CodeExistsAsync(command.CategoryId, code, null, cancellationToken))
            throw AppException.Conflict(CatalogErrors.AttributeCodeTaken, "Attribute code already exists in this category.");

        var definition = ProductAttributeDefinition.Create(command.CategoryId, command.Name, code, command.DataType, command.IsRequired, command.SortOrder, _clock.UtcNow);
        await _attributes.AddAsync(definition, cancellationToken);
        _cache.MarkCategoriesChanged();
        return new WriteResult(definition.Id, 1);
    }
}
