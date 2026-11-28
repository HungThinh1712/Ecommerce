using Microsoft.EntityFrameworkCore;

namespace Reporting.Infrastructure.Persistence;

public sealed class InboxMessage
{
    public Guid EventId { get; set; }
    public string Type { get; set; } = "";
    public DateTime ProcessedAt { get; set; }
}
