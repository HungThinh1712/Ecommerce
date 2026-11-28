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

public sealed class DeleteAttributeCommandHandler : IRequestHandler<DeleteAttributeCommand, bool>
{
    private readonly IAttributeDefinitionRepository _attributes;
    private readonly CacheInvalidationBuffer _cache;

    public DeleteAttributeCommandHandler(IAttributeDefinitionRepository attributes, CacheInvalidationBuffer cache)
    {
        _attributes = attributes;
        _cache = cache;
    }

    public async Task<bool> Handle(DeleteAttributeCommand command, CancellationToken cancellationToken)
    {
        var definition = await _attributes.GetByIdAsync(command.Id, cancellationToken) ?? throw AppException.NotFound("Attribute was not found.");
        if (await _attributes.IsUsedAsync(definition.Id, cancellationToken))
            throw AppException.Conflict(CatalogErrors.AttributeInUse, "Attribute values exist. Remove them before deleting the definition.");

        _attributes.Remove(definition);
        _cache.MarkCategoriesChanged();
        return true;
    }
}
