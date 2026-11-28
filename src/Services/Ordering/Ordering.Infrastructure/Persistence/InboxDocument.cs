using MongoDB.Driver;
using Ordering.Application.Abstractions;

namespace Ordering.Infrastructure.Persistence;

public sealed class InboxDocument
{
    public Guid Id { get; set; }
    public DateTime ProcessedAt { get; set; }
}
