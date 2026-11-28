namespace Reporting.Application.Abstractions;

public interface IEventProjection
{
    Task ApplyAsync(string routingKey, string json, Guid eventId, CancellationToken cancellationToken);
}
