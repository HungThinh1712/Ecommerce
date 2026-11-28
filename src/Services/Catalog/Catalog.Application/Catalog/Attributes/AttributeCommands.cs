using Catalog.Application.Abstractions;
using Catalog.Application.Behaviors;
using Catalog.Application.Common;
using Catalog.Domain.Catalog;
using Catalog.Domain.Enums;
using FluentValidation;
using MediatR;

namespace Catalog.Application.Catalog.Attributes;

public sealed record CreateAttributeCommand(Guid CategoryId, string Name, string Code, AttributeDataType DataType, bool IsRequired, int SortOrder) : ICommand<WriteResult>;

public sealed class CreateAttributeCommandValidator : AbstractValidator<CreateAttributeCommand>
{
    public CreateAttributeCommandValidator()
    {
        RuleFor(command => command.CategoryId).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(ProductAttributeDefinition.MaxNameLength);
        RuleFor(command => command.Code).NotEmpty().MaximumLength(ProductAttributeDefinition.MaxCodeLength);
        RuleFor(command => command.DataType).IsInEnum();
        RuleFor(command => command.SortOrder).GreaterThanOrEqualTo(0);
    }
}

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
            throw AppException.Conflict("attribute.code", "Attribute code already exists in this category.");

        var definition = ProductAttributeDefinition.Create(command.CategoryId, command.Name, code, command.DataType, command.IsRequired, command.SortOrder, _clock.UtcNow);
        await _attributes.AddAsync(definition, cancellationToken);
        _cache.MarkCategoriesChanged();
        return new WriteResult(definition.Id, 1);
    }
}

public sealed record UpdateAttributeCommand(Guid Id, string Name, bool IsRequired, int SortOrder) : ICommand<WriteResult>;

public sealed class UpdateAttributeCommandValidator : AbstractValidator<UpdateAttributeCommand>
{
    public UpdateAttributeCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(ProductAttributeDefinition.MaxNameLength);
        RuleFor(command => command.SortOrder).GreaterThanOrEqualTo(0);
    }
}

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

public sealed record DeleteAttributeCommand(Guid Id) : ICommand<bool>;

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
            throw AppException.Conflict("attribute.in_use", "Attribute values exist. Remove them before deleting the definition.");

        _attributes.Remove(definition);
        _cache.MarkCategoriesChanged();
        return true;
    }
}

public sealed record GetAttributesByCategoryQuery(Guid CategoryId) : IQuery<IReadOnlyList<AttributeDefinitionDto>>;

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
