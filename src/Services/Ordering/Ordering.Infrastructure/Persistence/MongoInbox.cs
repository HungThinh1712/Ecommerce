using MongoDB.Driver;
using Ordering.Application.Abstractions;

namespace Ordering.Infrastructure.Persistence;

public sealed class MongoInbox : IInbox
{
    private readonly IMongoCollection<InboxDocument> _inbox;

    public MongoInbox(IMongoDatabase database) => _inbox = database.GetCollection<InboxDocument>("inbox");

    public Task<bool> ExistsAsync(Guid eventId, CancellationToken cancellationToken) =>
        _inbox.Find(document => document.Id == eventId).AnyAsync(cancellationToken);

    public async Task<bool> TryRecordAsync(Guid eventId, CancellationToken cancellationToken)
    {
        try
        {
            await _inbox.InsertOneAsync(new InboxDocument { Id = eventId, ProcessedAt = DateTime.UtcNow }, cancellationToken: cancellationToken);
            return true;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }
}
