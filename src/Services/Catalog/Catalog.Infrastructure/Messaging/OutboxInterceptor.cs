using System.Text.Json;
using Catalog.Application.Abstractions;
using Catalog.Domain.Common;
using Catalog.Domain.Events;
using Catalog.Infrastructure.Persistence;
using EventBus.Messages.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Catalog.Infrastructure.Messaging;

public sealed class OutboxInterceptor : SaveChangesInterceptor
{
    private readonly IIntegrationEventMapper _mapper;

    public OutboxInterceptor(IIntegrationEventMapper mapper) => _mapper = mapper;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is CatalogDbContext context)
            OutboxWriter.AddDomainEvents(context, _mapper);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
