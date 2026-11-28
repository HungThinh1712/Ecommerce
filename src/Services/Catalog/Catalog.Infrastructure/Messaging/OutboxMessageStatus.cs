using System.Text.Json;
using Catalog.Application.Abstractions;
using Catalog.Domain.Common;
using Catalog.Domain.Events;
using Catalog.Infrastructure.Persistence;
using EventBus.Messages.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Catalog.Infrastructure.Messaging;

public enum OutboxMessageStatus
{
    Pending = 0,
    Processed = 1,
    Failed = 2
}
