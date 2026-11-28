using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Attributes;

public sealed class UpdateAttributeCommandHandler : IRequestHandler<UpdateAttributeCommand, WriteResult>
{
    private readonly IAttributeDefinitionRepository _attributes;
    private readonly IClock _clock;
    private readonly CacheInvalidationBuffer _cache;

    public UpdateAttributeCommandHandler(IAttributeDefinitionRepository attributes, IClock clock, CacheInvalidationBuffer cache)
    {
        _attributes = attributes;
        _clock = clock;
        _cache = cache;
    }

    public async Task<WriteResult> Handle(UpdateAttributeCommand command, CancellationToken cancellationToken)
    {
        var definition = await _attributes.GetByIdAsync(command.Id, cancellationToken) ?? throw AppException.NotFound("Attribute was not found.");
        definition.Update(command.Name, command.IsRequired, command.SortOrder, _clock.UtcNow);
        _cache.MarkCategoriesChanged();
        return new WriteResult(definition.Id, 1);
    }
}
